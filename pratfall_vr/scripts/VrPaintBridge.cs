using Godot;

public partial class VrPaintBridge : Node
{
	public const string NodeName = "VrPaintBridge";

	private Vector3 _target;
	private ulong _stamp;

	public override void _Ready()
	{
		ProcessPriority = 1010;
	}

	public bool VrReady()
	{
		return Rig() != null;
	}

	public bool VrOverUi()
	{
		VrRig rig = Rig();
		return rig != null && GodotObject.IsInstanceValid(rig.Ui) && rig.Ui.PointerOnPanel;
	}

	public Vector2 VrPixel()
	{
		VrRig rig = Rig();
		return rig != null && GodotObject.IsInstanceValid(rig.Ui) ? rig.Ui.PointerPixel : -Vector2.One;
	}

	public bool VrPressed()
	{
		VrRig rig = Rig();
		return rig != null && rig.Hands.PointerHeld;
	}

	public Vector3 VrOrigin()
	{
		VrRig rig = Rig();

		return rig != null && rig.Hands.TryGetRay(out Vector3 origin, out Vector3 _)
			? origin
			: Vector3.Zero;
	}

	public Vector3 VrDirection()
	{
		VrRig rig = Rig();

		return rig != null && rig.Hands.TryGetRay(out Vector3 _, out Vector3 direction)
			? direction
			: Vector3.Forward;
	}

	public void VrSetTarget(Vector3 target)
	{
		_target = target;
		_stamp = Engine.GetProcessFrames();
	}

	public void VrClearTarget()
	{
		_stamp = 0;
	}

	public override void _Process(double delta)
	{
		VrRig rig = Rig();

		if (rig == null || _stamp != Engine.GetProcessFrames())
		{
			return;
		}

		rig.Hands.HideReticle();

		if (VrSettings.ShouldShowLine(VrSettings.MenuLine, onTarget: true))
		{
			rig.Hands.SetLine(right: true, _target);
		}
	}

	private static VrRig Rig()
	{
		VrRig rig = VrRig.Instance;

		return GodotObject.IsInstanceValid(rig) && GodotObject.IsInstanceValid(rig.Hands) ? rig : null;
	}
}
