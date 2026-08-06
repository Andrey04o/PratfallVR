using Godot;

public partial class VrFlare : Node3D
{
	private const int CatchFrames = 8;

	private VrHands _hands;
	private VrInput _input;
	private VrTriggers _triggers;
	private VrGrab _grab;

	private Player _player;
	private ThrowFlareComponent _flares;

	private readonly bool[] _held = new bool[2];
	private int _catchHand = -1;
	private int _catchFrames;
	private bool _buttonHeld;
	private Node3D _leftHold;

	public void Setup(VrHands hands, VrInput input, VrTriggers triggers, VrGrab grab)
	{
		_hands = hands;
		_input = input;
		_triggers = triggers;
		_grab = grab;
	}

	public override void _Ready()
	{
		ProcessPriority = 996;
	}

	public void Bind(Player player)
	{
		_player = player;
		_flares = player.ThrowFlareComponent;
	}

	public void Unbind()
	{
		_player = null;
		_flares = null;
		_catchHand = -1;
	}

	private void ThrowFromLeft()
	{
		InteractableHolderComponent holder = _player.InteractableHolderComponent;
		if (holder == null || _flares == null)
		{
			return;
		}

		if (!GodotObject.IsInstanceValid(_leftHold))
		{
			_leftHold = new Node3D
			{
				Name = "VrFlareHold",
				Rotation = new Vector3(0f, Mathf.Pi, 0f)
			};
			_hands.Left.AddChild(_leftHold);
		}

		Node3D previous = holder.HoldTransform;
		holder.HoldTransform = _leftHold;
		_flares.DoThrowFlare();
		holder.HoldTransform = previous;
	}

	public override void _Process(double delta)
	{
		if (!GodotObject.IsInstanceValid(_player) || _flares == null || _input == null || VrUi.IsMenuMode())
		{
			return;
		}

		if (!VrSettings.DoubleHand)
		{
			bool button = _input.FlareButton;
			if (button && !_buttonHeld)
			{
				ThrowFromLeft();
			}
			_buttonHeld = button;
			return;
		}

		for (int i = 0; i < 2; i++)
		{
			bool right = i == 1;
			bool grip = right ? _input.GripRight : _input.GripLeft;
			int trigger = right ? _triggers.RightTrigger : _triggers.LeftTrigger;

			if (grip && !_held[i] && trigger == VrTriggers.FlareIndex)
			{
				Take(right);
			}

			_held[i] = grip;
		}

		Catch();
	}

	private void Take(bool right)
	{
		if (_grab.HeldBy(right) != null)
		{
			return;
		}

		if (_flares.CurrentFlares <= 0)
		{
			_flares.DoThrowFlare();
			return;
		}

		_flares.DoThrowFlare();
		_catchHand = right ? 1 : 0;
		_catchFrames = CatchFrames;

		GD.Print($"[PratfallVR] flare taken into {(right ? "right" : "left")} hand, {_flares.CurrentFlares} left");
	}

	private void Catch()
	{
		if (_catchHand < 0)
		{
			return;
		}

		bool right = _catchHand == 1;

		if (_grab.HeldBy(right) != null || --_catchFrames <= 0)
		{
			_catchHand = -1;
			return;
		}

		_grab.TryGrabNearest(right);
	}
}
