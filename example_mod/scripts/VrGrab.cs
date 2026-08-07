using System;
using Godot;
using Godot.Collections;

public partial class VrGrab : Node3D
{
	private VrHands _hands;
	private VrInput _input;
	private VrRig _rig;
	private VrTriggers _triggers;
	private VrSlotPointer _pointer;
	private VrInteraction _interactionView;

	private Player _player;
	private InteractionComponent _interaction;

	private readonly VrGrabber[] _grabbers = new VrGrabber[2];
	private readonly Area3D[] _areas = new Area3D[2];
	private readonly Node3D[] _anchors = new Node3D[2];
	private readonly bool[] _held = new bool[2];
	private readonly bool[] _latched = new bool[2];
	private readonly bool[] _primaryHeld = new bool[2];
	private readonly float[] _primaryDuration = new float[2];

	private Action<InteractableHolderComponent, InteractableComponent> _autoSlot;
	private Node3D _originalHold;
	private Node3D _handHold;
	private bool _activeHand = true;

	private const float ThrowMarker = 0.001f;
	private const int DefuseFrames = 6;

	private InteractableComponent _defusing;
	private int _defuseFrames;

	private static readonly StringName LastInteractable = "_lastInteractable";
	private static readonly StringName WaitForInteractionUp = "_waitForInteractionActionUp";
	private static readonly StringName InteractionDuration = "_currentInteractionDuration";

	private static int Index(bool right) => right ? 1 : 0;

	public InteractableComponent HeldBy(bool right)
	{
		if (!right)
		{
			return _grabbers[0]?.Held;
		}

		InteractableHolderComponent holder = _player?.InteractableHolderComponent;
		return holder != null && holder.IsHoldingItem ? holder.CurrentlyHeldInteractable : null;
	}

	public void Setup(VrHands hands, VrInput input, VrRig rig)
	{
		_hands = hands;
		_input = input;
		_rig = rig;
	}

	public void SetTriggers(VrTriggers triggers)
	{
		_triggers = triggers;
	}

	public void SetSlotPointer(VrSlotPointer pointer)
	{
		_pointer = pointer;
	}

	public void SetInteractionView(VrInteraction interaction)
	{
		_interactionView = interaction;
	}

	public override void _Ready()
	{
		ProcessPriority = 997;

		Create(right: false, _hands.LeftAim, _hands.Left);
		Create(right: true, _hands.RightAim, _hands.Right);
	}

	private void Create(bool right, XRController3D aim, XRController3D grip)
	{
		int index = Index(right);

		_anchors[index] = new Node3D { Name = right ? "RightGrabAnchor" : "LeftGrabAnchor" };
		aim.AddChild(_anchors[index]);

		_grabbers[index] = new VrGrabber { Name = right ? "RightGrabber" : "LeftGrabber" };
		grip.AddChild(_grabbers[index]);
	}

	public void Bind(Player player)
	{
		_player = player;
		_interaction = GodotObject.IsInstanceValid(player) ? player.InteractionComponent : null;

		_grabbers[0]?.Setup(player, right: false);
		_grabbers[1]?.Setup(player, right: true);

		InteractableHolderComponent holder = player.InteractableHolderComponent;
		if (holder != null)
		{
			_autoSlot = holder.OnBeforePickupInteractable;
			if (VrSettings.DoubleHand)
			{
				holder.OnBeforePickupInteractable = null;
			}

			_originalHold = holder.HoldTransform;
			_handHold = new Node3D
			{
				Name = "VrHoldTransform",
				Rotation = new Vector3(0f, Mathf.Pi, 0f)
			};
			_hands.Right.AddChild(_handHold);
			holder.HoldTransform = _handHold;

			GD.Print("[PratfallVR] hold transform moved to the right hand, inventory auto-slot disabled");
		}

		BuildAreas();
	}

	public void Unbind()
	{
		foreach (VrGrabber grabber in _grabbers)
		{
			if (grabber != null && grabber.IsHolding)
			{
				grabber.DropWithoutThrow();
			}
		}

		InteractableHolderComponent holder = _player?.InteractableHolderComponent;
		if (holder != null)
		{
			holder.OnBeforePickupInteractable = _autoSlot;
			if (GodotObject.IsInstanceValid(_originalHold))
			{
				holder.HoldTransform = _originalHold;
			}
		}

		if (GodotObject.IsInstanceValid(_handHold))
		{
			_handHold.QueueFree();
		}
		_handHold = null;

		_player = null;
		_interaction = null;
	}

	private void BuildAreas()
	{
		if (_interaction == null || GodotObject.IsInstanceValid(_areas[0]))
		{
			return;
		}

		Area3D source = _interaction.InteractionArea;
		CollisionShape3D sourceShape = _interaction.InteractionAreaCollider;
		if (!GodotObject.IsInstanceValid(source) || !GodotObject.IsInstanceValid(sourceShape))
		{
			return;
		}

		for (int i = 0; i < 2; i++)
		{
			Area3D area = new Area3D
			{
				Name = "GrabArea",
				CollisionLayer = 0,
				CollisionMask = source.CollisionMask,
				Monitoring = true,
				Monitorable = false
			};

			area.AddChild(new CollisionShape3D
			{
				Name = "GrabShape",
				Shape = sourceShape.Shape?.Duplicate() as Shape3D,
				Transform = sourceShape.Transform
			});

			_anchors[i].AddChild(area);
			area.Transform = source.Transform;
			_areas[i] = area;
		}

		GD.Print($"[PratfallVR] grab areas built, mask {source.CollisionMask}");
	}

	public override void _Process(double delta)
	{
		if (!GodotObject.IsInstanceValid(_player) || _input == null || VrUi.IsMenuMode())
		{
			if (_input != null)
			{
				_input.InteractPressed = false;
			}
			return;
		}

		ulong profile = VrProfile.Begin();

		BuildAreas();
		Defuse();
		LatchOnInteraction();

		bool blockRight = false;

		for (int i = 0; i < 2; i++)
		{
			bool right = i == 1;
			bool grip = right ? _input.GripRight : _input.GripLeft;
			bool blocked;

			if (!right && !VrSettings.DoubleHand)
			{
				_held[i] = grip;
				continue;
			}

			if (grip && !_held[i])
			{
				if (VrSettings.DoubleHand)
				{
					_interactionView?.SetHand(right);
				}
				_latched[i] = false;
				blocked = Press(right);
			}
			else if (!grip && _held[i])
			{
				Release(right);
				blocked = false;
			}
			else
			{
				bool full = HeldBy(right) != null || HoldsPickaxe(right);
				blocked = grip && full;

				if (full)
				{
					_latched[i] = true;
				}

				if (grip && VrSettings.AutoGrab && !full && !_latched[i] && !InTrigger(right))
				{
					blocked = Press(right);
				}
			}

			if (grip)
			{
				blockRight = blocked;
				_activeHand = right;
			}

			if (!right)
			{
				HandlePrimaryAction(right, grip);
			}

			_held[i] = grip;
		}

		bool gripping = _input.GripLeft || _input.GripRight;
		_input.InteractPressed = gripping
			&& VrSettings.Grab
			&& !blockRight
			&& !InTrigger(_activeHand)
			&& !VanillaTargetIsPickable();

		LatchOnInteraction();

		DrawLine(right: false);
		VrProfile.End("grab", profile);
	}

	public bool TryGrabNearest(bool right)
	{
		if (HeldBy(right) != null)
		{
			return false;
		}

		InteractableComponent target = FindTarget(right);
		if (target == null || !target.CanBePickedUp)
		{
			return false;
		}

		TakeFromAnyHolder(target);

		if (right)
		{
			_player.InteractableHolderComponent?.PickupInteractable(target);
			return true;
		}

		return _grabbers[0].TryGrab(target);
	}

	private bool Press(bool right)
	{
		if (!VrSettings.Grab || InTrigger(right) || HoldsPickaxe(right))
		{
			return true;
		}

		VrGrabber grabber = _grabbers[Index(right)];
		if (grabber.IsHolding)
		{
			return true;
		}

		InteractableComponent target = FindTarget(right);
		if (target == null || !target.CanBePickedUp)
		{
			return false;
		}

		TakeFromAnyHolder(target);

		if (right)
		{
			_player.InteractableHolderComponent?.PickupInteractable(target);
		}
		else
		{
			grabber.TryGrab(target);
		}

		return true;
	}

	private void Release(bool right)
	{
		ReadVelocity(right ? _hands.Right : _hands.Left, out Vector3 linear, out Vector3 angular);

		if (!right)
		{
			VrGrabber grabber = _grabbers[0];
			if (grabber.IsHolding)
			{
				grabber.Release(linear, angular);
			}
			return;
		}

		InteractableHolderComponent holder = _player.InteractableHolderComponent;
		if (holder == null || !holder.IsHoldingItem)
		{
			return;
		}

		InteractableComponent interactable = holder.CurrentlyHeldInteractable;
		float speed = linear.Length();
		bool thrown = speed > VrSettings.ArmThrowSpeed;

		Node3D entity = interactable.GetEntity<Node3D>();
		Transform3D released = GodotObject.IsInstanceValid(entity) ? entity.GlobalTransform : default;

		holder.DropCurrentlyHeldInteractable(thrown ? ThrowMarker : 0f);

		if (interactable.GetEntity<Node3D>() is RigidBody3D body && linear.IsFinite())
		{
			if (released.IsFinite())
			{
				body.GlobalTransform = released;
			}
			body.ResetPhysicsInterpolation();
			body.LinearVelocity = linear;
			if (angular.IsFinite())
			{
				body.AngularVelocity = angular;
			}
		}

		Settle(interactable, thrown);
	}

	private void Settle(InteractableComponent interactable, bool thrown)
	{
		if (thrown || !VrSettings.DefuseGentleDrops || !GodotObject.IsInstanceValid(interactable))
		{
			return;
		}

		_defusing = interactable;
		_defuseFrames = DefuseFrames;
	}

	private void Defuse()
	{
		if (_defuseFrames <= 0)
		{
			return;
		}

		_defuseFrames--;

		if (!GodotObject.IsInstanceValid(_defusing))
		{
			_defuseFrames = 0;
			return;
		}

		ExplosionComponent explosion = _defusing.Entity?.ExplosionComponent;
		explosion?.StopDetonation();

		if (_defuseFrames == 0)
		{
			_defusing = null;
		}
	}

	private void TakeFromAnyHolder(InteractableComponent target)
	{
		if (_grabbers[0].Held == target)
		{
			_grabbers[0].DropWithoutThrow();
		}

		InteractableHolderComponent holder = _player.InteractableHolderComponent;
		if (holder != null && holder.CurrentlyHeldInteractable == target)
		{
			holder.DropCurrentlyHeldInteractable();
		}

		InventoryComponent inventory = _player.InventoryComponent;
		inventory?.RemoveInteractableFromInventory(target);
	}

	public bool TakeFromHand(bool right, out InteractableComponent interactable)
	{
		interactable = HeldBy(right);
		if (interactable == null)
		{
			return false;
		}

		if (right)
		{
			_player.InteractableHolderComponent.DropCurrentlyHeldInteractable();
		}
		else
		{
			_grabbers[0].DropWithoutThrow();
		}

		return GodotObject.IsInstanceValid(interactable);
	}

	public bool GiveToHand(bool right, InteractableComponent interactable)
	{
		if (!GodotObject.IsInstanceValid(interactable))
		{
			return false;
		}

		if (right)
		{
			_player.InteractableHolderComponent?.PickupInteractable(interactable);
			return true;
		}

		return _grabbers[0].TryGrab(interactable);
	}

	private bool VanillaTargetIsPickable()
	{
		if (_interaction == null)
		{
			return false;
		}

		InteractableComponent target = _interaction.Get(LastInteractable).As<InteractableComponent>();
		return GodotObject.IsInstanceValid(target) && target.CanBePickedUp;
	}

	private bool InteractionInProgress()
	{
		if (_interaction == null)
		{
			return false;
		}

		return _interaction.Get(WaitForInteractionUp).AsBool()
			|| _interaction.Get(InteractionDuration).AsDouble() > 0.0;
	}

	private void LatchOnInteraction()
	{
		if (!InteractionInProgress())
		{
			return;
		}

		if (_input.GripLeft)
		{
			_latched[0] = true;
		}
		if (_input.GripRight)
		{
			_latched[1] = true;
		}
	}

	private void HandlePrimaryAction(bool right, bool grip)
	{
		int index = Index(right);
		InteractableComponent held = _grabbers[index].Held;
		bool pressed = (right ? _input.TriggerRight : _input.TriggerLeft) > VrSettings.TriggerThreshold;

		if (held == null || _interaction == null)
		{
			_primaryHeld[index] = pressed && grip;
			_primaryDuration[index] = 0f;
			return;
		}

		float hold = held.PrimaryActionHoldDuration;

		if (pressed && hold <= 0f && !_primaryHeld[index])
		{
			Fire(held);
		}
		else if (pressed && hold > 0f)
		{
			if (_primaryDuration[index] == 0f && held.PrimaryActionDurationTriggerOnStart)
			{
				Fire(held);
			}

			_primaryDuration[index] += (float)GetProcessDeltaTime();

			if (_primaryDuration[index] >= hold)
			{
				Fire(held);
				_primaryDuration[index] = held.PrimaryActionDurationLooping ? _primaryDuration[index] - hold : hold;
			}
		}
		else if (!pressed)
		{
			_primaryDuration[index] = 0f;
		}

		_primaryHeld[index] = pressed;
	}

	private void Fire(InteractableComponent interactable)
	{
		if (interactable.CanTriggerPrimaryAction == null || interactable.CanTriggerPrimaryAction(_interaction, interactable))
		{
			interactable.TriggerPrimaryAction(_interaction);
		}
	}

	private bool HoldsPickaxe(bool right)
	{
		return _input.PickaxeHeld && _input.PickaxeInLeftHand != right;
	}

	private bool InTrigger(bool right)
	{
		if (_triggers == null)
		{
			return false;
		}
		return (right ? _triggers.RightTrigger : _triggers.LeftTrigger) >= 0;
	}

	private void ReadVelocity(XRController3D controller, out Vector3 linear, out Vector3 angular)
	{
		linear = Vector3.Zero;
		angular = Vector3.Zero;

		if (!GodotObject.IsInstanceValid(controller) || !controller.GetHasTrackingData())
		{
			return;
		}

		XRPose pose = controller.GetPose();
		if (pose == null)
		{
			return;
		}

		Node3D origin = controller.GetParent() as Node3D;
		Basis basis = GodotObject.IsInstanceValid(origin) ? origin.GlobalBasis : Basis.Identity;
		float scale = (float)XRServer.WorldScale;

		linear = basis * pose.LinearVelocity * scale * VrSettings.ThrowVelocityScale;
		angular = basis * pose.AngularVelocity * VrSettings.ThrowAngularScale;

		if (_player is RigidBody3D body)
		{
			linear += body.LinearVelocity;
		}

		float speed = linear.Length();
		if (speed > VrSettings.ThrowMaxSpeed)
		{
			linear *= VrSettings.ThrowMaxSpeed / speed;
		}
	}

	private InteractableComponent FindTarget(bool right)
	{
		Area3D area = _areas[Index(right)];
		if (!GodotObject.IsInstanceValid(area))
		{
			return null;
		}

		Array<Area3D> areas = area.GetOverlappingAreas();
		Vector3 origin = area.GlobalPosition;
		InteractableComponent best = null;
		float bestDistance = float.MaxValue;

		foreach (Area3D candidate in areas)
		{
			if (!GodotObject.IsInstanceValid(candidate) || candidate.GetParentNode3D() is not InteractableComponent interactable)
			{
				continue;
			}

			if (!interactable.IsVisibleAsInteraction(_interaction) || !interactable.CanBePickedUp)
			{
				continue;
			}

			if (interactable == HeldBy(right))
			{
				continue;
			}

			float distance = candidate.GlobalPosition.DistanceSquaredTo(origin);
			if (distance < bestDistance)
			{
				bestDistance = distance;
				best = interactable;
			}
		}

		return best;
	}

	private void DrawLine(bool right)
	{
		Area3D area = _areas[Index(right)];
		if (!VrSettings.DoubleHand)
		{
			if (_pointer == null || !_pointer.IsPointing)
			{
				_hands.HideLine(right);
			}
			return;
		}

		if (!GodotObject.IsInstanceValid(area) || (_pointer != null && _pointer.IsPointing))
		{
			return;
		}

		if (HeldBy(right) != null)
		{
			_hands.HideLine(right);
			return;
		}

		InteractableComponent target = FindTarget(right);
		if (!VrSettings.ShouldShowLine(VrSettings.InteractionLine, target != null))
		{
			_hands.HideLine(right);
			return;
		}

		_hands.SetLine(right, target != null ? target.GlobalPosition : area.GlobalPosition);
	}
}
