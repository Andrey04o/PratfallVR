using Godot;

public partial class VrInteraction : Node3D
{
	private static readonly StringName LastInteractable = "_lastInteractable";

	private const float DefaultReach = 1.2f;
	private const float ReticleClearance = 0.05f;

	private VrHands _hands;
	private Node3D _anchor;
	private Node3D _leftAnchor;
	private bool _right = true;
	private InteractionComponent _interaction;
	private Area3D _area;
	private Node _areaParent;
	private Transform3D _areaTransform;
	private float _reach = DefaultReach;
	private bool _moved;

	public void Setup(VrHands hands)
	{
		_hands = hands;
	}

	public override void _Ready()
	{
		ProcessPriority = 1002;

		_anchor = new Node3D { Name = "InteractAnchor" };
		_hands.RightAim.AddChild(_anchor);

		_leftAnchor = new Node3D { Name = "InteractAnchorLeft" };
		_hands.LeftAim.AddChild(_leftAnchor);
	}

	public bool IsRightHand => _right;

	public void SetHand(bool right)
	{
		if (_right == right || !_moved || !GodotObject.IsInstanceValid(_area))
		{
			return;
		}

		_right = right;
		Transform3D local = _area.Transform;
		_area.Reparent(right ? _anchor : _leftAnchor, keepGlobalTransform: false);
		_area.Transform = local;
	}

	public override void _ExitTree()
	{
		Restore();
	}

	public void Bind(Player player, Camera3D gameCamera)
	{
		if (_moved || !GodotObject.IsInstanceValid(player) || !GodotObject.IsInstanceValid(gameCamera))
		{
			return;
		}

		InteractionComponent interaction = player.InteractionComponent;
		if (interaction == null || !GodotObject.IsInstanceValid(interaction.InteractionArea))
		{
			return;
		}

		_interaction = interaction;
		_area = interaction.InteractionArea;
		_areaParent = _area.GetParent();
		_areaTransform = _area.Transform;

		Transform3D local = gameCamera.GlobalTransform.AffineInverse() * _area.GlobalTransform;
		_area.Reparent(_anchor, keepGlobalTransform: false);
		_area.Transform = local;

		_reach = local.Origin.Length() + HalfHeight(interaction) + ReticleClearance;
		_moved = true;

		GD.Print($"[PratfallVR] interaction area was {_areaParent.GetPath()}, local {local.Origin}, reach {_reach:F2}");
	}

	public void Unbind()
	{
		Restore();
	}

	private static float HalfHeight(InteractionComponent interaction)
	{
		if (GodotObject.IsInstanceValid(interaction.InteractionAreaCollider)
			&& interaction.InteractionAreaCollider.Shape is CylinderShape3D cylinder)
		{
			return cylinder.Height * 0.5f;
		}
		return DefaultReach * 0.5f;
	}

	private void Restore()
	{
		if (!_moved)
		{
			return;
		}

		_moved = false;

		if (GodotObject.IsInstanceValid(_area) && GodotObject.IsInstanceValid(_areaParent))
		{
			_area.Reparent(_areaParent, keepGlobalTransform: false);
			_area.Transform = _areaTransform;
		}

		_area = null;
		_areaParent = null;
		_interaction = null;
	}

	public override void _Process(double delta)
	{
		if (!GodotObject.IsInstanceValid(_hands) || VrUi.IsMenuMode())
		{
			return;
		}

		bool hasRay = _right
			? _hands.TryGetRay(out Vector3 origin, out Vector3 direction)
			: _hands.TryGetLeftRay(out origin, out direction);

		if (!_moved || !hasRay)
		{
			_hands.HidePointer();
			return;
		}

		Node3D target = GetTarget();
		bool onTarget = target != null;

		if (!VrSettings.ShouldShowLine(VrSettings.InteractionLine, onTarget))
		{
			_hands.HideLine(_right);
		}
		else
		{
			_hands.SetLine(_right, onTarget ? target.GlobalPosition : origin + direction * _reach);
		}

		if (!onTarget || !VrSettings.InteractionReticle)
		{
			_hands.HideReticle();
			return;
		}

		Vector3 normal = origin - target.GlobalPosition;
		float distance = normal.Length();
		if (distance < 0.01f)
		{
			_hands.HideReticle();
			return;
		}

		normal /= distance;
		Vector3 up = Mathf.Abs(normal.Dot(Vector3.Up)) > 0.99f ? direction : Vector3.Up;
		_hands.ShowReticle(target.GlobalPosition, Basis.LookingAt(-normal, up), distance);
	}

	private Node3D GetTarget()
	{
		if (!GodotObject.IsInstanceValid(_interaction))
		{
			return null;
		}

		InteractableComponent interactable = _interaction.Get(LastInteractable).As<InteractableComponent>();
		return GodotObject.IsInstanceValid(interactable) ? interactable : null;
	}
}
