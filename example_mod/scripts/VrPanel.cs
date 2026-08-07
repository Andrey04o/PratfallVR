using Godot;

public partial class VrPanel : Control
{
	private const string Version = "v1.0.0";
	private const string Author = "Andrey04o";
	private const string GithubUrl = "https://github.com/Andrey04o";
	private const string ItchUrl = "https://andrey04o.itch.io";

	private const string About =
		"Roomscale VR for Pratfall.\n\n"
		+ "Move with the left stick and turn with the right. Grip to grab and interact, "
		+ "release to throw with your own hand speed. The pickaxe digs where you point it, "
		+ "and your inventory rides on your wrist.\n\n"
		+ "Launch the game with  --xr-mode on";

	private const string Credits =
		"Controller model by Unity Technologies\n"
		+ "Button prompts from the Kenney input pack";

	private readonly Control[] _pages = new Control[2];
	private TabBar _tabs;

	public override void _Ready()
	{
		SetAnchorsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Stop;
		Visible = false;
		ZIndex = 100;

		OptionsUIViewController options = Find(GetTree().Root);
		AddBackground(options);

		VBoxContainer column = new VBoxContainer();
		column.SetAnchorsPreset(LayoutPreset.Center);
		column.CustomMinimumSize = new Vector2(1500f, 1300f);
		column.AddThemeConstantOverride("separation", 24);
		AddChild(column);

		AddTabs(options, column);

		PanelContainer frame = new PanelContainer();
		frame.SizeFlagsVertical = SizeFlags.ExpandFill;
		column.AddChild(frame);

		MarginContainer margin = new MarginContainer();
		margin.AddThemeConstantOverride("margin_left", 70);
		margin.AddThemeConstantOverride("margin_right", 70);
		margin.AddThemeConstantOverride("margin_top", 50);
		margin.AddThemeConstantOverride("margin_bottom", 50);
		frame.AddChild(margin);

		_pages[0] = BuildAbout();
		_pages[1] = BuildSettings();
		margin.AddChild(_pages[0]);
		margin.AddChild(_pages[1]);

		Button close = new Button { Text = "Back" };
		close.CustomMinimumSize = new Vector2(0f, 110f);
		close.AddThemeFontSizeOverride("font_size", 44);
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

	private void AddBackground(OptionsUIViewController options)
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
		shade.SetAnchorsPreset(LayoutPreset.FullRect);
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
		_tabs.AddTab("About");
		_tabs.AddTab("VR Settings");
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
		page.AddThemeConstantOverride("separation", 26);

		AddLogo(page);
		AddLabel(page, $"{Version}   by {Author}", 44);
		AddLabel(page, About, 36);

		HBoxContainer links = new HBoxContainer
		{
			Alignment = BoxContainer.AlignmentMode.Center
		};
		links.AddThemeConstantOverride("separation", 24);
		page.AddChild(links);

		AddLink(links, "GitHub", GithubUrl);
		AddLink(links, "itch.io", ItchUrl);

		AddLabel(page, Credits, 30);
		return page;
	}

	private Control BuildSettings()
	{
		VBoxContainer page = new VBoxContainer();
		page.AddThemeConstantOverride("separation", 22);

		AddToggle(page, "Camera roll on ragdoll", VrSettings.CameraRoll, value => VrSettings.CameraRoll = value);
		AddToggle(page, "Auto grab while gripping", VrSettings.AutoGrab, value => VrSettings.AutoGrab = value);
		AddToggle(page, "Hide controller models", VrSettings.HideControllers, value => VrSettings.HideControllers = value);
		AddToggle(page, "Hide crosshair", VrSettings.HideCrosshair, value => VrSettings.HideCrosshair = value);
		AddToggle(page, "Quest button glyphs", VrSettings.VrGlyphs, value => VrSettings.VrGlyphs = value);
		AddToggle(page, "Interaction lines", VrSettings.Grab, value => VrSettings.Grab = value);

		if (VrSettings.ShowDoubleHandOption)
		{
			AddToggle(page, "Two handed grabbing", VrSettings.DoubleHand, value => VrSettings.DoubleHand = value);
		}

		return page;
	}

	private static void AddLogo(Control parent)
	{
		Texture2D texture = VrAssets.LoadTexture("vr_logo.png");
		if (texture == null)
		{
			return;
		}

		parent.AddChild(new TextureRect
		{
			Texture = texture,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			CustomMinimumSize = new Vector2(0f, 420f)
		});
	}

	private static void AddLink(Control parent, string text, string url)
	{
		Button link = new Button { Text = text };
		link.CustomMinimumSize = new Vector2(320f, 96f);
		link.AddThemeFontSizeOverride("font_size", 36);
		link.Pressed += () => OS.ShellOpen(url);
		parent.AddChild(link);
	}

	private static void AddLabel(Control parent, string text, int size)
	{
		Label label = new Label
		{
			Text = text,
			AutowrapMode = TextServer.AutowrapMode.WordSmart,
			HorizontalAlignment = HorizontalAlignment.Center
		};
		label.AddThemeFontSizeOverride("font_size", size);
		label.AddThemeColorOverride("font_color", Colors.White);
		parent.AddChild(label);
	}

	private static void AddToggle(Control parent, string text, bool value, System.Action<bool> apply)
	{
		CheckButton toggle = new CheckButton
		{
			Text = text,
			ButtonPressed = value
		};
		toggle.CustomMinimumSize = new Vector2(0f, 96f);
		toggle.AddThemeFontSizeOverride("font_size", 40);
		toggle.Toggled += pressed => apply(pressed);
		parent.AddChild(toggle);
	}

	public void Toggle()
	{
		Visible = !Visible;
	}
}
