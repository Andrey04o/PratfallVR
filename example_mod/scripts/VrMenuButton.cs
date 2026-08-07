using Godot;

public partial class VrMenuButton : Node
{
	private const int Interval = 15;
	private const string ButtonName = "VrModButton";
	private const int IconWidth = 110;

	private int _frame;
	private VrPanel _panel;
	private Texture2D _icon;
	private bool _iconLoaded;

	public override void _Ready()
	{
		ProcessPriority = 1010;
	}

	public override void _Process(double delta)
	{
		if (++_frame % Interval != 0)
		{
			return;
		}

		MainMenuUIViewController main = MainMenuUIViewController.Instance;
		if (GodotObject.IsInstanceValid(main))
		{
			Attach(main.ModButton, main.RootControl);
		}

		PauseMenuUIViewController pause = PauseMenuUIViewController.Instance;
		if (GodotObject.IsInstanceValid(pause))
		{
			Attach(pause.MainMenuButton, pause.RootControl);
		}
	}

	private void Attach(Button template, Control root)
	{
		if (!GodotObject.IsInstanceValid(template) || template.GetParent() is not Control parent)
		{
			return;
		}

		if (GodotObject.IsInstanceValid(parent.FindChild(ButtonName, recursive: false, owned: false)))
		{
			return;
		}

		Button button = (Button)template.Duplicate((int)(DuplicateFlags.Groups | DuplicateFlags.Scripts));
		button.Name = ButtonName;
		button.Text = "Pratfall VR";
		button.Visible = true;
		ApplyIcon(button);

		parent.AddChild(button);
		parent.MoveChild(button, template.GetIndex() + 1);

		Control owner = root;
		button.Pressed += () => Open(owner);

		GD.Print($"[PratfallVR] added VR button under {parent.Name}");
	}

	private void ApplyIcon(Button button)
	{
		if (!_iconLoaded)
		{
			_iconLoaded = true;
			_icon = VrAssets.LoadTexture("vr_logo_transparent.png");
		}

		if (_icon == null)
		{
			return;
		}

		button.Icon = _icon;
		button.ExpandIcon = false;
		button.AddThemeConstantOverride("icon_max_width", IconWidth);

		foreach (Node child in button.GetChildren())
		{
			if (child is TextureRect rect)
			{
				rect.Texture = _icon;
				rect.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
			}
		}
	}

	private void Open(Control root)
	{
		if (!GodotObject.IsInstanceValid(_panel))
		{
			_panel = new VrPanel { Name = "VrModPanel" };

			Node host = GodotObject.IsInstanceValid(root) ? root : GetTree().Root;
			host.AddChild(_panel);
		}

		_panel.Toggle();
	}
}
