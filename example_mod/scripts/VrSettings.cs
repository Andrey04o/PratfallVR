public static class VrSettings
{
	public enum LinePolicy
	{
		Hidden,
		OnTarget,
		Always
	}

	public static LinePolicy InteractionLine = LinePolicy.OnTarget;
	public static bool InteractionReticle = false;

	public static LinePolicy MenuLine = LinePolicy.Always;
	public static bool MenuReticle = true;

	public static LinePolicy SlotLine = LinePolicy.OnTarget;

	public static float WorldScale = 1f;
	public static float WorldScaleStep = 0.02f;
	public static float WorldScaleMin = 0.4f;
	public static float WorldScaleMax = 2f;

	public static bool RoomScale = true;
	public static float RoomMinGap = 0.05f;
	public static float RoomMaxGap = 1.2f;
	public static float RoomMinInput = 0.6f;
	public static float RoomRecenterSpeed = 2f;
	public static float RoomCatchupSpeed = 3f;

	public static bool ForceHeadHeight = true;
	public static float HeadFreeRadius = 0.1f;
	public static float HeadReturnRate = 2.5f;
	public static float HeadClampDown = 0.8f;
	public static float HeadClampUp = 0.4f;

	public static bool ShouldShowLine(LinePolicy policy, bool onTarget)
	{
		return policy switch
		{
			LinePolicy.Always => true,
			LinePolicy.OnTarget => onTarget,
			_ => false
		};
	}
}
