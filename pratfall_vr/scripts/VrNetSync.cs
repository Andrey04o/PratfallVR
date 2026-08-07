using System.Collections.Generic;
using Godot;

public partial class VrNetSync : Node
{
	private class Remote
	{
		public Player Player;
		public Node3D Left;
		public Node3D Right;
		public VrHandIk Ik;
		public Transform3D LeftTarget;
		public Transform3D RightTarget;
		public float Roll;
		public float Age;
		public bool Snap;
		public bool Active;
	}

	private const ushort PoseEventId = 40010;
	private const float Timeout = 2f;

	private readonly Dictionary<ulong, Remote> _remotes = new Dictionary<ulong, Remote>();

	private VrHands _hands;
	private Player _player;
	private float _roll;
	private double _sinceSend;
	private bool _listening;
	private bool _sent;
	private bool _active = true;

	public static VrNetSync Instance { get; private set; }

	public void Setup(VrHands hands)
	{
		_hands = hands;
	}

	public void Bind(Player player)
	{
		_player = player;
	}

	public void SetRoll(float roll)
	{
		_roll = roll;
	}

	public void SetActive(bool active)
	{
		_active = active;
	}

	public override void _Ready()
	{
		ProcessPriority = 1006;
		Instance = this;
		Listen(true);
	}

	public override void _ExitTree()
	{
		if (Instance == this)
		{
			Instance = null;
		}

		Listen(false);

		foreach (Remote remote in _remotes.Values)
		{
			Destroy(remote);
		}
		_remotes.Clear();
	}

	private void Listen(bool on)
	{
		if (on == _listening || Network.EventManager == null)
		{
			return;
		}

		if (on)
		{
			Network.EventManager.OnNetworkEventReceived += OnNetworkEventReceived;
		}
		else
		{
			Network.EventManager.OnNetworkEventReceived -= OnNetworkEventReceived;
		}

		_listening = on;
		GD.Print($"[PratfallVR] pose sync {(on ? "listening" : "stopped")} on event {PoseEventId}");
	}

	public override void _Process(double delta)
	{
		ulong profile = VrProfile.Begin();
		Listen(VrSettings.NetSync);

		if (VrSettings.NetSync)
		{
			_sinceSend += delta;
			if (_sinceSend >= 1.0 / VrSettings.NetSyncRate)
			{
				_sinceSend = 0.0;
				Send();
			}
		}

		Drive((float)delta);
		VrProfile.End("net-sync", profile);
	}

	private void Send()
	{
		if (!GodotObject.IsInstanceValid(_player)
			|| !GodotObject.IsInstanceValid(_hands)
			|| _player.NetworkComponent == null
			|| !_player.NetworkComponent.HasAuthority())
		{
			return;
		}

		Transform3D toPlayer = _player.GlobalTransform.AffineInverse();
		Transform3D left = toPlayer * _hands.Left.GlobalTransform;
		Transform3D right = toPlayer * _hands.Right.GlobalTransform;

		VrPoseEvent pose = new VrPoseEvent
		{
			NetId = _player.NetworkComponent.NetworkId,
			Active = _active,
			Roll = _roll,
			LeftPosition = left.Origin,
			LeftRotation = left.Basis.Orthonormalized().GetRotationQuaternion(),
			RightPosition = right.Origin,
			RightRotation = right.Basis.Orthonormalized().GetRotationQuaternion()
		};

		Network.EventManager.SendEvent(PoseEventId, pose, NetworkMessageSendOption.Unreliable, "PratfallVR.Pose");

		if (!_sent)
		{
			_sent = true;
			GD.Print($"[PratfallVR] sending vr pose as {pose.NetId} at {VrSettings.NetSyncRate} Hz");
		}
	}

	private void OnNetworkEventReceived(ushort eventId, NetworkFrameEvent eventData)
	{
		if (eventId != PoseEventId || !VrSettings.NetSync)
		{
			return;
		}

		VrPoseEvent pose = eventData.GetEvent<VrPoseEvent>();
		Player player = Resolve(pose.NetId);

		if (!GodotObject.IsInstanceValid(player) || player == _player || player.IsLocalPlayer())
		{
			return;
		}

		Remote remote = Attach(player);
		if (remote == null)
		{
			return;
		}

		remote.Active = pose.Active;
		remote.Age = 0f;

		if (!pose.Active)
		{
			remote.Snap = true;
			return;
		}

		remote.LeftTarget = new Transform3D(new Basis(pose.LeftRotation.Normalized()), pose.LeftPosition);
		remote.RightTarget = new Transform3D(new Basis(pose.RightRotation.Normalized()), pose.RightPosition);
		remote.Roll = pose.Roll;

		if (remote.Snap || remote.Age > Timeout)
		{
			remote.Snap = false;
			remote.Left.Transform = remote.LeftTarget;
			remote.Right.Transform = remote.RightTarget;
		}

		remote.Age = 0f;
	}

	private static Player Resolve(NetworkId netId)
	{
		NetworkComponent component = Network.ComponentManager?.GetNetworkComponent(netId);
		if (!GodotObject.IsInstanceValid(component))
		{
			return null;
		}

		for (Node node = component.RootNode; node != null; node = node.GetParent())
		{
			if (node is Player player)
			{
				return player;
			}
		}

		return null;
	}

	private Remote Attach(Player player)
	{
		ulong id = player.GetInstanceId();
		if (_remotes.TryGetValue(id, out Remote existing))
		{
			return GodotObject.IsInstanceValid(existing.Ik) ? existing : null;
		}

		Skeleton3D skeleton = VrHandIk.FindSkeleton(player);
		if (skeleton == null)
		{
			return null;
		}

		Remote remote = new Remote
		{
			Player = player,
			Left = new Node3D { Name = "VrRemoteLeft" },
			Right = new Node3D { Name = "VrRemoteRight" },
			Snap = true,
			Age = Timeout + 1f
		};

		player.AddChild(remote.Left);
		player.AddChild(remote.Right);

		remote.Ik = new VrHandIk { Name = "VrRemoteIk", Suspended = true };
		remote.Ik.SetTargets(remote.Left, remote.Right);
		skeleton.AddChild(remote.Ik);
		remote.Ik.Resolve(player, skeleton);

		_remotes[id] = remote;
		GD.Print($"[PratfallVR] remote vr rig attached to {player.Name}");
		return remote;
	}

	private void Drive(float delta)
	{
		List<ulong> stale = null;

		foreach (KeyValuePair<ulong, Remote> pair in _remotes)
		{
			Remote remote = pair.Value;

			if (!GodotObject.IsInstanceValid(remote.Player) || !GodotObject.IsInstanceValid(remote.Ik))
			{
				(stale ??= new List<ulong>()).Add(pair.Key);
				continue;
			}

			remote.Age += delta;
			if (remote.Age > Timeout || !remote.Active)
			{
				remote.Ik.Suspended = true;
				remote.Ik.SetHeadRoll(Vector3.Forward, 0f);
				continue;
			}

			remote.Ik.Suspended = false;

			float weight = Mathf.Clamp(delta * VrSettings.NetSyncSmoothing, 0f, 1f);
			remote.Left.Transform = remote.Left.Transform.InterpolateWith(remote.LeftTarget, weight);
			remote.Right.Transform = remote.Right.Transform.InterpolateWith(remote.RightTarget, weight);

			FirstPersonMovementComponent movement = remote.Player.FirstPersonMovementComponent;
			Vector3 axis = GodotObject.IsInstanceValid(movement) && GodotObject.IsInstanceValid(movement.Head)
				? movement.Head.GlobalBasis.Z
				: -remote.Player.GlobalBasis.Z;

			remote.Ik.SetHeadRoll(axis, VrSettings.HeadTilt ? remote.Roll : 0f);
		}

		if (stale == null)
		{
			return;
		}

		foreach (ulong id in stale)
		{
			if (_remotes.TryGetValue(id, out Remote remote))
			{
				Destroy(remote);
				_remotes.Remove(id);
			}
		}
	}

	private static void Destroy(Remote remote)
	{
		foreach (Node node in new Node[] { remote.Ik, remote.Left, remote.Right })
		{
			if (GodotObject.IsInstanceValid(node))
			{
				node.QueueFree();
			}
		}
	}
}
