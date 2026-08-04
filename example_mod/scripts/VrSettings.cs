using Godot;

public static class VrSettings
{
	private const string HandsPath = "user://pratfallvr_hands.cfg";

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

	public const float WorldScaleDefault = 0.92f;

	public static float WorldScale = WorldScaleDefault;
	public static float WorldScaleStep = 0.02f;
	public static float WorldScaleMin = 0.4f;
	public static float WorldScaleMax = 2f;

	public static bool RoomScale = true;
	public static float RoomMaxGap = 1.2f;
	public static float RoomCatchupSpeed = 4f;

	public static bool ForceHeadHeight = true;
	public static float HeadFreeRadius = 0.1f;
	public static float HeadReturnRate = 2.5f;
	public static float HeadClampDown = 0.8f;
	public static float HeadClampUp = 0.4f;

	public static bool HandIk = true;
	public static Quaternion HandRotationLeft = new Quaternion(0.50093573f, -0.543948f, 0.58694124f, -0.32967266f);
	public static Quaternion HandRotationRight = new Quaternion(-0.5140907f, -0.5246648f, 0.54219013f, 0.40800428f);
	public static Vector3 HandOffsetLeft = new Vector3(-0.07287602f, 0.12933223f, 0.0078783315f);
	public static Vector3 HandOffsetRight = new Vector3(0.06890777f, 0.12328394f, 0.012888436f);
	public static float HandReachSlack = 0.02f;
	public static float ShoulderReach = 0.12f;

	public static bool ShouldShowLine(LinePolicy policy, bool onTarget)
	{
		return policy switch
		{
			LinePolicy.Always => true,
			LinePolicy.OnTarget => onTarget,
			_ => false
		};
	}

	public static void SaveHands()
	{
		ConfigFile config = new ConfigFile();
		config.SetValue("hands", "rotation_left", HandRotationLeft);
		config.SetValue("hands", "rotation_right", HandRotationRight);
		config.SetValue("hands", "offset_left", HandOffsetLeft);
		config.SetValue("hands", "offset_right", HandOffsetRight);
		config.Save(HandsPath);
		GD.Print($"[PratfallVR] hand tuning saved to {ProjectSettings.GlobalizePath(HandsPath)}");
	}

	public static void LoadHands()
	{
		ConfigFile config = new ConfigFile();
		if (config.Load(HandsPath) != Error.Ok)
		{
			return;
		}

		HandRotationLeft = config.GetValue("hands", "rotation_left", HandRotationLeft).AsQuaternion();
		HandRotationRight = config.GetValue("hands", "rotation_right", HandRotationRight).AsQuaternion();
		HandOffsetLeft = config.GetValue("hands", "offset_left", HandOffsetLeft).AsVector3();
		HandOffsetRight = config.GetValue("hands", "offset_right", HandOffsetRight).AsVector3();

		GD.Print("[PratfallVR] hand calibration loaded");
	}
}
