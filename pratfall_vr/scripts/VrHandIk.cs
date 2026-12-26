using System.Text;
using Godot;

public partial class VrHandIk : SkeletonModifier3D
{
	private class Arm
	{
		public int Shoulder = -1;
		public int Upper = -1;
		public int Fore = -1;
		public int Hand = -1;
		public float UpperLength;
		public float ForeLength;
		public Vector3 ShoulderRest;
		public Vector3 UpperRest;
		public Vector3 ForeRest;
		public Vector3 HandRest;
		public Node3D Target;
		public Transform3D Animated;
		public bool Right;

		public Quaternion Rotation => Right ? VrSettings.HandRotationRight : VrSettings.HandRotationLeft;

		public Vector3 Offset => Right ? VrSettings.HandOffsetRight : VrSettings.HandOffsetLeft;

		public bool Valid => Upper >= 0 && Fore >= 0 && Hand >= 0 && GodotObject.IsInstanceValid(Target);
	}

	private VrHands _hands;
	private Node3D _leftTarget;
	private Node3D _rightTarget;
	private Skeleton3D _skeleton;
	private readonly Arm _left = new Arm();
	private readonly Arm _right = new Arm();
	private bool _resolved;
	private int _head = -1;
	private Vector3 _rollAxis = Vector3.Forward;
	private float _roll;

	public bool Suspended { get; set; }

	public void AttachTo(Skeleton3D skeleton)
	{
		skeleton.AddChild(this);

		foreach (Node child in skeleton.GetChildren())
		{
			if (child is PhysicsBoneAnchor)
			{
				skeleton.MoveChild(this, child.GetIndex());
				return;
			}
		}
	}

	public void Setup(VrHands hands)
	{
		_hands = hands;
	}

	public void SetTargets(Node3D left, Node3D right)
	{
		_leftTarget = left;
		_rightTarget = right;
	}

	public void SetHeadRoll(Vector3 worldAxis, float angle)
	{
		_rollAxis = worldAxis;
		_roll = angle;
	}

	private static bool Tracked(Arm arm)
	{
		return GodotObject.IsInstanceValid(arm.Target)
			&& (arm.Target is not XRController3D controller || controller.GetHasTrackingData());
	}

	public static Skeleton3D FindSkeleton(Node node)
	{
		if (node is Skeleton3D skeleton)
		{
			return skeleton;
		}

		foreach (Node child in node.GetChildren())
		{
			Skeleton3D found = FindSkeleton(child);
			if (found != null)
			{
				return found;
			}
		}

		return null;
	}

	public void Resolve(Player player, Skeleton3D skeleton)
	{
		_skeleton = skeleton;
		InteractableHolderComponent holder = player.InteractableHolderComponent;

		_left.Target = GodotObject.IsInstanceValid(_hands) ? _hands.Left : _leftTarget;
		_right.Target = GodotObject.IsInstanceValid(_hands) ? _hands.Right : _rightTarget;
		_right.Right = true;

		_left.Hand = ResolveHand(holder, holder != null ? holder.InteractableSlot_LeftHand : null, "left");
		_right.Hand = ResolveHand(holder, holder != null ? holder.InteractableSlot_RightHand : null, "right");

		Fill(_left, "left");
		Fill(_right, "right");
		_head = FindHead();

		_resolved = _left.Valid && _right.Valid;

		GD.Print($"[PratfallVR] hand ik left {Describe(_left)} right {Describe(_right)} head {Name(_head)}");
		if (!_resolved)
		{
			DumpBones();
		}
	}

	private void Fill(Arm arm, string side)
	{
		arm.Fore = FindBone("forearm", side, null);
		arm.Upper = FindBone("arm", side, "forearm");
		arm.Shoulder = FindBone("shoulder", side, "blade");

		if (!arm.Valid)
		{
			return;
		}

		arm.UpperRest = _skeleton.GetBoneGlobalRest(arm.Upper).Origin;
		arm.ForeRest = _skeleton.GetBoneGlobalRest(arm.Fore).Origin;
		arm.HandRest = _skeleton.GetBoneGlobalRest(arm.Hand).Origin;
		arm.ShoulderRest = arm.Shoulder >= 0
			? _skeleton.GetBoneGlobalRest(arm.Shoulder).Origin
			: arm.UpperRest;

		arm.UpperLength = arm.UpperRest.DistanceTo(arm.ForeRest);
		arm.ForeLength = arm.ForeRest.DistanceTo(arm.HandRest);
	}

	private int FindBone(string keyword, string side, string exclude)
	{
		for (int i = 0; i < _skeleton.GetBoneCount(); i++)
		{
			string name = _skeleton.GetBoneName(i).ToLower();
			if (!name.Contains(keyword) || (exclude != null && name.Contains(exclude)) || !MatchesSide(name, side))
			{
				continue;
			}
			return i;
		}
		return -1;
	}

	private int FindHead()
	{
		for (int i = 0; i < _skeleton.GetBoneCount(); i++)
		{
			string name = _skeleton.GetBoneName(i).ToLower();
			if (name.Contains("head") && !name.Contains("wear") && !name.Contains("attach"))
			{
				return i;
			}
		}
		return -1;
	}

	private static bool MatchesSide(string name, string side)
	{
		if (name.Contains(side))
		{
			return true;
		}
		string suffix = side == "left" ? "l" : "r";
		return name.EndsWith("." + suffix) || name.EndsWith("_" + suffix);
	}

	private int ResolveHand(InteractableHolderComponent holder, NodePath path, string side)
	{
		if (holder != null && path != null && !path.IsEmpty)
		{
			Node slot = holder.GetNodeOrNull(path);
			for (Node current = slot; current != null; current = current.GetParent())
			{
				if (current is BoneAttachment3D attachment && attachment.BoneIdx >= 0)
				{
					return attachment.BoneIdx;
				}
			}
		}

		return FindBone("hand", side, "finger");
	}

	private string Describe(Arm arm)
	{
		return $"[{Name(arm.Upper)} > {Name(arm.Fore)} > {Name(arm.Hand)}] "
			+ $"lengths {arm.UpperLength:F3}/{arm.ForeLength:F3}";
	}

	private string Name(int bone)
	{
		return bone >= 0 ? _skeleton.GetBoneName(bone) : "?";
	}

	private void DumpBones()
	{
		StringBuilder text = new StringBuilder();
		for (int i = 0; i < _skeleton.GetBoneCount(); i++)
		{
			text.Append($"{i}:{_skeleton.GetBoneName(i)}(parent {_skeleton.GetBoneParent(i)}) ");
		}
		GD.Print($"[PratfallVR] skeleton bones: {text}");
	}

	public override void _ProcessModification()
	{
		if (!_resolved || !GodotObject.IsInstanceValid(_skeleton))
		{
			return;
		}

		_left.Animated = _skeleton.GetBoneGlobalPose(_left.Hand);
		_right.Animated = _skeleton.GetBoneGlobalPose(_right.Hand);

		ApplyHeadRoll();

		if (!VrSettings.HandIk || Suspended)
		{
			return;
		}

		Solve(_left);
		Solve(_right);
	}

	private void ApplyHeadRoll()
	{
		if (_head < 0 || Mathf.Abs(_roll) < 0.0001f)
		{
			return;
		}

		Vector3 axis = _skeleton.GlobalTransform.AffineInverse().Basis * _rollAxis;
		if (axis.LengthSquared() < 0.000001f)
		{
			return;
		}

		Transform3D pose = _skeleton.GetBoneGlobalPose(_head);
		Basis rotation = new Basis(axis.Normalized(), _roll);
		_skeleton.SetBoneGlobalPose(_head, new Transform3D(rotation * pose.Basis, pose.Origin));
	}

	public void Calibrate(bool right)
	{
		Arm arm = right ? _right : _left;
		if (!_resolved || !arm.Valid || !Tracked(arm))
		{
			GD.PrintErr("[PratfallVR] cannot calibrate, no tracking data");
			return;
		}

		Transform3D target = _skeleton.GlobalTransform.AffineInverse() * arm.Target.GlobalTransform;
		Basis controller = target.Basis.Orthonormalized();
		Basis hand = arm.Animated.Basis.Orthonormalized();

		Quaternion rotation = (controller.Inverse() * hand).GetRotationQuaternion().Normalized();
		Vector3 offset = hand.Inverse() * (target.Origin - arm.Animated.Origin);

		if (right)
		{
			VrSettings.HandRotationRight = rotation;
			VrSettings.HandOffsetRight = offset;
		}
		else
		{
			VrSettings.HandRotationLeft = rotation;
			VrSettings.HandOffsetLeft = offset;
		}

		GD.Print($"[PratfallVR] calibrated {(right ? "right" : "left")} hand, rotation {rotation} offset {offset}");
	}

	public static void MirrorToRight()
	{
		Quaternion left = VrSettings.HandRotationLeft;
		VrSettings.HandRotationRight = new Quaternion(left.X, -left.Y, -left.Z, left.W).Normalized();
		VrSettings.HandOffsetRight = new Vector3(
			-VrSettings.HandOffsetLeft.X,
			VrSettings.HandOffsetLeft.Y,
			VrSettings.HandOffsetLeft.Z);

		GD.Print($"[PratfallVR] mirrored left calibration onto right, rotation {VrSettings.HandRotationRight}");
	}

	private void Solve(Arm arm)
	{
		if (!arm.Valid || !Tracked(arm))
		{
			return;
		}

		Transform3D toSkeleton = _skeleton.GlobalTransform.AffineInverse();
		Transform3D target = toSkeleton * arm.Target.GlobalTransform;

		Transform3D upper = _skeleton.GetBoneGlobalPose(arm.Upper);
		Transform3D fore = _skeleton.GetBoneGlobalPose(arm.Fore);

		Basis handBasis = target.Basis.Orthonormalized() * new Basis(arm.Rotation);
		Vector3 wrist = target.Origin - handBasis * arm.Offset;

		Vector3 anchor = upper.Origin;
		Vector3 lean = wrist - anchor;
		float overreach = lean.Length() - (arm.UpperLength + arm.ForeLength);
		if (overreach > 0f && lean.LengthSquared() > 0.000001f)
		{
			anchor += lean.Normalized() * Mathf.Min(overreach, VrSettings.ShoulderReach);
		}

		Vector3 shoulder = anchor;
		Vector3 toWrist = wrist - shoulder;

		float span = Mathf.Clamp(
			toWrist.Length(),
			Mathf.Abs(arm.UpperLength - arm.ForeLength) + VrSettings.HandReachSlack,
			arm.UpperLength + arm.ForeLength - VrSettings.HandReachSlack);

		if (span < 0.0001f)
		{
			return;
		}

		Vector3 direction = toWrist.Normalized();
		float along = (arm.UpperLength * arm.UpperLength - arm.ForeLength * arm.ForeLength + span * span) / (2f * span);
		float outward = Mathf.Sqrt(Mathf.Max(arm.UpperLength * arm.UpperLength - along * along, 0f));

		Vector3 hint = fore.Origin - (shoulder + wrist) * 0.5f;
		hint -= direction * hint.Dot(direction);
		if (hint.LengthSquared() < 0.000001f)
		{
			hint = (arm.ForeRest - arm.UpperRest).Cross(direction);
		}
		if (hint.LengthSquared() < 0.000001f)
		{
			return;
		}

		Vector3 elbow = shoulder + direction * along + hint.Normalized() * outward;

		if (arm.Shoulder >= 0)
		{
			Transform3D current = _skeleton.GetBoneGlobalPose(arm.Shoulder);
			_skeleton.SetBoneGlobalPose(arm.Shoulder,
				Aim(arm.Shoulder, arm.UpperRest - arm.ShoulderRest, shoulder - current.Origin, current.Origin));
		}

		_skeleton.SetBoneGlobalPose(arm.Upper, Aim(arm.Upper, arm.ForeRest - arm.UpperRest, elbow - shoulder, shoulder));
		_skeleton.SetBoneGlobalPose(arm.Fore, Aim(arm.Fore, arm.HandRest - arm.ForeRest, wrist - elbow, elbow));
		_skeleton.SetBoneGlobalPose(arm.Hand, new Transform3D(handBasis, wrist));
	}

	private Transform3D Aim(int bone, Vector3 restDirection, Vector3 direction, Vector3 origin)
	{
		Basis rest = _skeleton.GetBoneGlobalRest(bone).Basis;

		if (restDirection.LengthSquared() < 0.000001f || direction.LengthSquared() < 0.000001f)
		{
			return new Transform3D(rest, origin);
		}

		Quaternion swing = new Quaternion(restDirection.Normalized(), direction.Normalized());
		return new Transform3D(new Basis(swing) * rest, origin);
	}
}
