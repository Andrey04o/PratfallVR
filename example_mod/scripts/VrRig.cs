using Godot;

public partial class VrRig : Node3D
{
	private const float PitchLimit = 1.5607964f;
	private const float TurnSpeed = 2f;
	private const float DefaultStandingHeight = 1.6f;

	private XROrigin3D _origin;
	private XRCamera3D _camera;
	private VrUi _ui;
	private VrHands _hands;
	private VrInput _input;
	private Camera3D _gameCamera;
	private Player _player;
	private FirstPersonMovementComponent _movement;
	private float _standingHeight = DefaultStandingHeight;
	private float _headHeight = 1.18f;
	private float _turnYaw;
	private bool _attached;
	private bool _calibrated;
	private bool _dumped;

	public override void _Ready()
	{
		ProcessPriority = 1000;
		ProcessPhysicsPriority = 1000;
		TopLevel = true;

		_origin = new XROrigin3D { Name = "VrOrigin" };
		_camera = new XRCamera3D { Name = "VrCamera" };
		AddChild(_origin);
		_origin.AddChild(_camera);
		_camera.MakeCurrent();
		_camera.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;

		_hands = new VrHands { Name = "VrHands" };
		_origin.AddChild(_hands);
		_hands.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;

		_input = new VrInput { Name = "VrInput" };
		_input.Setup(_hands);
		AddChild(_input);

		_ui = new VrUi { Name = "VrUi" };
		_ui.Setup(_camera, _hands, _origin);
		AddChild(_ui);

		PlayerManager.OnPlayerJoined += OnPlayerJoined;
		PlayerManager.OnPlayerLeft += OnPlayerLeft;

		RenderingServer.FramePreDraw += OnFramePreDraw;

		GD.Print($"[PratfallVR] physics interpolation: {ProjectSettings.GetSetting("physics/common/physics_interpolation", false)}");
		LogTrackers();
		GD.Print("[PratfallVR] rig ready");
	}

	public override void _ExitTree()
	{
		RenderingServer.FramePreDraw -= OnFramePreDraw;
		PlayerManager.OnPlayerJoined -= OnPlayerJoined;
		PlayerManager.OnPlayerLeft -= OnPlayerLeft;
	}

	private void OnFramePreDraw()
	{
		if (GodotObject.IsInstanceValid(_ui))
		{
			_ui.RefreshPlacement();
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		ApplyTurnInput(delta);

		if (IsBound())
		{
			PlaceOrigin();
			ApplyHeadRotation();
		}
	}

	private void OnPlayerJoined(Player player)
	{
		Bind(player);
	}

	private void OnPlayerLeft(Player player)
	{
		if (player == _player)
		{
			Detach();
			_player = null;
			_movement = null;
		}
	}

	private void Bind(Player player)
	{
		if (IsBound() || !GodotObject.IsInstanceValid(player) || !player.IsLocalPlayer())
		{
			return;
		}

		FirstPersonMovementComponent movement = player.FirstPersonMovementComponent;
		if (movement == null || !GodotObject.IsInstanceValid(movement.Head))
		{
			return;
		}

		_player = player;
		_movement = movement;

		float measured = movement.Head.GlobalPosition.Y - player.GlobalPosition.Y;
		if (measured > 0.2f && measured < 3f)
		{
			_headHeight = measured;
		}

		Attach();

		GD.Print($"[PratfallVR] bound to local player, head height {_headHeight}");
		DumpHierarchy();
	}

	private bool IsBound()
	{
		return GodotObject.IsInstanceValid(_player)
			&& _movement != null
			&& GodotObject.IsInstanceValid(_movement.Head);
	}

	public override void _Process(double delta)
	{
		ShadowGameCamera();
		Calibrate();

		if (!IsBound())
		{
			if (_attached)
			{
				Detach();
			}
			Bind(Player.LocalPlayer);
		}

		if (!IsBound())
		{
			FollowGameCamera();
		}
	}

	private void ShadowGameCamera()
	{
		Camera3D current = GetViewport().GetCamera3D();
		if (current != null && current != _camera)
		{
			SetGameCamera(current);
			_camera.MakeCurrent();
			return;
		}

		if (!GodotObject.IsInstanceValid(_gameCamera) || !_gameCamera.IsInsideTree())
		{
			SetGameCamera(FindGameCamera(GetTree().Root));
		}
	}

	private void SetGameCamera(Camera3D camera)
	{
		if (camera == _gameCamera)
		{
			return;
		}

		_gameCamera = camera;
		if (camera != null)
		{
			GD.Print($"[PratfallVR] tracking game camera {camera.GetPath()}");
		}
	}

	private Camera3D FindGameCamera(Node node)
	{
		if (node == this)
		{
			return null;
		}

		if (node is Camera3D camera && camera != _camera && camera.GetViewport() == GetViewport())
		{
			return camera;
		}

		foreach (Node child in node.GetChildren())
		{
			Camera3D found = FindGameCamera(child);
			if (found != null)
			{
				return found;
			}
		}

		return null;
	}

	private void PlaceOrigin()
	{
		if (!_attached)
		{
			return;
		}

		Basis parentBasis = _player.GlobalBasis.Orthonormalized();
		Basis inverse = parentBasis.Inverse();
		Basis desired = Basis.FromEuler(new Vector3(0f, _turnYaw, 0f), EulerOrder.Yxz);

		_origin.Transform = new Transform3D(
			inverse * desired,
			inverse * new Vector3(0f, _headHeight - _standingHeight, 0f));
	}

	private void Attach()
	{
		if (_attached || !GodotObject.IsInstanceValid(_player) || !GodotObject.IsInstanceValid(_origin))
		{
			return;
		}

		_origin.Reparent(_player, keepGlobalTransform: false);
		_player.TreeExiting += Detach;
		_attached = true;
		GD.Print("[PratfallVR] rig attached to player body");
	}

	private void Detach()
	{
		if (!_attached)
		{
			return;
		}

		_attached = false;

		if (GodotObject.IsInstanceValid(_player))
		{
			_player.TreeExiting -= Detach;
		}

		if (GodotObject.IsInstanceValid(_origin) && _origin.IsInsideTree())
		{
			_origin.Reparent(this, keepGlobalTransform: true);
			GD.Print("[PratfallVR] rig detached from player body");
		}
	}

	private void ApplyHeadRotation()
	{
		Vector3 euler = _camera.GlobalBasis.Orthonormalized().GetEuler(EulerOrder.Yxz);
		float pitch = Mathf.Clamp(-euler.X, -PitchLimit, PitchLimit);
		float yaw = Mathf.Wrap(euler.Y + Mathf.Pi, -Mathf.Pi, Mathf.Pi);

		_movement.SetRotation(new Vector2(pitch, yaw));
	}

	private void FollowGameCamera()
	{
		if (!GodotObject.IsInstanceValid(_gameCamera))
		{
			return;
		}

		float yaw = _gameCamera.GlobalBasis.Orthonormalized().GetEuler(EulerOrder.Yxz).Y;
		_origin.GlobalTransform = new Transform3D(
			Basis.FromEuler(new Vector3(0f, yaw, 0f), EulerOrder.Yxz),
			_gameCamera.GlobalPosition - Vector3.Up * _standingHeight);
	}

	private void Calibrate()
	{
		if (_calibrated)
		{
			return;
		}

		float height = _camera.Position.Y;
		if (height < 0.1f)
		{
			return;
		}

		_standingHeight = height;
		_calibrated = true;
		GD.Print($"[PratfallVR] standing height calibrated to {_standingHeight}");
	}

	private void ApplyTurnInput(double delta)
	{
		float turn = Input.GetAxis(InputActions.LookLeft, InputActions.LookRight);
		if (GodotObject.IsInstanceValid(_input) && Mathf.Abs(_input.TurnAxis) > Mathf.Abs(turn))
		{
			turn = _input.TurnAxis;
		}

		if (Mathf.Abs(turn) > 0.001f)
		{
			_turnYaw = Mathf.Wrap(_turnYaw - turn * TurnSpeed * (float)delta, -Mathf.Pi, Mathf.Pi);
		}
	}

	private static void LogTrackers()
	{
		Godot.Collections.Dictionary trackers = XRServer.GetTrackers((int)XRServer.TrackerType.Any);
		GD.Print($"[PratfallVR] trackers: {trackers.Count}");
		foreach (Variant key in trackers.Keys)
		{
			GD.Print($"[PratfallVR]   tracker {key}");
		}
	}

	private void DumpHierarchy()
	{
		if (_dumped)
		{
			return;
		}
		_dumped = true;

		GD.Print($"[PratfallVR] player      {_player.GetPath()} pos={_player.GlobalPosition}");
		GD.Print($"[PratfallVR] head        {Describe(_movement.Head)}");
		GD.Print($"[PratfallVR] game camera {Describe(_movement.Camera)}");
		GD.Print($"[PratfallVR] camera fwd  {Describe(_player.CameraForward)}");
		GD.Print($"[PratfallVR] camera under head: {GodotObject.IsInstanceValid(_movement.Camera) && _movement.Head.IsAncestorOf(_movement.Camera)}");
		GD.Print($"[PratfallVR] world scale {XRServer.WorldScale}");

		XRInterface xr = XRServer.PrimaryInterface;
		if (xr != null)
		{
			GD.Print($"[PratfallVR] play area mode {xr.GetPlayAreaMode()}");
		}
	}

	private static string Describe(Node3D node)
	{
		if (!GodotObject.IsInstanceValid(node))
		{
			return "<invalid>";
		}
		return $"{node.GetPath()} pos={node.GlobalPosition}";
	}
}
