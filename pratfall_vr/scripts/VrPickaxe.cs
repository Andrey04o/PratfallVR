using Godot;

public partial class VrPickaxe : Node3D
{
	private const uint PickaxeMask = 8197u;

	private VrHands _hands;
	private VrInput _input;
	private VrTriggers _triggers;

	private Player _player;
	private PlayerHandSlotComponent _slots;
	private PlayerPickaxeComponent _pickaxe;

	private Node3D _mesh;
	private Node _meshParent;
	private Transform3D _meshTransform;
	private Node3D _cameraForward;
	private Node3D _aim;

	private bool _leftHeld;
	private bool _rightHeld;
	private bool _vanillaAiming;
	private VrSlotPointer _pointer;
	private bool _aiming;
	private bool _struck;
	private float _hitDistance;
	private Vector3 _hitNormal;

	public bool HeldInLeft { get; private set; }

	public bool HeldInRight { get; private set; }

	public bool IsHeld => HeldInLeft || HeldInRight;

	public void Setup(VrHands hands, VrInput input, VrTriggers triggers)
	{
		_hands = hands;
		_input = input;
		_triggers = triggers;
	}

	public override void _Ready()
	{
		ProcessPriority = 1005;
	}

	public void Bind(Player player)
	{
		_player = player;
		_slots = player.PlayerHandSlotComponent;
		_pickaxe = player.PlayerPickaxeComponent;
		_cameraForward = player.CameraForward;

		if (_slots != null && _slots.Slots != null && _slots.PickaxeSlot < _slots.Slots.Length)
		{
			_mesh = _slots.Slots[_slots.PickaxeSlot];
			if (GodotObject.IsInstanceValid(_mesh))
			{
				_meshParent = _mesh.GetParent();
				_meshTransform = _mesh.Transform;
			}
		}

		if (VrSettings.DoubleHand)
		{
			Idle();
		}

		GD.Print($"[PratfallVR] pickaxe bound, mesh {(GodotObject.IsInstanceValid(_mesh) ? _mesh.Name : "?")}");
	}

	public void Unbind()
	{
		if (IsHeld)
		{
			Release();
		}

		if (GodotObject.IsInstanceValid(_hands))
		{
			_hands.HideAimReticle();
		}


		if (GodotObject.IsInstanceValid(_pickaxe))
		{
			_pickaxe.ProcessMode = ProcessModeEnum.Inherit;
		}

		_player = null;
		_slots = null;
		_pickaxe = null;
		_mesh = null;
	}

	public override void _Process(double delta)
	{
		if (!GodotObject.IsInstanceValid(_player) || _input == null || _triggers == null || VrUi.IsMenuMode())
		{
			_aiming = false;
			_hands.HideAimReticle();
			return;
		}

		bool left = _input.GripLeft;
		bool right = _input.GripRight;

		if (VrSettings.DoubleHand)
		{
			if (!IsHeld)
			{
				if (left && !_leftHeld && _triggers.LeftTrigger == VrTriggers.PickaxeIndex)
				{
					Grab(right: false);
				}
				else if (right && !_rightHeld && _triggers.RightTrigger == VrTriggers.PickaxeIndex)
				{
					Grab(right: true);
				}
			}
			else if ((HeldInLeft && !left) || (HeldInRight && !right))
			{
				Release();
			}
		}
		else
		{
			if (IsHeld)
			{
				Release();
			}
			TrackVanilla();
		}

		_leftHeld = left;
		_rightHeld = right;

		UpdateAim();
	}

	private void TrackVanilla()
	{
		if (!GodotObject.IsInstanceValid(_aim))
		{
			Node3D mount = VrSettings.PickaxeAimOnMesh && GodotObject.IsInstanceValid(_mesh)
				? _mesh
				: _hands.Left;

			if (!GodotObject.IsInstanceValid(mount))
			{
				return;
			}

			_aim = new Node3D { Name = "PickaxeAim" };
			mount.AddChild(_aim);

			_player.CameraForward = _aim;
			if (GodotObject.IsInstanceValid(_pickaxe))
			{
				_pickaxe.Range = VrSettings.PickaxeRange;
			}
		}

		PlaceAim();

		bool stowed = _slots == null || !GodotObject.IsInstanceValid(_mesh) || !_mesh.Visible;
		if (stowed && (_pointer == null || !_pointer.IsPointing))
		{
			_hands.HideLine(right: false);
		}
	}

	public void SetSlotPointer(VrSlotPointer pointer)
	{
		_pointer = pointer;
	}

	private void PlaceAim()
	{
		if (!GodotObject.IsInstanceValid(_aim) || _aim.GetParent() is not Node3D parent)
		{
			return;
		}

		Vector3 scale = parent.GlobalBasis.Scale;
		Vector3 offset = VrSettings.PickaxeAimOffset;

		_aim.Position = new Vector3(
			Mathf.IsZeroApprox(scale.X) ? offset.X : offset.X / scale.X,
			Mathf.IsZeroApprox(scale.Y) ? offset.Y : offset.Y / scale.Y,
			Mathf.IsZeroApprox(scale.Z) ? offset.Z : offset.Z / scale.Z);

		_aim.RotationDegrees = VrSettings.PickaxeAimEuler;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!_aiming || !GodotObject.IsInstanceValid(_aim))
		{
			_struck = false;
			return;
		}

		PhysicsDirectSpaceState3D space = _aim.GetWorld3D().DirectSpaceState;
		if (space == null)
		{
			return;
		}

		Vector3 origin = _aim.GlobalPosition;
		PhysicsRayQueryParameters3D query = new PhysicsRayQueryParameters3D
		{
			From = origin,
			To = origin + _aim.GlobalBasis.Z * VrSettings.PickaxeRange,
			CollisionMask = PickaxeMask
		};

		Godot.Collections.Dictionary hit = space.IntersectRay(query);
		_struck = hit.Count > 0;
		if (_struck)
		{
			_hitDistance = origin.DistanceTo((Vector3)hit["position"]);
			_hitNormal = (Vector3)hit["normal"];
		}
	}

	private void UpdateAim()
	{
		_aiming = false;

		if (!GodotObject.IsInstanceValid(_aim)
			|| (!VrSettings.DoubleHand && (!GodotObject.IsInstanceValid(_mesh) || !_mesh.Visible)))
		{
			_hands.HideAimReticle();
			return;
		}

		bool right = HeldInRight;

		if (!right && _pointer != null && _pointer.IsPointing)
		{
			_hands.HideAimReticle();
			return;
		}

		PlaceAim();
		Vector3 origin = _aim.GlobalPosition;
		Vector3 forward = _aim.GlobalBasis.Z;
		float range = VrSettings.PickaxeRange;


		_aiming = true;
		bool struck = _struck;
		Vector3 end = origin + forward * (struck ? _hitDistance : range);

		if (VrSettings.PickaxeLine)
		{
			_hands.SetLine(right, origin, end);
		}
		else
		{
			_hands.HideLine(right);
		}

		if (struck)
		{
			_hands.ShowAimReticle(end, _hitNormal, _hitDistance);
		}
		else
		{
			_hands.HideAimReticle();
		}
	}

	private void Grab(bool right)
	{
		if (!GodotObject.IsInstanceValid(_mesh) || _slots == null)
		{
			return;
		}

		XRController3D controller = right ? _hands.Right : _hands.Left;
		if (!GodotObject.IsInstanceValid(controller))
		{
			return;
		}

		_aim = new Node3D
		{
			Name = "PickaxeAim",
			Position = new Vector3(0f, 0f, -0.05f),
			Rotation = new Vector3(0f, Mathf.Pi, 0f)
		};
		controller.AddChild(_aim);

		Node3D mount = HandSocket(right);
		if (mount != null && mount != _mesh.GetParent())
		{
			_mesh.Reparent(mount, keepGlobalTransform: false);
			_mesh.Transform = Transform3D.Identity;
		}

		_player.CameraForward = _aim;
		_slots.SetCurrentSlot(_slots.PickaxeSlot);

		if (GodotObject.IsInstanceValid(_pickaxe))
		{
			_pickaxe.ProcessMode = ProcessModeEnum.Inherit;
		}

		HeldInLeft = !right;
		HeldInRight = right;
		_input.PickaxeInLeftHand = !right;
		_input.PickaxeHeld = true;

		if (GodotObject.IsInstanceValid(_pickaxe))
		{
			_pickaxe.Range = VrSettings.PickaxeRange;
		}

		if (!right)
		{
			_player.PlayerAnimationComponent?.SetHoldingPickaxeOrHorn(true);
		}

		GD.Print($"[PratfallVR] pickaxe grabbed in {(right ? "right" : "left")} hand");
	}

	private Node3D HandSocket(bool right)
	{
		InteractableHolderComponent holder = _player?.InteractableHolderComponent;
		if (holder == null)
		{
			return null;
		}

		Node3D hand = holder.GetHoldTransformForSlotType(
			right ? InteractableSlotType.RightHand : InteractableSlotType.LeftHand);

		return GodotObject.IsInstanceValid(hand) && hand != holder.HoldTransform ? hand : null;
	}

	private void Release()
	{
		HeldInLeft = false;
		HeldInRight = false;

		if (_input != null)
		{
			_input.PickaxeInLeftHand = false;
			_input.PickaxeHeld = false;
		}

		if (GodotObject.IsInstanceValid(_player))
		{
			_player.PlayerAnimationComponent?.SetHoldingPickaxeOrHorn(false);
		}

		if (GodotObject.IsInstanceValid(_mesh) && GodotObject.IsInstanceValid(_meshParent))
		{
			_mesh.Reparent(_meshParent, keepGlobalTransform: false);
			_mesh.Transform = _meshTransform;
		}

		if (GodotObject.IsInstanceValid(_aim))
		{
			_aim.QueueFree();
		}
		_aim = null;

		if (GodotObject.IsInstanceValid(_player) && GodotObject.IsInstanceValid(_cameraForward))
		{
			_player.CameraForward = _cameraForward;
		}

		Idle();
	}

	private void Idle()
	{
		if (_slots != null)
		{
			_slots.SetCurrentSlot(_slots.EmptySlot);
		}

		if (GodotObject.IsInstanceValid(_pickaxe))
		{
			_pickaxe.ProcessMode = ProcessModeEnum.Disabled;
		}
	}
}
