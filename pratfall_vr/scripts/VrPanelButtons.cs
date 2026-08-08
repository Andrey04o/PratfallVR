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
	private int _honkGeneration;
	private int _trimGeneration;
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

		ulong profile = VrProfile.Begin();

		FindHonk();
		TrimInventory();
		PointAtHonk();

		VrProfile.End("panel-buttons", profile);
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
			PlayerHonkComponent honk = _player.PlayerHonkComponent;
			honk?.DoHonk(honk.VisibleThroughWallDuration);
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


	private void FindHonk()
	{
		if (_leftUi?.Surface == null || _honkGeneration == _leftUi.Generation)
		{
			return;
		}

		_honkGeneration = _leftUi.Generation;
		_scaled = false;
		_hovered = false;

		Control tools = _leftUi.Surface.FindChild("ToolsContainer", recursive: true, owned: false) as Control;
		if (!GodotObject.IsInstanceValid(tools))
		{
			_honk = null;
			return;
		}

		_honk = tools.FindChild(VrSettings.HonkIcon, recursive: true, owned: false) as Control;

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
		if (_rightUi?.Surface == null || _trimGeneration == _rightUi.Generation)
		{
			return;
		}

		_trimGeneration = _rightUi.Generation;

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

		GD.Print($"[PratfallVR] hid {hidden} non-slot controls in InventorySlots");
	}
}
