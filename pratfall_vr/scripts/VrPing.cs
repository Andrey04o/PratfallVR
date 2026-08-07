using Godot;

public partial class VrPing : Node3D
{
	private static readonly StringName PrimaryClick = "primary_click";

	private VrHands _hands;
	private Player _player;
	private PlayerPingingComponent _ping;
	private bool _held;

	public void Setup(VrHands hands)
	{
		_hands = hands;
	}

	public override void _Ready()
	{
		ProcessPriority = 1006;
	}

	public void Bind(Player player)
	{
		_player = player;
		_ping = player.PlayerPingingComponent;

		if (_ping != null)
		{
			_ping.ProcessMode = ProcessModeEnum.Disabled;
		}
	}

	public void Unbind()
	{
		if (_ping != null)
		{
			_ping.ProcessMode = ProcessModeEnum.Inherit;
		}

		_player = null;
		_ping = null;
	}

	public override void _Process(double delta)
	{
		if (!GodotObject.IsInstanceValid(_player) || _ping == null || VrUi.IsMenuMode())
		{
			return;
		}

		XRController3D controller = _hands.Right;
		bool pressed = GodotObject.IsInstanceValid(controller)
			&& controller.GetHasTrackingData()
			&& controller.IsButtonPressed(PrimaryClick);

		if (pressed && !_held)
		{
			Fire(controller);
		}

		_held = pressed;
	}

	private void Fire(XRController3D controller)
	{
		if (!_player.NetworkComponent.HasAuthority() || _ping.PingScene == null)
		{
			return;
		}

		Vector3 origin = controller.GlobalPosition;
		Vector3 direction = -controller.GlobalBasis.Z;

		if (!PhysicsHelper.RaycastGround(
			GetWorld3D().DirectSpaceState,
			origin,
			origin + direction * _ping.Range,
			out Vector3 hit,
			out Vector3 normal,
			out _) || !hit.IsFinite())
		{
			return;
		}

		if (Network.ComponentManager.SpawnNetworkPrefab(_ping.PingScene).RootNode is not Node3D marker)
		{
			return;
		}

		marker.GlobalPosition = hit;
		marker.LookAtSafe(hit + normal, direction);
		DeferredManager.Instance.ScheduleDestroy(_ping.PingDuration, marker);
	}
}
