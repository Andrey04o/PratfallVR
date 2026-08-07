using System.Collections.Generic;
using Godot;

public partial class VrInput : Node
{
	private const int Device = 0;
	private const float AxisEpsilon = 0.02f;

	private static readonly StringName Primary = "primary";
	private static readonly StringName TriggerValue = "trigger";
	private static readonly StringName GripClick = "grip_click";
	private static readonly StringName GripValue = "grip";
	private static readonly StringName PauseAction = "_toggle_pause_menu";

	private bool _pauseHeld;
	private static readonly StringName AxButton = "ax_button";
	private static readonly StringName ByButton = "by_button";
	private static readonly StringName MenuButton = "menu_button";
	private static readonly StringName PrimaryClick = "primary_click";

	private readonly Dictionary<JoyAxis, float> _axes = new Dictionary<JoyAxis, float>();
	private readonly HashSet<JoyButton> _buttons = new HashSet<JoyButton>();

	private VrHands _hands;

	public float TurnAxis { get; private set; }

	public bool SuppressLeftTrigger { get; set; }

	public bool SuppressRightTrigger { get; set; }

	public bool GripLeft { get; private set; }

	public bool GripRight { get; private set; }

	public bool InteractPressed { get; set; }

	public bool PickaxeInLeftHand { get; set; }

	public bool PickaxeHeld { get; set; }

	public float TriggerLeft { get; private set; }

	public float TriggerRight { get; private set; }

	public bool FlareButton { get; private set; }


	public void Setup(VrHands hands)
	{
		_hands = hands;
	}

	public override void _Ready()
	{
		ProcessPriority = 998;
	}

	public override void _ExitTree()
	{
		ReleaseAll();
	}

	public override void _Process(double delta)
	{
		if (!GodotObject.IsInstanceValid(_hands))
		{
			return;
		}

		XRController3D left = _hands.Left;
		XRController3D right = _hands.Right;

		Vector2 leftStick = ReadStick(left);
		Vector2 rightStick = ReadStick(right);

		TurnAxis = rightStick.X;

		SendAxis(JoyAxis.LeftX, leftStick.X);
		SendAxis(JoyAxis.LeftY, -leftStick.Y);
		SendAxis(JoyAxis.RightX, rightStick.X);
		SendAxis(JoyAxis.RightY, -rightStick.Y);
		TriggerLeft = ReadFloat(left, TriggerValue);
		TriggerRight = ReadFloat(right, TriggerValue);

		float pickaxe = PickaxeHeld
			? (PickaxeInLeftHand ? TriggerLeft : TriggerRight)
			: 0f;

		float rawLeft = SuppressLeftTrigger ? 0f : TriggerLeft;
		SendAxis(JoyAxis.TriggerLeft, VrSettings.DoubleHand ? pickaxe : Mathf.Max(rawLeft, pickaxe));
		SendAxis(JoyAxis.TriggerRight, SuppressRightTrigger ? 0f : TriggerRight);

		GripLeft = ReadGrip(left);
		GripRight = ReadGrip(right);

		bool menu = VrUi.IsMenuMode();

		SendButton(JoyButton.A, IsPressed(right, AxButton));
		SendButton(JoyButton.B, menu && IsPressed(right, ByButton));
		SendButton(JoyButton.Y, menu && IsPressed(left, ByButton));

		bool pause = IsPressed(left, ByButton) && !menu;
		if (pause != _pauseHeld)
		{
			_pauseHeld = pause;
			Input.ParseInputEvent(new InputEventAction { Action = PauseAction, Pressed = pause });
		}

		FlareButton = !menu && IsPressed(left, AxButton);
		SendButton(JoyButton.DpadDown, !menu && IsPressed(right, ByButton));
		SendButton(JoyButton.X, InteractPressed && !menu);
		SendButton(JoyButton.LeftShoulder, VrSettings.DoubleHand ? IsPressed(left, ByButton) : GripLeft);
		SendButton(JoyButton.RightShoulder, false);
		SendButton(JoyButton.LeftStick, IsPressed(left, PrimaryClick));
		SendButton(JoyButton.RightStick, IsPressed(right, PrimaryClick));
		SendButton(JoyButton.Start, IsPressed(left, MenuButton) || IsPressed(right, MenuButton));
	}

	private static Vector2 ReadStick(XRController3D controller)
	{
		if (!GodotObject.IsInstanceValid(controller) || !controller.GetHasTrackingData())
		{
			return Vector2.Zero;
		}
		return controller.GetVector2(Primary);
	}

	private static float ReadFloat(XRController3D controller, StringName action)
	{
		if (!GodotObject.IsInstanceValid(controller) || !controller.GetHasTrackingData())
		{
			return 0f;
		}
		return controller.GetFloat(action);
	}

	private static bool ReadGrip(XRController3D controller)
	{
		if (IsPressed(controller, GripClick))
		{
			return true;
		}
		return ReadFloat(controller, GripValue) > VrSettings.GripThreshold;
	}

	private static bool IsPressed(XRController3D controller, StringName button)
	{
		return GodotObject.IsInstanceValid(controller)
			&& controller.GetHasTrackingData()
			&& controller.IsButtonPressed(button);
	}

	private void SendAxis(JoyAxis axis, float value)
	{
		if (_axes.TryGetValue(axis, out float previous) && Mathf.Abs(previous - value) < AxisEpsilon)
		{
			return;
		}

		_axes[axis] = value;
		Input.ParseInputEvent(new InputEventJoypadMotion
		{
			Device = Device,
			Axis = axis,
			AxisValue = value
		});
	}

	private void SendButton(JoyButton button, bool pressed)
	{
		if (pressed == _buttons.Contains(button))
		{
			return;
		}

		if (pressed)
		{
			_buttons.Add(button);
		}
		else
		{
			_buttons.Remove(button);
		}

		Input.ParseInputEvent(new InputEventJoypadButton
		{
			Device = Device,
			ButtonIndex = button,
			Pressed = pressed
		});
	}

	private void ReleaseAll()
	{
		foreach (JoyButton button in new List<JoyButton>(_buttons))
		{
			Input.ParseInputEvent(new InputEventJoypadButton
			{
				Device = Device,
				ButtonIndex = button,
				Pressed = false
			});
		}
		_buttons.Clear();

		foreach (JoyAxis axis in new List<JoyAxis>(_axes.Keys))
		{
			Input.ParseInputEvent(new InputEventJoypadMotion
			{
				Device = Device,
				Axis = axis,
				AxisValue = 0f
			});
		}
		_axes.Clear();
	}
}
