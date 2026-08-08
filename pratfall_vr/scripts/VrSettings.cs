using Godot;

public static class VrSettings
{
	private const string HandsPath = "user://pratfallvr_hands.cfg";
	private const string TriggersPath = "user://pratfallvr_triggers.cfg";
	private const string PanelsPath = "user://pratfallvr_panels.cfg";
	private const string ScalePath = "user://pratfallvr_scale.cfg";
	private const string SettingsPath = "user://pratfallvr_settings.cfg";
	private const int ScaleVersion = 2;
	private const int SettingsVersion = 2;
	private const int PanelsVersion = 3;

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

	public const float ReferenceWingspanDefault = 1.63f;
	public static float ReferenceWingspan = ReferenceWingspanDefault;

	public static bool RoomScale = true;
	public static float RoomMaxGap = 1.2f;
	public static float RoomCatchupSpeed = 4f;

	public static bool CameraRoll = false;
	public static float CameraRollStrength = 1f;

	public static bool SpectatorLook = false;

	public static bool SmoothTurn = false;
	public static float SmoothTurnSpeed = 120f;
	public static float SnapTurnAngle = 45f;
	public static float SnapTurnThreshold = 0.7f;
	public static float SnapTurnRelease = 0.3f;

	public static bool Tunneling = true;
	public static float TunnelingStrength = 0.6f;
	public static float TunnelingSpeed = 1.5f;
	public static float TunnelingFallSpeed = 3f;
	public static float TunnelingFadeIn = 0.3f;
	public static float TunnelingFadeOut = 1f;
	public static float TunnelingHold = 0.35f;
	public static bool NetSync = true;
	public static float NetSyncRate = 20f;
	public static float NetSyncSmoothing = 14f;

	public static bool HeadTilt = true;
	public static float HeadTiltScale = 1f;
	public static float HeadTiltLimit = 70f;
	public static float HeadTiltDeadzone = 2f;

	public static bool ForceHeadHeight = true;
	public static float HeadFreeRadius = 0.1f;
	public static float HeadReturnRate = 2.5f;
	public static float HeadClampDown = 0.8f;
	public static float HeadClampUp = 0.4f;

	public static bool Grab = true;
	public static bool DoubleHand = false;
	public static bool AutoGrab = true;
	public static float ArmThrowSpeed = 1.5f;
	public static bool DefuseGentleDrops = false;
	public static int PickaxeRange = 6;
	public static int PickaxeRangeStep = 1;
	public static bool PickaxeAimOnMesh = true;
	public static bool PickaxeLine = false;
	public static float PickaxeReticleScale = 0.03f;
	public static float PickaxeReticlePadding = 0.02f;
	public static Vector3 PickaxeAimOffset = new Vector3(0f, 0.60025775f, 0f);
	public static Vector3 PickaxeAimEuler = new Vector3(0f, 90f, 0f);
	public static float GripThreshold = 0.6f;
	public static float TriggerThreshold = 0.6f;
	public static float ThrowVelocityScale = 2.6f;
	public static float ThrowVelocityStep = 0.2f;
	public static float ThrowMaxSpeed = 30f;
	public static float ThrowAngularScale = 0.8f;

	public static string HonkIcon = "HornFakeSlot";
	public static float HonkIconScale = 2f;
	public static bool HideControllers = true;
	public static bool HideCrosshair = true;
	public static bool HidePrompts = false;
	public static bool Markers = true;
	public static float MarkerAngle = 4f;
	public static float MarkerNear = 1f;
	public static bool FocusOnStart = true;
	public static bool SharpImage = true;
	public static bool DisableAo = true;
	public static float RenderScale = 1f;
	public static int Msaa = 0;
	public static int HandUiInterval = 2;
	public const uint UiLayer = 1u << 17;
	public static bool VrGlyphs = true;

	public static readonly bool ShowDoubleHandOption =
		System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--vr-double-hand") >= 0;
	public static bool LineUsesSkinColor = true;
	public static float LineAlpha = 0.75f;
	public static Vector3 PromptOffset = new Vector3(-0.0728834f, 0.11687023f, 0.04749602f);
	public static Vector3 PromptEuler = new Vector3(-55f, 0f, 0f);
	public static float PromptUp = 0.07f;
	public static float PromptForward = 0.05f;
	public static Vector3 LeftPanelOffset = new Vector3(-0.044f, 0f, 0.03f);
	public static Vector3 LeftPanelEuler = FromColumns(
		0.1048464f, -0.3151797f, -0.94322276f,
		0.29772738f, -0.8950013f, 0.33216116f,
		-0.9488759f, -0.31564912f, -4.1229576e-08f);

	public static Vector3 RightPanelOffset = new Vector3(0.044178963f, 0f, 0.029522583f);
	public static Vector3 RightPanelEuler = FromColumns(
		0.105149366f, 0.31537366f, 0.94312406f,
		-0.29830533f, -0.89470506f, 0.3324409f,
		0.948661f, -0.31629488f, -2.7651378e-08f);

	private static Vector3 FromColumns(
		float xx, float xy, float xz,
		float yx, float yy, float yz,
		float zx, float zy, float zz)
	{
		Basis basis = new Basis(
			new Vector3(xx, xy, xz),
			new Vector3(yx, yy, yz),
			new Vector3(zx, zy, zz)).Orthonormalized();

		Vector3 euler = basis.GetEuler(EulerOrder.Yxz);
		return new Vector3(Mathf.RadToDeg(euler.X), Mathf.RadToDeg(euler.Y), Mathf.RadToDeg(euler.Z));
	}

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

	public static void SaveSettings()
	{
		ConfigFile config = new ConfigFile();

		config.SetValue("gameplay", "auto_grab", AutoGrab);
		config.SetValue("gameplay", "interaction_lines", Grab);
		config.SetValue("gameplay", "pickaxe_line", PickaxeLine);
		config.SetValue("gameplay", "pickaxe_range", PickaxeRange);
		config.SetValue("gameplay", "double_hand", DoubleHand);
		config.SetValue("gameplay", "head_tilt", HeadTilt);
		config.SetValue("gameplay", "net_sync", NetSync);

		config.SetValue("hud", "hide_controllers", HideControllers);
		config.SetValue("hud", "hide_crosshair", HideCrosshair);
		config.SetValue("hud", "hide_prompts", HidePrompts);
		config.SetValue("hud", "markers", Markers);
		config.SetValue("hud", "marker_angle", MarkerAngle);
		config.SetValue("hud", "glyphs", VrGlyphs);

		config.SetValue("comfort", "smooth_turn", SmoothTurn);
		config.SetValue("comfort", "turn_speed", SmoothTurnSpeed);
		config.SetValue("comfort", "snap_angle", SnapTurnAngle);
		config.SetValue("comfort", "camera_roll", CameraRoll);
		config.SetValue("comfort", "tunneling", Tunneling);
		config.SetValue("comfort", "tunneling_strength", TunnelingStrength);

		config.SetValue("graphics", "sharp_image", SharpImage);
		config.SetValue("graphics", "render_scale", RenderScale);
		config.SetValue("graphics", "msaa", Msaa);
		config.SetValue("graphics", "disable_ao", DisableAo);

		config.SetValue("meta", "version", SettingsVersion);

		config.Save(SettingsPath);
	}

	public static void LoadSettings()
	{
		ConfigFile config = new ConfigFile();
		if (config.Load(SettingsPath) != Error.Ok)
		{
			return;
		}

		AutoGrab = config.GetValue("gameplay", "auto_grab", AutoGrab).AsBool();
		Grab = config.GetValue("gameplay", "interaction_lines", Grab).AsBool();
		PickaxeLine = config.GetValue("gameplay", "pickaxe_line", PickaxeLine).AsBool();
		PickaxeRange = config.GetValue("gameplay", "pickaxe_range", PickaxeRange).AsInt32();
		DoubleHand = config.GetValue("gameplay", "double_hand", DoubleHand).AsBool();
		HeadTilt = config.GetValue("gameplay", "head_tilt", HeadTilt).AsBool();
		NetSync = config.GetValue("gameplay", "net_sync", NetSync).AsBool();

		HideControllers = config.GetValue("hud", "hide_controllers", HideControllers).AsBool();
		HideCrosshair = config.GetValue("hud", "hide_crosshair", HideCrosshair).AsBool();
		HidePrompts = config.GetValue("hud", "hide_prompts", HidePrompts).AsBool();
		Markers = config.GetValue("hud", "markers", Markers).AsBool();
		MarkerAngle = config.GetValue("hud", "marker_angle", MarkerAngle).AsSingle();
		VrGlyphs = config.GetValue("hud", "glyphs", VrGlyphs).AsBool();

		SmoothTurn = config.GetValue("comfort", "smooth_turn", SmoothTurn).AsBool();
		SmoothTurnSpeed = config.GetValue("comfort", "turn_speed", SmoothTurnSpeed).AsSingle();
		SnapTurnAngle = config.GetValue("comfort", "snap_angle", SnapTurnAngle).AsSingle();

		if (config.GetValue("meta", "version", 1).AsInt32() >= SettingsVersion)
		{
			CameraRoll = config.GetValue("comfort", "camera_roll", CameraRoll).AsBool();
		}

		Tunneling = config.GetValue("comfort", "tunneling", Tunneling).AsBool();
		TunnelingStrength = config.GetValue("comfort", "tunneling_strength", TunnelingStrength).AsSingle();

		SharpImage = config.GetValue("graphics", "sharp_image", SharpImage).AsBool();
		RenderScale = Mathf.Clamp(config.GetValue("graphics", "render_scale", RenderScale).AsSingle(), 0.5f, 2f);
		Msaa = Mathf.Clamp(config.GetValue("graphics", "msaa", Msaa).AsInt32(), 0, 4);
		DisableAo = config.GetValue("graphics", "disable_ao", DisableAo).AsBool();

		GD.Print($"[PratfallVR] settings loaded from {ProjectSettings.GlobalizePath(SettingsPath)}");
	}

	public static void SaveScale()
	{
		ConfigFile config = new ConfigFile();
		config.SetValue("scale", "world", WorldScale);
		config.SetValue("scale", "reference_wingspan", ReferenceWingspan);
		config.SetValue("scale", "version", ScaleVersion);
		config.Save(ScalePath);
		GD.Print($"[PratfallVR] world scale {WorldScale:F3} saved to {ProjectSettings.GlobalizePath(ScalePath)}");
	}

	public static void LoadScale()
	{
		ConfigFile config = new ConfigFile();
		if (config.Load(ScalePath) != Error.Ok)
		{
			return;
		}

		WorldScale = Mathf.Clamp(config.GetValue("scale", "world", WorldScale).AsSingle(), WorldScaleMin, WorldScaleMax);

		if (config.GetValue("scale", "version", 1).AsInt32() >= ScaleVersion)
		{
			ReferenceWingspan = config.GetValue("scale", "reference_wingspan", ReferenceWingspan).AsSingle();
		}

		GD.Print($"[PratfallVR] world scale {WorldScale:F3} loaded, reference wingspan {ReferenceWingspan:F3}");
	}

	public static void SavePanels()
	{
		ConfigFile config = new ConfigFile();
		config.SetValue("left", "offset", LeftPanelOffset);
		config.SetValue("left", "euler", LeftPanelEuler);
		config.SetValue("right", "offset", RightPanelOffset);
		config.SetValue("right", "euler", RightPanelEuler);
		config.SetValue("prompt", "offset", PromptOffset);
		config.SetValue("prompt", "euler", PromptEuler);
		config.SetValue("pickaxe_aim", "offset", PickaxeAimOffset);
		config.SetValue("pickaxe_aim", "euler", PickaxeAimEuler);
		config.SetValue("meta", "version", PanelsVersion);
		config.Save(PanelsPath);
		GD.Print($"[PratfallVR] panel layout written to {ProjectSettings.GlobalizePath(PanelsPath)}");
	}

	public static bool LoadPanels()
	{
		ConfigFile config = new ConfigFile();
		if (config.Load(PanelsPath) != Error.Ok)
		{
			SavePanels();
			return false;
		}

		LeftPanelOffset = config.GetValue("left", "offset", LeftPanelOffset).AsVector3();
		LeftPanelEuler = config.GetValue("left", "euler", LeftPanelEuler).AsVector3();
		RightPanelOffset = config.GetValue("right", "offset", RightPanelOffset).AsVector3();
		RightPanelEuler = config.GetValue("right", "euler", RightPanelEuler).AsVector3();
		PromptOffset = config.GetValue("prompt", "offset", PromptOffset).AsVector3();
		PromptEuler = config.GetValue("prompt", "euler", PromptEuler).AsVector3();
		PickaxeAimOffset = config.GetValue("pickaxe_aim", "offset", PickaxeAimOffset).AsVector3();
		PickaxeAimEuler = config.GetValue("pickaxe_aim", "euler", PickaxeAimEuler).AsVector3();

		GD.Print($"[PratfallVR] panel layout loaded, left {LeftPanelOffset} / {LeftPanelEuler}");
		return true;
	}

	public static void ReloadPanels()
	{
		LoadPanels();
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
