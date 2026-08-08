using Godot;

public partial class VrMenuDog : Node3D
{
	private const int SearchInterval = 30;

	private VrHands _hands;
	private VrUi _ui;
	private XRCamera3D _camera;
	private LookAtMousePositionComponent _look;
	private MainMenuDogAnimationController _animations;
	private DogAnimationState _state = DogAnimationState.Idle;
	private bool _taken;
	private bool _animationsTaken;
	private int _frame;

	public void Setup(VrHands hands, VrUi ui, XRCamera3D camera)
	{
		_hands = hands;
		_ui = ui;
		_camera = camera;
	}

	public override void _Ready()
	{
		ProcessPriority = 1006;
	}

	public override void _Process(double delta)
	{
		if (!GodotObject.IsInstanceValid(_look))
		{
			_taken = false;

			if (GodotObject.IsInstanceValid(Player.LocalPlayer) || ++_frame % SearchInterval != 0)
			{
				return;
			}

			_look = Find<LookAtMousePositionComponent>(GetTree().Root);
			if (!GodotObject.IsInstanceValid(_look))
			{
				return;
			}

			_animations = Find<MainMenuDogAnimationController>(GetTree().Root);
			GD.Print($"[PratfallVR] menu dog found under {_look.GetParent()?.Name}, "
				+ $"hover controller {GodotObject.IsInstanceValid(_animations)}");
		}

		if (!_taken)
		{
			_look.ProcessMode = ProcessModeEnum.Disabled;
			_taken = true;
		}

		if (!_animationsTaken && GodotObject.IsInstanceValid(_animations))
		{
			_animations.ProcessMode = ProcessModeEnum.Disabled;
			_animationsTaken = true;
		}

		Aim(delta);
		Hover();
	}

	private void Aim(double delta)
	{
		if (!GodotObject.IsInstanceValid(_look.EyeTarget) || !GodotObject.IsInstanceValid(_camera))
		{
			return;
		}

		if (!TryGetCursor(out Vector3 cursor))
		{
			return;
		}

		Vector3 eye = _camera.GlobalPosition;
		Vector3 direction = cursor - eye;
		if (direction.LengthSquared() < 0.0001f)
		{
			return;
		}

		Vector3 target = eye + direction.Normalized() * _look.Distance;

		_look.EyeTarget.GlobalPosition = _look.EyeTarget.GlobalPosition.Lerp(
			target,
			Mathf.Min(_look.LerpSpeed * (float)delta, 1f));
	}

	private bool TryGetCursor(out Vector3 cursor)
	{
		if (GodotObject.IsInstanceValid(_ui) && _ui.PointerOnPanel)
		{
			cursor = _ui.PointerHit;
			return true;
		}

		if (_hands.TryGetRay(out Vector3 origin, out Vector3 direction))
		{
			cursor = origin + direction * _look.Distance;
			return true;
		}

		cursor = Vector3.Zero;
		return false;
	}

	private void Hover()
	{
		if (!_animationsTaken || !GodotObject.IsInstanceValid(_animations) || !MenuDogAnimationsComponent.Instance.IsValid())
		{
			return;
		}

		DogAnimationState wanted = DogAnimationState.Idle;

		if (GodotObject.IsInstanceValid(_ui) && _ui.PointerOnPanel)
		{
			Vector2 pointer = _ui.PointerPixel;

			if (Covers(_animations.HostButton, pointer)
				|| Covers(_animations.LocalButton, pointer)
				|| Covers(_animations.JoinButton, pointer))
			{
				wanted = DogAnimationState.Happy;
			}
			else if (Covers(_animations.QuitButton, pointer))
			{
				wanted = DogAnimationState.Sad;
			}
			else if (Covers(_animations.PetControl, pointer))
			{
				wanted = DogAnimationState.Pet;
			}
		}

		if (wanted == _state)
		{
			return;
		}

		_state = wanted;
		MenuDogAnimationsComponent.Instance.PlayAnimation(wanted);
	}

	private static bool Covers(Control control, Vector2 point)
	{
		return GodotObject.IsInstanceValid(control)
			&& control.IsVisibleInTree()
			&& control.GetGlobalRect().HasPoint(point);
	}

	private static T Find<T>(Node node) where T : Node
	{
		if (node is T match)
		{
			return match;
		}

		foreach (Node child in node.GetChildren())
		{
			T found = Find<T>(child);
			if (found != null)
			{
				return found;
			}
		}

		return null;
	}
}
