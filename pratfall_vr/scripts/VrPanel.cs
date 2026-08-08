using Godot;

public partial class VrPanel : Control
{
	private const string Version = "1.0.0";
	private const string Author = "Andrey04o";
	private const string GithubUrl = "https://github.com/Andrey04o/PratfallVR";
	private const string ItchUrl = "https://andrey04o.itch.io/";
	private const string PeakUrl = "https://github.com/Andrey04o/PeakVR";

	private static readonly Color Dim = new Color(0.72f, 0.72f, 0.74f);
	private static readonly Color Hint = new Color(1f, 0.85f, 0.3f);
	private static readonly Color Good = new Color(0.4f, 1f, 0.5f);
	private static readonly Vector2 CardSize = new Vector2(1780f, 1960f);
	private static readonly Vector2 PageSize = new Vector2(0f, 1560f);

	private const float RowWidth = 1520f;
	private const float HalfWidth = 736f;
	private const int ToggleFont = 50;
	private const int SliderFont = 46;
	private const int ButtonFont = 52;

	private readonly System.Collections.Generic.List<Control> _pages = new System.Collections.Generic.List<Control>();
	private int _calibrationTab;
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

		AddPage("About", BuildAbout());
		AddPage("VR Settings", BuildSettings());
		AddPage("Comfort", BuildComfort());
		AddPage("VR Graphics", BuildGraphics());

		_calibrationTab = _pages.Count;
		AddPage("Calibration", BuildCalibration());

		if (VrModConfig.Available)
		{
			AddPage("Special", BuildSpecial());
		}

		foreach (Control page in _pages)
		{
			body.AddChild(page);
			page.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		}

		Button close = new Button { Text = "Back" };
		close.CustomMinimumSize = new Vector2(520f, 124f);
		close.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
		close.AddThemeFontSizeOverride("font_size", 54);
		close.Pressed += () =>
		{
			Visible = false;
			VrSettings.SaveSettings();
		};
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
		_tabs.TabChanged += index => Show((int)index);

		parent.AddChild(_tabs);
	}

	private void AddPage(string title, Control page)
	{
		_pages.Add(page);
		_tabs.AddTab(title);
		_tabs.CurrentTab = 0;
	}

	private void Show(int index)
	{
		for (int i = 0; i < _pages.Count; i++)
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
		page.AddThemeConstantOverride("separation", 12);
		page.Alignment = BoxContainer.AlignmentMode.Center;

		AddLogo(page);
		AddLabel(page, $"Version {Version}", 52, Dim);
		AddLabel(page, $"Created by {Author}", 62, Colors.White);

		if (!VrSmokeTest.Active)
		{
			AddLabel(page,
				"To play in VR, add \"--xr-mode on\" to the game's launch options.",
				44, Hint);
		}

		AddLink(page, $"GitHub  —  {GithubUrl}", GithubUrl);
		AddLink(page, $"My other games  —  {ItchUrl}", ItchUrl);
		AddLink(page, "Also check out my VR mod for PEAK", PeakUrl);

		VBoxContainer footer = new VBoxContainer();
		footer.AddThemeConstantOverride("separation", 2);
		page.AddChild(footer);

		AddLabel(footer, "Links open in your desktop web browser.", 38, Dim);
		AddLabel(footer, "Used Assets", 50, Colors.White);
		AddLabel(footer, "VR controller FBX model — Unity VR Template", 36, Dim);
		AddLabel(footer, "Input Prompts (1.5A) — created/distributed by Kenney (www.kenney.nl)", 36, Dim);
		AddLabel(footer, "License: Creative Commons Zero (CC0)", 36, Dim);

		return page;
	}

	private Control BuildSettings()
	{
		CenterContainer page = new CenterContainer();

		VBoxContainer column = new VBoxContainer();
		column.AddThemeConstantOverride("separation", 24);
		page.AddChild(column);

		AddToggle(column, "Auto grab while gripping", VrSettings.AutoGrab, value => VrSettings.AutoGrab = value);
		AddToggle(column, "Interaction lines", VrSettings.Grab, value => VrSettings.Grab = value);
		AddToggle(column, "Pickaxe aim line", VrSettings.PickaxeLine, value => VrSettings.PickaxeLine = value);
		AddToggle(column, "Hide interaction prompts", VrSettings.HidePrompts, value => VrSettings.HidePrompts = value);

		if (VrSettings.ShowDoubleHandOption)
		{
			AddToggle(column, "Two handed grabbing", VrSettings.DoubleHand, value => VrSettings.DoubleHand = value);
		}

		return page;
	}

	private Control BuildComfort()
	{
		CenterContainer page = new CenterContainer();

		VBoxContainer column = new VBoxContainer();
		column.AddThemeConstantOverride("separation", 30);
		page.AddChild(column);

		AddToggle(column, "Smooth turning", VrSettings.SmoothTurn, value => VrSettings.SmoothTurn = value);

		HBoxContainer turning = new HBoxContainer();
		turning.AddThemeConstantOverride("separation", 48);
		column.AddChild(turning);

		AddSlider(turning, "Turn speed", VrSettings.SmoothTurnSpeed, 45f, 240f, 5f, "{0:0} °/s",
			value => VrSettings.SmoothTurnSpeed = value, HalfWidth);
		AddSlider(turning, "Snap turn angle", VrSettings.SnapTurnAngle, 15f, 90f, 5f, "{0:0}°",
			value => VrSettings.SnapTurnAngle = value, HalfWidth);

		AddToggle(column, "Comfort vignette", VrSettings.Tunneling, value => VrSettings.Tunneling = value);

		AddSlider(column, "Vignette strength", VrSettings.TunnelingStrength, 0.1f, 1f, 0.05f, "{0:0.00}",
			value => VrSettings.TunnelingStrength = value);

		AddToggle(column, "Camera roll on ragdoll", VrSettings.CameraRoll, value => VrSettings.CameraRoll = value);

		return page;
	}

	private Control BuildGraphics()
	{
		CenterContainer page = new CenterContainer();

		VBoxContainer column = new VBoxContainer();
		column.AddThemeConstantOverride("separation", 30);
		page.AddChild(column);

		AddToggle(column, "Make image sharper", VrSettings.SharpImage, value => VrSettings.SharpImage = value);

		AddSlider(column, "Headset render scale", VrSettings.RenderScale, 0.6f, 2f, 0.05f, "{0:0.00}x",
			value => VrSettings.RenderScale = value);

		AddChoice(column, "Antialiasing (MSAA)",
			new[] { "Game default", "Off", "2x", "4x", "8x" },
			VrSettings.Msaa,
			index => VrSettings.Msaa = index);

		AddToggle(column, "Disable Ambient Occlusion", VrSettings.DisableAo, value => VrSettings.DisableAo = value);

		return page;
	}

	private static void AddChoice(Control parent, string text, string[] items, int selected, System.Action<int> apply)
	{
		VBoxContainer cell = new VBoxContainer();
		cell.CustomMinimumSize = new Vector2(RowWidth, 0f);
		cell.AddThemeConstantOverride("separation", 12);
		parent.AddChild(cell);

		Label caption = AddLabel(cell, text, SliderFont, Colors.White);
		caption.HorizontalAlignment = HorizontalAlignment.Left;

		HBoxContainer row = new HBoxContainer
		{
			Alignment = BoxContainer.AlignmentMode.Center
		};
		row.AddThemeConstantOverride("separation", 20);
		cell.AddChild(row);

		ButtonGroup group = new ButtonGroup();

		for (int i = 0; i < items.Length; i++)
		{
			int index = i;
			Button choice = new Button
			{
				Text = items[i],
				ToggleMode = true,
				ButtonGroup = group,
				ButtonPressed = i == selected
			};
			choice.CustomMinimumSize = new Vector2(288f, 110f);
			choice.AddThemeFontSizeOverride("font_size", 44);
			choice.Pressed += () =>
			{
				apply(index);
				VrSettings.SaveSettings();
			};
			row.AddChild(choice);
		}
	}

	private static void AddSlider(
		Control parent,
		string text,
		float value,
		float minimum,
		float maximum,
		float step,
		string format,
		System.Action<float> apply,
		float width = RowWidth)
	{
		VBoxContainer cell = new VBoxContainer();
		cell.CustomMinimumSize = new Vector2(width, 0f);
		cell.AddThemeConstantOverride("separation", 8);
		parent.AddChild(cell);

		HBoxContainer header = new HBoxContainer();
		header.AddThemeConstantOverride("separation", 20);
		cell.AddChild(header);

		Label caption = AddLabel(header, text, SliderFont, Colors.White);
		caption.AutowrapMode = TextServer.AutowrapMode.Off;
		caption.HorizontalAlignment = HorizontalAlignment.Left;
		caption.SizeFlagsHorizontal = SizeFlags.ExpandFill;

		Label readout = AddLabel(header, string.Format(format, value), SliderFont, Dim);
		readout.AutowrapMode = TextServer.AutowrapMode.Off;
		readout.HorizontalAlignment = HorizontalAlignment.Right;
		readout.CustomMinimumSize = new Vector2(280f, 0f);

		HSlider slider = new HSlider
		{
			MinValue = minimum,
			MaxValue = maximum,
			Step = step,
			Value = value
		};
		slider.CustomMinimumSize = new Vector2(0f, 56f);
		slider.ValueChanged += changed =>
		{
			apply((float)changed);
			readout.Text = string.Format(format, (float)changed);
		};
		slider.DragEnded += _ => VrSettings.SaveSettings();
		cell.AddChild(slider);
	}

	private Control BuildSpecial()
	{
		VBoxContainer page = new VBoxContainer();
		page.AddThemeConstantOverride("separation", 24);
		page.Alignment = BoxContainer.AlignmentMode.Center;

		AddLabel(page, "Universal Mod Config Menu", 56, Colors.White);
		AddLabel(page, "Detected. Every mod that supports it shares one settings page.", 38, Dim);

		AddAction(page, "Open the mod config menu", () =>
		{
			if (VrModConfig.Open())
			{
				Visible = false;
			}
		});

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
		if (!Visible || _tabs == null || _tabs.CurrentTab != _calibrationTab)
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
		button.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
		button.CustomMinimumSize = new Vector2(760f, 130f);
		button.AddThemeFontSizeOverride("font_size", ButtonFont);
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
		link.CustomMinimumSize = new Vector2(1560f, 130f);
		link.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
		link.AddThemeFontSizeOverride("font_size", ButtonFont);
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

	private static CheckButton AddToggle(Control parent, string text, bool value, System.Action<bool> apply)
	{
		CheckButton toggle = new CheckButton
		{
			Text = text,
			ButtonPressed = value
		};
		toggle.CustomMinimumSize = new Vector2(RowWidth, 116f);
		toggle.AddThemeFontSizeOverride("font_size", ToggleFont);
		toggle.Toggled += pressed =>
		{
			apply(pressed);
			VrSettings.SaveSettings();
		};
		parent.AddChild(toggle);
		return toggle;
	}

	public void Toggle()
	{
		Visible = !Visible;

		if (!Visible)
		{
			VrSettings.SaveSettings();
		}
	}
}
