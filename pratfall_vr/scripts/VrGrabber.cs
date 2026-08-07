using Godot;

public partial class VrGrabber : Node3D
{
	private Player _player;
	private InteractableComponent _held;
	private Node _worldRoot;
	private Node3D _socket;
	private bool _right;

	public InteractableComponent Held => GodotObject.IsInstanceValid(_held) ? _held : null;

	public bool IsHolding => Held != null;

	public void Setup(Player player, bool right)
	{
		_player = player;
		_right = right;
		_socket = null;
	}

	private Node3D Mount()
	{
		if (GodotObject.IsInstanceValid(_socket))
		{
			return _socket;
		}

		InteractableHolderComponent holder = _player?.InteractableHolderComponent;
		if (holder != null)
		{
			Node3D hand = holder.GetHoldTransformForSlotType(
				_right ? InteractableSlotType.RightHand : InteractableSlotType.LeftHand);

			if (GodotObject.IsInstanceValid(hand) && hand != holder.HoldTransform)
			{
				_socket = hand;
				return _socket;
			}
		}

		return this;
	}

	public bool TryGrab(InteractableComponent interactable)
	{
		if (IsHolding || !GodotObject.IsInstanceValid(interactable) || !GodotObject.IsInstanceValid(_player))
		{
			return false;
		}

		NetworkComponent network = interactable.Entity.NetworkComponent;
		if (network == null)
		{
			return false;
		}

		if (!network.HasAuthority())
		{
			network.RequestAuthority(_ =>
			{
				if (network.HasAuthority() && !IsHolding)
				{
					Attach(interactable);
				}
			});
			return true;
		}

		Attach(interactable);
		return true;
	}

	private void Attach(InteractableComponent interactable)
	{
		Node3D entity = interactable.GetEntity<Node3D>();
		if (!GodotObject.IsInstanceValid(entity))
		{
			return;
		}

		Node3D mount = Mount();

		_worldRoot = entity.GetParent();
		interactable.SetCollisionEnabled(enabled: false);
		entity.Reparent(mount, keepGlobalTransform: false);

		if (GodotObject.IsInstanceValid(interactable.SocketTransform))
		{
			Transform3D socket = entity.GlobalTransform.AffineInverse() * interactable.SocketTransform.GlobalTransform;
			Transform3D placed = mount.GlobalTransform * socket.AffineInverse();
			if (placed.IsFinite())
			{
				entity.GlobalTransform = placed;
			}
		}
		else
		{
			entity.Position = Vector3.Zero;
			entity.Rotation = Vector3.Zero;
		}

		_held = interactable;
		interactable.TriggerOnPickedUp(_player.InteractableHolderComponent);
		SetAnimation(true, interactable);
	}

	public void Release(Vector3 linearVelocity, Vector3 angularVelocity)
	{
		InteractableComponent interactable = Held;
		_held = null;

		if (interactable == null)
		{
			return;
		}

		SetAnimation(false, interactable);

		Node3D entity = interactable.GetEntity<Node3D>();
		if (!GodotObject.IsInstanceValid(entity))
		{
			return;
		}

		Transform3D released = entity.GlobalTransform;

		Node target = GodotObject.IsInstanceValid(_worldRoot) ? _worldRoot : null;
		if (target == null && LevelManager.GetActiveWorldRoot(out Node3D worldRoot))
		{
			target = interactable.IsPersistentObject ? LevelManager.Instance.PersistentWorldRoot : worldRoot;
		}
		if (target == null)
		{
			target = Game.RootNode;
		}

		entity.Reparent(target, keepGlobalTransform: false);
		if (released.IsFinite())
		{
			entity.GlobalTransform = released;
		}

		interactable.SetCollisionEnabled(enabled: true);

		bool thrown = linearVelocity.LengthSquared() > 0.01f;
		if (entity is RigidBody3D body && linearVelocity.IsFinite())
		{
			body.ResetPhysicsInterpolation();
			body.LinearVelocity = linearVelocity;
			if (angularVelocity.IsFinite())
			{
				body.AngularVelocity = angularVelocity;
			}
		}

		interactable.TriggerOnDropped(_player.InteractableHolderComponent, thrown);
		_worldRoot = null;

		if (!thrown && VrSettings.DefuseGentleDrops)
		{
			interactable.Entity?.ExplosionComponent?.StopDetonation();
		}
	}

	public void DropWithoutThrow()
	{
		Release(Vector3.Zero, Vector3.Zero);
	}

	private void SetAnimation(bool holding, InteractableComponent interactable)
	{
		PlayerAnimationComponent animation = _player?.PlayerAnimationComponent;
		if (animation == null)
		{
			return;
		}

		if (_right)
		{
			animation.SetHoldingItem(holding, holding && interactable.IsGun);
		}
	}
}
