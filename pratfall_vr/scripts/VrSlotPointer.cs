using Godot;

public partial class VrSlotPointer : Node3D
{
	private const float HoverScale = 1.12f;
	private const float MissLength = 0.6f;

	private VrHands _hands;
	private VrHandUi _panel;
	private VrInput _input;
	private InventorySlot _hovered;

	public bool IsPointing { get; private set; }

	public void Setup(VrHands hands, VrHandUi panel, VrInput input)
	{
		_hands = hands;
		_panel = panel;
		_input = input;
	}

	public override void _Ready()
	{
		ProcessPriority = 996;
	}

	public override void _ExitTree()
	{
		SetHovered(null);
	}

	public override void _Process(double delta)
	{
		if (!GodotObject.IsInstanceValid(_hands) || !GodotObject.IsInstanceValid(_panel))
		{
			return;
		}

		if (VrUi.IsMenuMode() || !_panel.IsShown || !_hands.TryGetLeftRay(out Vector3 origin, out Vector3 direction))
		{
			Clear();
			return;
		}

		if (!_panel.TryProject(origin, direction, out Vector2 pixel, out Vector3 hit))
		{
			Clear();
			ShowLine(VrSettings.SlotLine == VrSettings.LinePolicy.Always, origin + direction * MissLength);
			return;
		}

		int index = FindSlot(pixel, out InventorySlot slot);
		SetHovered(slot);
		ShowLine(VrSettings.ShouldShowLine(VrSettings.SlotLine, slot != null), hit);

		if (GodotObject.IsInstanceValid(_input))
		{
			_input.SuppressLeftTrigger = slot != null;
		}

		if (slot != null && _hands.LeftJustPressed)
		{
			Select(index);
		}
	}

	private void Clear()
	{
		SetHovered(null);
		IsPointing = false;
		_hands.HideLine(right: false);

		if (GodotObject.IsInstanceValid(_input))
		{
			_input.SuppressLeftTrigger = false;
		}
	}

	private void ShowLine(bool visible, Vector3 target)
	{
		IsPointing = visible;

		if (visible)
		{
			_hands.SetLine(right: false, target);
		}
		else
		{
			_hands.HideLine(right: false);
		}
	}

	private static int FindSlot(Vector2 pixel, out InventorySlot slot)
	{
		slot = null;

		InventoryUIController ui = InventoryUIController.Instance;
		if (!GodotObject.IsInstanceValid(ui) || ui.Slots == null)
		{
			return -1;
		}

		for (int i = 0; i < ui.Slots.Length; i++)
		{
			InventorySlot candidate = ui.Slots[i];
			if (i == ui.HandSlot || !GodotObject.IsInstanceValid(candidate) || !candidate.IsVisibleInTree())
			{
				continue;
			}

			if (candidate.GetGlobalRect().HasPoint(pixel))
			{
				slot = candidate;
				return i;
			}
		}

		return -1;
	}

	private void SetHovered(InventorySlot slot)
	{
		if (_hovered == slot)
		{
			return;
		}

		if (GodotObject.IsInstanceValid(_hovered))
		{
			_hovered.Scale = Vector2.One;
		}

		_hovered = slot;

		if (GodotObject.IsInstanceValid(_hovered))
		{
			_hovered.PivotOffset = _hovered.Size * 0.5f;
			_hovered.Scale = Vector2.One * HoverScale;
		}
	}

	private static void Select(int index)
	{
		Player player = Player.LocalPlayer;
		if (!GodotObject.IsInstanceValid(player) || index < 0)
		{
			return;
		}

		InventoryComponent inventory = player.InventoryComponent;
		if (inventory != null)
		{
			inventory.SetCurrentSelectedSlot(index);
		}
	}
}
