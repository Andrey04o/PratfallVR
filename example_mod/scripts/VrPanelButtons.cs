using System.Collections.Generic;
using System.Reflection;
using Godot;

public partial class VrPanelButtons : Node3D
{
	private VrHands _hands;
	private VrInput _input;
	private VrHandUi _leftUi;
	private VrHandUi _rightUi;
	private Player _player;

	private Control _honk;
	private bool _moved;
	private bool _trimmed;
	private bool _hovered;
	private bool _scaled;
	private bool _pressed;

	public void Setup(VrHands hands, VrInput input, VrHandUi leftUi, VrHandUi rightUi)
	{
		_hands = hands;
		_input = input;
		_leftUi = leftUi;
		_rightUi = rightUi;
	}

	public override void _Ready()
	{
		ProcessPriority = 1003;
		RenameThrowPrompt();
	}

	public void Bind(Player player)
	{
		_player = player;
	}

	public void Unbind()
	{
		_player = null;
	}

	public override void _Process(double delta)
	{
		if (!GodotObject.IsInstanceValid(_player))
		{
			return;
		}

		FindHonk();
		TrimInventory();
		PointAtHonk();
	}

	private void PointAtHonk()
	{
		if (!GodotObject.IsInstanceValid(_honk) || VrUi.IsMenuMode() || !_leftUi.IsShown)
		{
			SetHovered(false);
			return;
		}

		if (!_scaled && _honk.Size.X > 1f)
		{
			_honk.PivotOffset = _honk.Size * 0.5f;
			_honk.Scale = Vector2.One * VrSettings.HonkIconScale;
			_scaled = true;
		}

		if (!_hands.TryGetRay(out Vector3 origin, out Vector3 direction)
			|| !_leftUi.TryProject(origin, direction, out Vector2 pixel, out Vector3 hit)
			|| !_honk.GetGlobalRect().HasPoint(pixel))
		{
			SetHovered(false);
			return;
		}

		SetHovered(true);
		_hands.SetLine(right: true, hit);

		bool pressed = _hands.PointerJustPressed;
		if (pressed && !_pressed)
		{
			_player.PlayerHonkComponent?.DoHonk(VrSettings.HonkDuration);
		}
		_pressed = pressed;
	}

	private void SetHovered(bool value)
	{
		if (_hovered != value)
		{
			_hovered = value;
			if (GodotObject.IsInstanceValid(_honk))
			{
				float scale = VrSettings.HonkIconScale * (value ? 1.15f : 1f);
				_honk.Scale = Vector2.One * scale;
			}
		}

		if (!value)
		{
			_pressed = false;
		}

		if (_input != null)
		{
			_input.SuppressRightTrigger = value;
		}
	}

	private static void RenameThrowPrompt()
	{
		FieldInfo field = typeof(InputActions).GetField(
			"InputActionNameOverrides",
			BindingFlags.NonPublic | BindingFlags.Static);

		if (field?.GetValue(null) is Dictionary<string, string> overrides)
		{
			overrides["drop_item"] = "Drop / Throw (release)";
			GD.Print("[PratfallVR] throw prompt renamed to 'Throw (release)'");
		}
		else
		{
			GD.PrintErr("[PratfallVR] could not reach InputActionNameOverrides");
		}
	}

	private void FindHonk()
	{
		if (_moved || _leftUi?.Surface == null)
		{
			return;
		}

		Control tools = _leftUi.Surface.FindChild("ToolsContainer", recursive: true, owned: false) as Control;
		if (!GodotObject.IsInstanceValid(tools))
		{
			return;
		}

		_honk = tools.FindChild(VrSettings.HonkIcon, recursive: true, owned: false) as Control;
		_moved = true;

		int hidden = 0;
		if (GodotObject.IsInstanceValid(_honk))
		{
			_honk.PivotOffset = _honk.Size * 0.5f;
			_honk.Scale = Vector2.One * VrSettings.HonkIconScale;
			_honk.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;

			if (_honk is BoxContainer box)
			{
				box.Alignment = BoxContainer.AlignmentMode.Center;
			}

			foreach (Node child in _honk.GetChildren())
			{
				if (child is Control control && child.GetType().Name.Contains("ButtonPrompt"))
				{
					control.Visible = false;
					hidden++;
				}
			}
		}

		GD.Print($"[PratfallVR] honk icon is '{_honk?.Name}', hid {hidden} prompts");
	}

	private void TrimInventory()
	{
		if (_trimmed || _rightUi?.Surface == null)
		{
			return;
		}

		Control slots = _rightUi.Surface.FindChild("InventorySlots", recursive: true, owned: false) as Control;
		if (!GodotObject.IsInstanceValid(slots))
		{
			return;
		}

		int hidden = 0;
		foreach (Node child in slots.GetChildren())
		{
			if (child is Control control && child is not InventorySlot)
			{
				control.Visible = false;
				hidden++;
			}
		}

		_trimmed = true;
		GD.Print($"[PratfallVR] hid {hidden} non-slot controls in InventorySlots");
	}
}
