using Godot;

public partial class VrGraphics : Node
{
	private const int Interval = 15;

	private static readonly StringName SizeMultiplier = "render_target_size_multiplier";

	private int _frame;
	private bool _captured;
	private bool _sharpApplied;

	private bool _taa;
	private Viewport.ScreenSpaceAAEnum _screenAa;
	private Viewport.Msaa _msaa;
	private Viewport.Scaling3DModeEnum _scalingMode;
	private float _scale;
	private float _sharpness;
	private bool _dynamic;
	private Godot.Environment _aoEnvironment;
	private bool _aoOriginal;

	public override void _Ready()
	{
		ProcessPriority = 1008;
		SettingsManager.OnSettingsSaved = (System.Action)System.Delegate.Combine(
			SettingsManager.OnSettingsSaved, new System.Action(Reapply));
	}

	public override void _ExitTree()
	{
		SettingsManager.OnSettingsSaved = (System.Action)System.Delegate.Remove(
			SettingsManager.OnSettingsSaved, new System.Action(Reapply));
	}

	private void Reapply()
	{
		_frame = Interval - 1;
	}

	public override void _Process(double delta)
	{
		if (++_frame % Interval != 0)
		{
			return;
		}

		Viewport viewport = GetTree()?.Root;
		if (!GodotObject.IsInstanceValid(viewport))
		{
			return;
		}

		Capture(viewport);

		if (VrSettings.SharpImage)
		{
			ApplySharp(viewport);
		}
		else if (_sharpApplied)
		{
			RestoreSharp(viewport);
		}

		ApplyAo(VrSettings.DisableAo);
		ApplyMsaa(viewport);
		ApplyRenderScale();
	}

	private void ApplyMsaa(Viewport viewport)
	{
		Viewport.Msaa wanted = VrSettings.Msaa switch
		{
			1 => Viewport.Msaa.Disabled,
			2 => Viewport.Msaa.Msaa2X,
			3 => Viewport.Msaa.Msaa4X,
			4 => Viewport.Msaa.Msaa8X,
			_ => _msaa
		};

		if (viewport.Msaa3D != wanted)
		{
			viewport.Msaa3D = wanted;
			GD.Print($"[PratfallVR] msaa 3d {wanted}");
		}
	}

	private void ApplyRenderScale()
	{
		XRInterface xr = XRServer.PrimaryInterface;
		if (!GodotObject.IsInstanceValid(xr))
		{
			return;
		}

		float wanted = Mathf.Clamp(VrSettings.RenderScale, 0.5f, 2f);
		if (Mathf.IsEqualApprox(xr.Get(SizeMultiplier).AsSingle(), wanted))
		{
			return;
		}

		xr.Set(SizeMultiplier, wanted);

		GD.Print($"[PratfallVR] xr render scale {wanted:F2} "
			+ $"(read back {xr.Get(SizeMultiplier).AsSingle():F2}), target {xr.GetRenderTargetSize()}");
	}

	private void Capture(Viewport viewport)
	{
		if (_captured)
		{
			return;
		}

		_captured = true;
		_taa = viewport.UseTaa;
		_screenAa = viewport.ScreenSpaceAA;
		_msaa = viewport.Msaa3D;
		_scalingMode = viewport.Scaling3DMode;
		_scale = viewport.Scaling3DScale;
		_sharpness = viewport.FsrSharpness;
		_dynamic = DynamicResolutionManager.Instance.IsValid()
			&& DynamicResolutionManager.Instance.IsEnabled();

		XRInterface xr = XRServer.PrimaryInterface;
		string target = GodotObject.IsInstanceValid(xr)
			? $"{xr.GetRenderTargetSize()} x{xr.Get(SizeMultiplier).AsSingle():F2}"
			: "none";

		GD.Print($"[PratfallVR] graphics baseline taa {_taa} screen aa {_screenAa} msaa {_msaa} "
			+ $"scaling {_scalingMode} x{_scale:F2} fsr sharpness {_sharpness:F2} "
			+ $"dynamic resolution {_dynamic} xr target {target}");
	}

	private void ApplySharp(Viewport viewport)
	{
		_sharpApplied = true;

		if (viewport.UseTaa)
		{
			viewport.UseTaa = false;
		}

		if (viewport.ScreenSpaceAA != Viewport.ScreenSpaceAAEnum.Disabled)
		{
			viewport.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Disabled;
		}

		if (!Mathf.IsEqualApprox(viewport.Scaling3DScale, 1f))
		{
			viewport.Scaling3DScale = 1f;
		}

		if (viewport.FsrSharpness > 0f)
		{
			viewport.FsrSharpness = 0f;
		}

		if (DynamicResolutionManager.Instance.IsValid() && DynamicResolutionManager.Instance.IsEnabled())
		{
			DynamicResolutionManager.Instance.Disable();
		}
	}

	private void RestoreSharp(Viewport viewport)
	{
		_sharpApplied = false;

		viewport.UseTaa = _taa;
		viewport.ScreenSpaceAA = _screenAa;
		viewport.Scaling3DScale = _scale;
		viewport.FsrSharpness = _sharpness;

		GD.Print($"[PratfallVR] restored taa {_taa} screen aa {_screenAa} scale {_scale:F2}");

		if (_dynamic && DynamicResolutionManager.Instance.IsValid())
		{
			SettingsManager.Current.Video.ApplyDynamicResolution();
		}
	}

	private void ApplyAo(bool disable)
	{
		Godot.Environment environment = Environment();
		if (!GodotObject.IsInstanceValid(environment))
		{
			return;
		}

		if (environment != _aoEnvironment)
		{
			_aoEnvironment = environment;
			_aoOriginal = environment.SsaoEnabled;
			GD.Print($"[PratfallVR] new environment, ssao was {_aoOriginal}");
		}

		bool wanted = !disable && _aoOriginal;
		if (environment.SsaoEnabled != wanted)
		{
			environment.SsaoEnabled = wanted;
			GD.Print($"[PratfallVR] ssao {wanted}");
		}
	}

	private Godot.Environment Environment()
	{
		World3D world = GetTree()?.Root?.World3D;
		return GodotObject.IsInstanceValid(world) ? world.Environment : null;
	}
}
