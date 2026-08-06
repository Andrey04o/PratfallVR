using Godot;

public partial class VrTriggers : Node3D
{
	public const int PickaxeIndex = 0;
	public const int BeltStart = 1;
	public const int BeltCount = 3;
	public const int FlareIndex = BeltStart + BeltCount;
	public const int Count = FlareIndex + 1;

	private static readonly StringName Haptic = "haptic";
	private static readonly Color IdleColor = new Color(0.35f, 0.7f, 1f, 0.22f);
	private static readonly Color HoverColor = new Color(1f, 0.85f, 0.35f, 0.5f);

	private VrHands _hands;
	private VrInput _input;
	private XROrigin3D _origin;
	private Player _player;
	private XRCamera3D _camera;

	private readonly Node3D[] _nodes = new Node3D[Count];
	private readonly MeshInstance3D[] _visuals = new MeshInstance3D[Count];
	private readonly StandardMaterial3D[] _materials = new StandardMaterial3D[Count];
	private readonly Node3D[] _anchors = new Node3D[Count];
	private readonly bool[] _leftInside = new bool[Count];
	private readonly bool[] _rightInside = new bool[Count];

	private readonly bool[] _keyHeld = new bool[Count + 1];

	public Node3D Anchor(int index) => index >= 0 && index < Count ? _anchors[index] : null;

	public int LeftTrigger { get; private set; } = -1;

	public int RightTrigger { get; private set; } = -1;

	public void Setup(VrHands hands, VrInput input, XROrigin3D origin)
	{
		_hands = hands;
		_input = input;
		_origin = origin;
	}

	public override void _Ready()
	{
		ProcessPriority = 994;
		VrSettings.LoadTriggers();

		for (int i = 0; i < Count; i++)
		{
			Build(i);
		}
	}

	private void Build(int index)
	{
		Node3D node = new Node3D
		{
			Name = index switch
			{
				PickaxeIndex => "PickaxeTrigger",
				FlareIndex => "FlareTrigger",
				_ => $"BeltTrigger{index - BeltStart}"
			},
			PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off
		};
		_origin.AddChild(node);

		StandardMaterial3D material = new StandardMaterial3D
		{
			AlbedoColor = IdleColor,
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			CullMode = BaseMaterial3D.CullModeEnum.Disabled
		};

		MeshInstance3D visual = new MeshInstance3D
		{
			Name = "Visual",
			Mesh = new SphereMesh
			{
				Radius = VrSettings.TriggerRadius,
				Height = VrSettings.TriggerRadius * 2f,
				RadialSegments = 12,
				Rings = 6
			},
			MaterialOverride = material,
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
		};
		node.AddChild(visual);

		Node3D anchor = new Node3D { Name = "ItemAnchor" };
		node.AddChild(anchor);

		_nodes[index] = node;
		_visuals[index] = visual;
		_materials[index] = material;
		_anchors[index] = anchor;
	}

	public void Bind(Player player, XRCamera3D camera)
	{
		_player = player;
		_camera = camera;
	}

	public void Unbind()
	{
		_player = null;
	}

	public override void _Process(double delta)
	{
		bool active = VrSettings.Triggers
			&& VrSettings.DoubleHand
			&& GodotObject.IsInstanceValid(_player)
			&& GodotObject.IsInstanceValid(_camera)
			&& !VrUi.IsMenuMode();

		for (int i = 0; i < Count; i++)
		{
			_visuals[i].Visible = active;
		}

		if (!active)
		{
			LeftTrigger = -1;
			RightTrigger = -1;
			return;
		}

		Place();
		Detect();
		HandleCaptureKeys();
	}

	private void Place()
	{
		Basis yaw = YawBasis();
		Vector3 head = _camera.Position;

		for (int i = 0; i < Count; i++)
		{
			_nodes[i].Transform = new Transform3D(yaw, head + yaw * Offset(i));
		}
	}

	private Basis YawBasis()
	{
		Vector3 forward = -_camera.Basis.Z;
		float yaw = Mathf.Atan2(-forward.X, -forward.Z);
		return Basis.FromEuler(new Vector3(0f, yaw, 0f), EulerOrder.Yxz);
	}

	private static Vector3 Offset(int index)
	{
		return index switch
		{
			PickaxeIndex => VrSettings.PickaxeTrigger,
			FlareIndex => VrSettings.FlareTrigger,
			_ => VrSettings.BeltTriggers[index - BeltStart]
		};
	}

	private static void SetOffset(int index, Vector3 value)
	{
		switch (index)
		{
			case PickaxeIndex:
				VrSettings.PickaxeTrigger = value;
				break;
			case FlareIndex:
				VrSettings.FlareTrigger = value;
				break;
			default:
				VrSettings.BeltTriggers[index - BeltStart] = value;
				break;
		}
	}

	private void Detect()
	{
		LeftTrigger = Nearest(_hands.Left, _leftInside, right: false);
		RightTrigger = Nearest(_hands.Right, _rightInside, right: true);

		for (int i = 0; i < Count; i++)
		{
			bool hovered = _leftInside[i] || _rightInside[i];
			_materials[i].AlbedoColor = hovered ? HoverColor : IdleColor;
		}
	}

	private int Nearest(XRController3D controller, bool[] inside, bool right)
	{
		int found = -1;
		float best = float.MaxValue;
		bool tracking = GodotObject.IsInstanceValid(controller) && controller.GetHasTrackingData();
		float radius = VrSettings.TriggerRadius;

		for (int i = 0; i < Count; i++)
		{
			bool within = false;
			if (tracking)
			{
				float distance = controller.GlobalPosition.DistanceTo(_nodes[i].GlobalPosition);
				within = distance <= radius;
				if (within && distance < best)
				{
					best = distance;
					found = i;
				}
			}

			if (within && !inside[i])
			{
				Pulse(controller);
			}
			inside[i] = within;
		}

		return found;
	}

	private static void Pulse(XRController3D controller)
	{
		if (GodotObject.IsInstanceValid(controller))
		{
			controller.TriggerHapticPulse(Haptic, 0f, VrSettings.HapticAmplitude, VrSettings.HapticDuration, 0f);
		}
	}

	private void HandleCaptureKeys()
	{
		Capture(0, Key.KpDivide, PickaxeIndex);
		Capture(1, Key.Kp7, BeltStart);
		Capture(2, Key.Kp8, BeltStart + 1);
		Capture(3, Key.Kp9, BeltStart + 2);
		Capture(4, Key.KpAdd, FlareIndex);

		bool save = Input.IsPhysicalKeyPressed(Key.KpMultiply);
		if (save && !_keyHeld[Count])
		{
			VrSettings.SaveTriggers();
		}
		_keyHeld[Count] = save;
	}

	private void Capture(int slot, Key key, int index)
	{
		bool pressed = Input.IsPhysicalKeyPressed(key);
		if (pressed && !_keyHeld[slot])
		{
			XRController3D controller = _input != null && _input.GripLeft ? _hands.Left : _hands.Right;
			if (GodotObject.IsInstanceValid(controller) && controller.GetHasTrackingData())
			{
				Vector3 hand = _origin.ToLocal(controller.GlobalPosition);
				Vector3 local = YawBasis().Inverse() * (hand - _camera.Position);
				SetOffset(index, local);
				GD.Print($"[PratfallVR] trigger {index} placed at {local} (numpad * to save)");
			}
		}
		_keyHeld[slot] = pressed;
	}
}
