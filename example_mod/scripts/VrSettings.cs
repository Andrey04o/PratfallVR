using Godot;

public static class VrSettings
{
	private const string HandsPath = "user://pratfallvr_hands.cfg";
	private const string TriggersPath = "user://pratfallvr_triggers.cfg";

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

	public static bool CameraRoll = true;
	public static float CameraRollStrength = 1f;

	public static bool ForceHeadHeight = true;
	public static float HeadFreeRadius = 0.1f;
	public static float HeadReturnRate = 2.5f;
	public static float HeadClampDown = 0.8f;
	public static float HeadClampUp = 0.4f;

	public static bool Grab = true;
	public static bool DoubleHand = false;
	public static bool AutoGrab = true;
	public static float ArmThrowSpeed = 1.5f;
	public static int PickaxeRange = 4;
	public static int PickaxeRangeStep = 1;
	public static float GripThreshold = 0.6f;
	public static float TriggerThreshold = 0.6f;
	public static float ThrowVelocityScale = 2.6f;
	public static float ThrowVelocityStep = 0.2f;
	public static float ThrowMaxSpeed = 30f;
	public static float ThrowAngularScale = 0.8f;

	public static string HonkIcon = "HornFakeSlot";
	public static float HonkDuration = 0.4f;
	public static float HonkIconScale = 2f;
	public static Vector3 PromptOffset = new Vector3(0f, 0.10f, 0.02f);
	public static Vector3 PromptEuler = new Vector3(-55f, 0f, 0f);

	public static bool Triggers = true;
	public static float TriggerRadius = 0.13f;
	public static float BeltItemScale = 0.35f;
	public static float HapticAmplitude = 0.4f;
	public static float HapticDuration = 0.06f;

	public static Vector3 PickaxeTrigger = new Vector3(0f, -0.14f, 0.26f);
	public static Vector3 FlareTrigger = new Vector3(-0.20f, -0.30f, 0.18f);
	public static Vector3[] BeltTriggers =
	{
		new Vector3(-0.22f, -0.55f, -0.10f),
		new Vector3(0f, -0.55f, -0.18f),
		new Vector3(0.22f, -0.55f, -0.10f)
	};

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

	public static void SaveTriggers()
	{
		ConfigFile config = new ConfigFile();
		config.SetValue("triggers", "pickaxe", PickaxeTrigger);
		config.SetValue("triggers", "flare", FlareTrigger);
		config.SetValue("mode", "double_hand", DoubleHand);
		for (int i = 0; i < BeltTriggers.Length; i++)
		{
			config.SetValue("triggers", $"belt{i}", BeltTriggers[i]);
		}
		config.Save(TriggersPath);
		GD.Print($"[PratfallVR] trigger placement saved to {ProjectSettings.GlobalizePath(TriggersPath)}");
	}

	public static void LoadTriggers()
	{
		ConfigFile config = new ConfigFile();
		if (config.Load(TriggersPath) != Error.Ok)
		{
			return;
		}

		PickaxeTrigger = config.GetValue("triggers", "pickaxe", PickaxeTrigger).AsVector3();
		FlareTrigger = config.GetValue("triggers", "flare", FlareTrigger).AsVector3();
		DoubleHand = config.GetValue("mode", "double_hand", DoubleHand).AsBool();
		for (int i = 0; i < BeltTriggers.Length; i++)
		{
			BeltTriggers[i] = config.GetValue("triggers", $"belt{i}", BeltTriggers[i]).AsVector3();
		}

		GD.Print("[PratfallVR] trigger placement loaded");
	}
}
