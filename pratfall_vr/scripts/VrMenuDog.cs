using Godot;

public partial class VrMenuDog : Node3D
{
	private const int SearchInterval = 30;

	private VrHands _hands;
	private LookAtMousePositionComponent _look;
	private bool _taken;
	private int _frame;

	public void Setup(VrHands hands)
	{
		_hands = hands;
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

			_look = Find(GetTree().Root);
			if (!GodotObject.IsInstanceValid(_look))
			{
				return;
			}

			GD.Print($"[PratfallVR] menu dog found under {_look.GetParent()?.Name}");
		}

		if (!_taken)
		{
			_look.ProcessMode = ProcessModeEnum.Disabled;
			_taken = true;
		}

		Aim(delta);
	}

	private void Aim(double delta)
	{
		if (!GodotObject.IsInstanceValid(_look.EyeTarget) || !_hands.TryGetRay(out Vector3 origin, out Vector3 direction))
		{
			return;
		}

		Vector3 target = origin + direction * _look.Distance;
		_look.EyeTarget.GlobalPosition = _look.EyeTarget.GlobalPosition.Lerp(
			target,
			Mathf.Min(_look.LerpSpeed * (float)delta, 1f));
	}

	private static LookAtMousePositionComponent Find(Node node)
	{
		if (node is LookAtMousePositionComponent look)
		{
			return look;
		}

		foreach (Node child in node.GetChildren())
		{
			LookAtMousePositionComponent found = Find(child);
			if (found != null)
			{
				return found;
			}
		}

		return null;
	}
}
