using Godot;

public partial class VrPanel : Control
{
	private const string Version = "1.0.0";
	private const string Author = "Andrey04o";
	private const string GithubUrl = "https://github.com/Andrey04o/PratfallVR";
	private const string ItchUrl = "https://andrey04o.itch.io/";
	private const string PeakUrl = "https://github.com/Andrey04o/PeakVR";

	private const int CalibrationTab = 2;

	private static readonly Color Dim = new Color(0.72f, 0.72f, 0.74f);
	private static readonly Color Hint = new Color(1f, 0.85f, 0.3f);
	private static readonly Color Good = new Color(0.4f, 1f, 0.5f);
	private static readonly Vector2 CardSize = new Vector2(1780f, 1960f);
	private static readonly Vector2 PageSize = new Vector2(0f, 1560f);

	private readonly Control[] _pages = new Control[3];
	private TabBar _tabs;
	private Label _readout;
	private Label _current;
	private Label _status;
	private float _suggested = VrSettings.WorldScaleDefault;
	private bool _gripsHeld;

	public override void _Ready()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Stop;
		ProcessMode = ProcessModeEnum.Always;
		Visible = false;
		ZIndex = 100;

		OptionsUIViewController options = Find(GetTree().Root);
		AddShade(options);

		CenterContainer center = new CenterContainer();
		center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(center);

		PanelContainer card = new PanelContainer();
		card.CustomMinimumSize = CardSize;
		card.AddThemeStyleboxOverride("panel", CardStyle());
		center.AddChild(card);

		MarginContainer inset = new MarginContainer();
		inset.AddThemeConstantOverride("margin_left", 64);
		inset.AddThemeConstantOverride("margin_right", 64);
		inset.AddThemeConstantOverride("margin_top", 48);
		inset.AddThemeConstantOverride("margin_bottom", 48);
		card.AddChild(inset);

		VBoxContainer column = new VBoxContainer();
		column.AddThemeConstantOverride("separation", 28);
		inset.AddChild(column);

		AddTabs(options, column);

		Control body = new Control
		{
			CustomMinimumSize = PageSize,
			ClipContents = true,
			MouseFilter = MouseFilterEnum.Ignore
		};
		body.SizeFlagsVertical = SizeFlags.ExpandFill;
		column.AddChild(body);

		_pages[0] = BuildAbout();
		_pages[1] = BuildSettings();
		_pages[2] = BuildCalibration();

		foreach (Control page in _pages)
		{
			body.AddChild(page);
			page.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		}

		Button close = new Button { Text = "Back" };
		close.CustomMinimumSize = new Vector2(520f, 124f);
		close.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
		close.AddThemeFontSizeOverride("font_size", 54);
		close.Pressed += () => Visible = false;
		column.AddChild(close);

		Show(0);
	}

	private static OptionsUIViewController Find(Node node)
	{
		if (node is OptionsUIViewController options)
		{
			return options;
		}

		foreach (Node child in node.GetChildren())
		{
			OptionsUIViewController found = Find(child);
			if (found != null)
			{
				return found;
			}
		}

		return null;
	}

	private static StyleBoxFlat CardStyle()
	{
		StyleBoxFlat style = new StyleBoxFlat
		{
			BgColor = new Color(0.055f, 0.094f, 0.129f, 0.98f),
			BorderColor = new Color(0.20f, 0.29f, 0.36f, 1f)
		};

		style.SetCornerRadiusAll(36);
		style.SetBorderWidthAll(5);
		style.SetContentMarginAll(0f);
		return style;
	}

	private void AddShade(OptionsUIViewController options)
	{
		Control shade;

		if (GodotObject.IsInstanceValid(options?.Background))
		{
			shade = (Control)options.Background.Duplicate((int)DuplicateFlags.Scripts);
			shade.Visible = true;
		}
		else
		{
			shade = new ColorRect { Color = new Color(0f, 0f, 0f, 0.7f) };
		}

		shade.MouseFilter = MouseFilterEnum.Stop;
		shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(shade);
	}

	private void AddTabs(OptionsUIViewController options, Control parent)
	{
		if (GodotObject.IsInstanceValid(options?.TabBar))
		{
			_tabs = (TabBar)options.TabBar.Duplicate((int)DuplicateFlags.Scripts);
			_tabs.ClearTabs();
		}
		else
		{
			_tabs = new TabBar();
		}

		_tabs.Visible = true;
		_tabs.AddThemeFontSizeOverride("font_size", 52);
		_tabs.AddTab("About");
		_tabs.AddTab("VR Settings");
		_tabs.AddTab("Calibration");
		_tabs.CurrentTab = 0;
		_tabs.TabChanged += index => Show((int)index);

		parent.AddChild(_tabs);
	}

	private void Show(int index)
	{
		for (int i = 0; i < _pages.Length; i++)
		{
			if (GodotObject.IsInstanceValid(_pages[i]))
			{
				_pages[i].Visible = i == index;
			}
		}
	}

	private Control BuildAbout()
	{
		VBoxContainer page = new VBoxContainer();
		page.AddThemeConstantOverride("separation", 16);
		page.Alignment = BoxContainer.AlignmentMode.Center;

		AddLogo(page);
		AddLabel(page, $"Version {Version}", 52, Dim);
		AddLabel(page, $"Created by {Author}", 62, Colors.White);

		AddLink(page, $"GitHub  —  {GithubUrl}", GithubUrl);
		AddLink(page, $"My other games  —  {ItchUrl}", ItchUrl);
		AddLink(page, "Also check out my VR mod for PEAK", PeakUrl);

		AddLabel(page, "Links open in your desktop web browser.", 38, Dim);

		AddLabel(page, "Used Assets", 50, Colors.White);
		AddLabel(page, "VR controller FBX model — Unity VR Template", 36, Dim);
		AddLabel(page, "Input Prompts (1.5A) — created/distributed by Kenney (www.kenney.nl)", 36, Dim);
		AddLabel(page, "License: Creative Commons Zero (CC0)", 36, Dim);

		return page;
	}

	private Control BuildSettings()
	{
		VBoxContainer page = new VBoxContainer();
		page.AddThemeConstantOverride("separation", 22);
		page.Alignment = BoxContainer.AlignmentMode.Center;

		AddToggle(page, "Camera roll on ragdoll", VrSettings.CameraRoll, value => VrSettings.CameraRoll = value);
		AddToggle(page, "Auto grab while gripping", VrSettings.AutoGrab, value => VrSettings.AutoGrab = value);
		AddToggle(page, "Hide controller models", VrSettings.HideControllers, value => VrSettings.HideControllers = value);
		AddToggle(page, "Hide crosshair", VrSettings.HideCrosshair, value => VrSettings.HideCrosshair = value);
		AddToggle(page, "Quest button glyphs", VrSettings.VrGlyphs, value => VrSettings.VrGlyphs = value);
		AddToggle(page, "Interaction lines", VrSettings.Grab, value => VrSettings.Grab = value);
		AddToggle(page, "Pickaxe aim line", VrSettings.PickaxeLine, value => VrSettings.PickaxeLine = value);
		AddToggle(page, "Head tilts with headset", VrSettings.HeadTilt, value => VrSettings.HeadTilt = value);
		AddToggle(page, "Share VR pose with players", VrSettings.NetSync, value => VrSettings.NetSync = value);

		if (VrSettings.ShowDoubleHandOption)
		{
			AddToggle(page, "Two handed grabbing", VrSettings.DoubleHand, value => VrSettings.DoubleHand = value);
		}

		return page;
	}

	private Control BuildCalibration()
	{
		VBoxContainer page = new VBoxContainer();
		page.AddThemeConstantOverride("separation", 16);
		page.Alignment = BoxContainer.AlignmentMode.Center;

		AddLabel(page,
			"Stand up straight in a T-pose: arms straight out to your sides,\n"
			+ "controllers level with your shoulders.",
			50, Colors.White);
		AddLabel(page, "Then squeeze BOTH GRIP buttons at once to save.", 54, Hint);

		AddPicture(page, "tpose.png", 820f);

		_readout = AddLabel(page, "Controllers not tracked.", 54, Colors.White);
		_current = AddLabel(page, string.Empty, 44, new Color(0.7f, 0.8f, 1f));
		_status = AddLabel(page, string.Empty, 46, Good);

		HBoxContainer row = new HBoxContainer
		{
			Alignment = BoxContainer.AlignmentMode.Center
		};
		row.AddThemeConstantOverride("separation", 32);
		page.AddChild(row);

		AddAction(row, "Save", () => Apply(_suggested, "Saved"));
		AddAction(row, "Reset to Default", () => Apply(VrSettings.WorldScaleDefault, "Reset to default"));

		return page;
	}

	private void Apply(float scale, string label)
	{
		VrRig rig = VrRig.Instance;
		if (!GodotObject.IsInstanceValid(rig))
		{
			_status.Text = "VR is not running.";
			return;
		}

		rig.ApplyWorldScale(scale);
		_status.Text = $"{label} — world scale {VrSettings.WorldScale:F3}";
	}

	public override void _Process(double delta)
	{
		if (!Visible || _tabs == null || _tabs.CurrentTab != CalibrationTab)
		{
			_gripsHeld = false;
			return;
		}

		VrRig rig = VrRig.Instance;
		if (!GodotObject.IsInstanceValid(rig))
		{
			_readout.Text = "VR is not running.";
			_current.Text = string.Empty;
			_gripsHeld = false;
			return;
		}

		bool tracked = rig.TryMeasureWingspan(out float wingspan, out float suggested);

		_current.Text = $"Current world scale {VrSettings.WorldScale:F3}";

		if (!tracked)
		{
			_readout.Text = "Controllers not tracked.";
			_gripsHeld = false;
			return;
		}

		_suggested = suggested;
		_readout.Text = $"Your wingspan {wingspan:F2} m      New world scale {suggested:F3}";
		_current.Text = $"Current world scale {VrSettings.WorldScale:F3}"
			+ $"      Reference wingspan {VrSettings.ReferenceWingspan:F2} m";

		bool grips = rig.BothGripsHeld;
		if (grips && !_gripsHeld)
		{
			Apply(_suggested, "Saved");
		}
		_gripsHeld = grips;
	}

	private static void AddAction(Control parent, string text, System.Action pressed)
	{
		Button button = new Button { Text = text };
		button.CustomMinimumSize = new Vector2(560f, 124f);
		button.AddThemeFontSizeOverride("font_size", 46);
		button.Pressed += pressed;
		parent.AddChild(button);
	}

	private static void AddPicture(Control parent, string fileName, float height)
	{
		Texture2D texture = VrAssets.LoadTexture(fileName);
		if (texture == null)
		{
			return;
		}

		parent.AddChild(new TextureRect
		{
			Texture = texture,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			CustomMinimumSize = new Vector2(0f, height)
		});
	}

	private static void AddLogo(Control parent)
	{
		Texture2D texture = VrAssets.LoadTexture("vr_logo_full.png");
		if (texture == null)
		{
			AddLabel(parent, "Pratfall VR", 96, Colors.White);
			return;
		}

		parent.AddChild(new TextureRect
		{
			Texture = texture,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			CustomMinimumSize = new Vector2(0f, 600f)
		});
	}

	private static void AddLink(Control parent, string text, string url)
	{
		Button link = new Button { Text = text };
		link.CustomMinimumSize = new Vector2(1560f, 124f);
		link.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
		link.AddThemeFontSizeOverride("font_size", 46);
		link.Pressed += () => OS.ShellOpen(url);
		parent.AddChild(link);
	}

	private static Label AddLabel(Control parent, string text, int size, Color color)
	{
		Label label = new Label
		{
			Text = text,
			AutowrapMode = TextServer.AutowrapMode.WordSmart,
			HorizontalAlignment = HorizontalAlignment.Center
		};
		label.AddThemeFontSizeOverride("font_size", size);
		label.AddThemeColorOverride("font_color", color);
		parent.AddChild(label);
		return label;
	}

	private static void AddToggle(Control parent, string text, bool value, System.Action<bool> apply)
	{
		CheckButton toggle = new CheckButton
		{
			Text = text,
			ButtonPressed = value
		};
		toggle.CustomMinimumSize = new Vector2(1440f, 124f);
		toggle.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
		toggle.AddThemeFontSizeOverride("font_size", 52);
		toggle.Toggled += pressed => apply(pressed);
		parent.AddChild(toggle);
	}

	public void Toggle()
	{
		Visible = !Visible;
	}
}
