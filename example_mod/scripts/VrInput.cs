using System.Collections.Generic;
using Godot;

public partial class VrInput : Node
{
	private const int Device = 0;
	private const float AxisEpsilon = 0.02f;

	private static readonly StringName Primary = "primary";
	private static readonly StringName TriggerValue = "trigger";
	private static readonly StringName GripClick = "grip_click";
	private static readonly StringName AxButton = "ax_button";
	private static readonly StringName ByButton = "by_button";
	private static readonly StringName MenuButton = "menu_button";
	private static readonly StringName PrimaryClick = "primary_click";

	private readonly Dictionary<JoyAxis, float> _axes = new Dictionary<JoyAxis, float>();
	private readonly HashSet<JoyButton> _buttons = new HashSet<JoyButton>();

	private VrHands _hands;

	public float TurnAxis { get; private set; }

	public Vector2 MoveAxis { get; private set; }

	public Vector2 RoomAxis { get; set; }

	public bool SuppressLeftTrigger { get; set; }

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
		MoveAxis = leftStick;

		Vector2 move = RoomAxis.LengthSquared() > leftStick.LengthSquared() ? RoomAxis : leftStick;

		SendAxis(JoyAxis.LeftX, move.X);
		SendAxis(JoyAxis.LeftY, -move.Y);
		SendAxis(JoyAxis.RightX, rightStick.X);
		SendAxis(JoyAxis.RightY, -rightStick.Y);
		SendAxis(JoyAxis.TriggerLeft, SuppressLeftTrigger ? 0f : ReadFloat(left, TriggerValue));
		SendAxis(JoyAxis.TriggerRight, ReadFloat(right, TriggerValue));

		SendButton(JoyButton.A, IsPressed(right, AxButton));
		SendButton(JoyButton.B, IsPressed(right, ByButton));
		SendButton(JoyButton.X, IsPressed(left, AxButton));
		SendButton(JoyButton.Y, IsPressed(left, ByButton));
		SendButton(JoyButton.LeftShoulder, IsPressed(left, GripClick));
		SendButton(JoyButton.RightShoulder, IsPressed(right, GripClick));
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
