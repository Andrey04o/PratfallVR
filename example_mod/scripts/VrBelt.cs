using System.Collections.Generic;
using Godot;

public partial class VrBelt : Node3D
{
	private VrHands _hands;
	private VrInput _input;
	private VrTriggers _triggers;
	private VrGrab _grab;

	private Player _player;
	private InventoryComponent _inventory;

	private readonly ulong[] _shown = new ulong[VrTriggers.BeltCount];
	private readonly Node3D[] _previews = new Node3D[VrTriggers.BeltCount];

	private bool _leftHeld;
	private bool _rightHeld;
	private int _frame;

	public void Setup(VrHands hands, VrInput input, VrTriggers triggers, VrGrab grab)
	{
		_hands = hands;
		_input = input;
		_triggers = triggers;
		_grab = grab;
	}

	public override void _Ready()
	{
		ProcessPriority = 995;
	}

	public void Bind(Player player)
	{
		_player = player;
		_inventory = player.InventoryComponent;
	}

	public void Unbind()
	{
		_player = null;
		_inventory = null;
		ClearPreviews();
	}

	public override void _Process(double delta)
	{
		if (!VrSettings.DoubleHand || !GodotObject.IsInstanceValid(_player) || _inventory == null || _input == null || VrUi.IsMenuMode())
		{
			return;
		}

		bool left = _input.GripLeft;
		bool right = _input.GripRight;

		HandleHand(right: false, held: left, wasHeld: _leftHeld);
		HandleHand(right: true, held: right, wasHeld: _rightHeld);

		_leftHeld = left;
		_rightHeld = right;

		if (++_frame % 10 == 0)
		{
			UpdatePreviews();
		}
	}

	private void HandleHand(bool right, bool held, bool wasHeld)
	{
		int trigger = right ? _triggers.RightTrigger : _triggers.LeftTrigger;
		int slot = trigger - VrTriggers.BeltStart;

		if (slot < 0 || slot >= VrTriggers.BeltCount)
		{
			return;
		}

		if (held && !wasHeld)
		{
			Retrieve(right, slot);
		}
		else if (!held && wasHeld)
		{
			Stow(right, slot);
		}
	}

	private void Retrieve(bool right, int slot)
	{
		if (_grab.HeldBy(right) != null)
		{
			return;
		}


		Node3D stored = _inventory.GetInteractable(slot);
		if (!GodotObject.IsInstanceValid(stored) || stored is not IEntity entity)
		{
			return;
		}

		InteractableComponent interactable = entity.InteractableComponent;
		if (!GodotObject.IsInstanceValid(interactable))
		{
			return;
		}

		_inventory.RemoveInteractableFromInventory(interactable);
		Deselect();
		_grab.GiveToHand(right, interactable);

		GD.Print($"[PratfallVR] took {interactable.GetInteractableName()} from belt slot {slot}");
	}

	private void Stow(bool right, int slot)
	{
		if (GodotObject.IsInstanceValid(_inventory.GetInteractable(slot)))
		{
			GD.Print($"[PratfallVR] belt slot {slot} occupied, item dropped");
			return;
		}

		if (!_grab.TakeFromHand(right, out InteractableComponent interactable))
		{
			return;
		}

		_inventory.SelectSlot(slot);
		_player.InteractableHolderComponent.PickupInteractable(interactable);
		Deselect();

		GD.Print($"[PratfallVR] stowed {interactable.GetInteractableName()} in belt slot {slot}");
	}

	private void Deselect()
	{
		if (_inventory.CurrentSelectedSlot != -1)
		{
			_inventory.SelectSlot(-1);
		}
	}

	private void UpdatePreviews()
	{
		for (int slot = 0; slot < VrTriggers.BeltCount; slot++)
		{
			Node3D stored = _inventory.GetInteractable(slot);
			ulong id = GodotObject.IsInstanceValid(stored) ? stored.GetInstanceId() : 0ul;

			if (id == _shown[slot])
			{
				continue;
			}

			_shown[slot] = id;
			BuildPreview(slot, stored);
		}
	}

	private void BuildPreview(int slot, Node3D source)
	{
		if (GodotObject.IsInstanceValid(_previews[slot]))
		{
			_previews[slot].QueueFree();
		}
		_previews[slot] = null;

		Node3D anchor = _triggers.Anchor(VrTriggers.BeltStart + slot);
		if (!GodotObject.IsInstanceValid(anchor) || !GodotObject.IsInstanceValid(source))
		{
			return;
		}

		Node3D preview = new Node3D
		{
			Name = "Preview",
			Scale = Vector3.One * VrSettings.BeltItemScale
		};
		anchor.AddChild(preview);

		Transform3D toRoot = source.GlobalTransform.AffineInverse();
		foreach (MeshInstance3D mesh in CollectMeshes(source))
		{
			MeshInstance3D copy = new MeshInstance3D
			{
				Mesh = mesh.Mesh,
				MaterialOverride = mesh.MaterialOverride,
				Transform = toRoot * mesh.GlobalTransform,
				CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
			};
			preview.AddChild(copy);
		}

		_previews[slot] = preview;
	}

	private static List<MeshInstance3D> CollectMeshes(Node node)
	{
		List<MeshInstance3D> meshes = new List<MeshInstance3D>();
		Gather(node, meshes);
		return meshes;
	}

	private static void Gather(Node node, List<MeshInstance3D> meshes)
	{
		if (node is MeshInstance3D mesh && mesh.Mesh != null)
		{
			meshes.Add(mesh);
		}

		foreach (Node child in node.GetChildren())
		{
			Gather(child, meshes);
		}
	}

	private void ClearPreviews()
	{
		for (int i = 0; i < _previews.Length; i++)
		{
			if (GodotObject.IsInstanceValid(_previews[i]))
			{
				_previews[i].QueueFree();
			}
			_previews[i] = null;
			_shown[i] = 0ul;
		}
	}
}
