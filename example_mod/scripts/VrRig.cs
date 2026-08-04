using Godot;

public partial class VrRig : Node3D
{
	private const float PitchLimit = 1.5607964f;
	private const float TurnSpeed = 2f;
	private const float DefaultStandingHeight = 1.6f;

	private XROrigin3D _origin;
	private XRCamera3D _camera;
	private VrUi _ui;
	private VrHands _hands;
	private VrInput _input;
	private VrInteraction _interaction;
	private VrHandUi _leftUi;
	private VrHandUi _rightUi;
	private VrSlotPointer _slots;
	private VrHandIk _handIk;
	private Camera3D _gameCamera;
	private Player _player;
	private FirstPersonMovementComponent _movement;
	private float _standingHeight = DefaultStandingHeight;
	private float _headHeight = 1.18f;
	private float _headReference;
	private float _turnYaw;
	private Vector2 _originOffset;
	private Vector2 _prevAnchor;
	private bool _attached;
	private bool _calibrated;
	private bool _dumped;
	private bool _scaleUpHeld;
	private bool _scaleDownHeld;
	private bool _scaleResetHeld;
	private bool _handToggleHeld;
	private bool _handPrintHeld;
	private bool _calibrateLeftHeld;
	private bool _calibrateRightHeld;
	private bool _mirrorHeld;

	public override void _Ready()
	{
		ProcessPriority = 1000;
		ProcessPhysicsPriority = 1000;
		TopLevel = true;

		VrSettings.LoadHands();
		SetWorldScale(VrSettings.WorldScale);

		_origin = new XROrigin3D { Name = "VrOrigin" };
		_camera = new XRCamera3D { Name = "VrCamera" };
		AddChild(_origin);
		_origin.AddChild(_camera);
		_camera.MakeCurrent();
		_camera.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;

		_hands = new VrHands { Name = "VrHands" };
		_origin.AddChild(_hands);
		_hands.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;

		_input = new VrInput { Name = "VrInput" };
		_input.Setup(_hands);
		AddChild(_input);

		_ui = new VrUi { Name = "VrUi" };
		_ui.Setup(_camera, _hands, _origin);
		AddChild(_ui);

		_interaction = new VrInteraction { Name = "VrInteraction" };
		_interaction.Setup(_hands);
		AddChild(_interaction);

		CreateHandUi();

		PlayerManager.OnPlayerJoined += OnPlayerJoined;
		PlayerManager.OnPlayerLeft += OnPlayerLeft;

		RenderingServer.FramePreDraw += OnFramePreDraw;

		GD.Print($"[PratfallVR] physics interpolation: {ProjectSettings.GetSetting("physics/common/physics_interpolation", false)}");
		LogTrackers();
		GD.Print("[PratfallVR] rig ready");
	}

	private void CreateHandUi()
	{
		_leftUi = new VrHandUi { Name = "VrLeftUi" };
		_leftUi.Setup(_camera, new Vector2I(640, 1010), new Vector3(0f, 0.03f, 0.02f), new Vector3(-55f, 0f, 0f));
		_leftUi.Add("HitPointsBarBox", new Vector2(0f, 0f));
		_leftUi.Add("ToolsContainer", new Vector2(130f, 355f));
		_hands.Left.AddChild(_leftUi);

		_rightUi = new VrHandUi { Name = "VrRightUi" };
		_rightUi.Setup(_camera, new Vector2I(790, 470), new Vector3(0f, 0.03f, -0.01f), new Vector3(-55f, 0f, 0f));
		_rightUi.Add("GoldCoinsBox", new Vector2(195f, 0f));
		_rightUi.Add("InventorySlots", new Vector2(13f, 140f));
		_hands.Right.AddChild(_rightUi);

		_slots = new VrSlotPointer { Name = "VrSlotPointer" };
		_slots.Setup(_hands, _rightUi, _input);
		AddChild(_slots);
	}

	public override void _ExitTree()
	{
		RenderingServer.FramePreDraw -= OnFramePreDraw;
		PlayerManager.OnPlayerJoined -= OnPlayerJoined;
		PlayerManager.OnPlayerLeft -= OnPlayerLeft;
	}

	private void OnFramePreDraw()
	{
		if (GodotObject.IsInstanceValid(_ui))
		{
			_ui.RefreshPlacement();
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		ApplyTurnInput(delta);

		if (!IsBound())
		{
			return;
		}

		Vector2 anchor = new Vector2(_player.GlobalPosition.X, _player.GlobalPosition.Z);
		Basis desired = Basis.FromEuler(new Vector3(0f, _turnYaw, 0f), EulerOrder.Yxz);
		Vector3 headLocal = desired * _camera.Position;
		Vector2 head = new Vector2(headLocal.X, headLocal.Z);

		CompensateOrigin(anchor, head);
		ApplyRoomScale(head, delta);
		PlaceOrigin(desired, ComputeHeight(delta));
		ApplyHeadRotation();
	}

	private float ComputeHeight(double delta)
	{
		float hmd = _camera.Position.Y;

		if (!VrSettings.ForceHeadHeight)
		{
			return _headHeight - _standingHeight;
		}

		if (!_calibrated)
		{
			return _headHeight - _standingHeight;
		}

		float drift = hmd - _headReference;
		if (drift > VrSettings.HeadFreeRadius)
		{
			_headReference = Mathf.Lerp(_headReference, hmd - VrSettings.HeadFreeRadius, VrSettings.HeadReturnRate * (float)delta);
		}
		else if (drift < -VrSettings.HeadFreeRadius)
		{
			_headReference = Mathf.Lerp(_headReference, hmd + VrSettings.HeadFreeRadius, VrSettings.HeadReturnRate * (float)delta);
		}

		float offset = Mathf.Clamp(hmd - _headReference, -VrSettings.HeadClampDown, VrSettings.HeadClampUp);
		float anchorHeight = GodotObject.IsInstanceValid(_movement.Head)
			? _movement.Head.GlobalPosition.Y - _player.GlobalPosition.Y
			: _headHeight;

		return anchorHeight + offset - hmd;
	}

	private void CompensateOrigin(Vector2 anchor, Vector2 head)
	{
		Vector2 move = anchor - _prevAnchor;
		_prevAnchor = anchor;

		Vector2 camera = anchor + _originOffset + head;
		float current = anchor.DistanceSquaredTo(camera);

		if (new Vector2(anchor.X + move.X, anchor.Y).DistanceSquaredTo(camera) < current)
		{
			_originOffset.X -= move.X;
		}

		if (new Vector2(anchor.X, anchor.Y + move.Y).DistanceSquaredTo(camera) < current)
		{
			_originOffset.Y -= move.Y;
		}
	}

	private void ApplyRoomScale(Vector2 head, double delta)
	{
		if (!VrSettings.RoomScale || InputManager.IsCursorVisible)
		{
			return;
		}

		Vector2 gap = _originOffset + head;
		float length = gap.Length();

		if (length < 0.0001f)
		{
			return;
		}

		if (length > VrSettings.RoomMaxGap)
		{
			_originOffset -= gap;
			return;
		}

		Vector2 step = gap * (Mathf.Min(length, VrSettings.RoomCatchupSpeed * (float)delta) / length);

		_player.GlobalPosition += new Vector3(step.X, 0f, step.Y);
		_originOffset -= step;
		_prevAnchor = new Vector2(_player.GlobalPosition.X, _player.GlobalPosition.Z);
	}

	private void OnPlayerJoined(Player player)
	{
		Bind(player);
	}

	private void OnPlayerLeft(Player player)
	{
		if (player == _player)
		{
			Detach();
			_player = null;
			_movement = null;
		}
	}

	private void Bind(Player player)
	{
		if (IsBound() || !GodotObject.IsInstanceValid(player) || !player.IsLocalPlayer())
		{
			return;
		}

		FirstPersonMovementComponent movement = player.FirstPersonMovementComponent;
		if (movement == null || !GodotObject.IsInstanceValid(movement.Head))
		{
			return;
		}

		_player = player;
		_movement = movement;

		float measured = movement.Head.GlobalPosition.Y - player.GlobalPosition.Y;
		if (measured > 0.2f && measured < 3f)
		{
			_headHeight = measured;
		}

		Attach();

		GD.Print($"[PratfallVR] bound to local player, head height {_headHeight}");
		DumpHierarchy();
	}

	private bool IsBound()
	{
		return GodotObject.IsInstanceValid(_player)
			&& _movement != null
			&& GodotObject.IsInstanceValid(_movement.Head);
	}

	public override void _Process(double delta)
	{
		ShadowGameCamera();
		HandleScaleKeys();
		HandleHandKeys();
		Calibrate();

		if (!IsBound())
		{
			if (_attached)
			{
				Detach();
			}
			Bind(Player.LocalPlayer);
		}

		if (!IsBound())
		{
			FollowGameCamera();
		}
	}

	private void ShadowGameCamera()
	{
		Camera3D current = GetViewport().GetCamera3D();
		if (current != null && current != _camera)
		{
			SetGameCamera(current);
			_camera.MakeCurrent();
			return;
		}

		if (!GodotObject.IsInstanceValid(_gameCamera) || !_gameCamera.IsInsideTree())
		{
			SetGameCamera(FindGameCamera(GetTree().Root));
		}
	}

	private void SetGameCamera(Camera3D camera)
	{
		if (camera == _gameCamera)
		{
			return;
		}

		_gameCamera = camera;
		if (camera != null)
		{
			GD.Print($"[PratfallVR] tracking game camera {camera.GetPath()}");
		}
	}

	private Camera3D FindGameCamera(Node node)
	{
		if (node == this)
		{
			return null;
		}

		if (node is Camera3D camera && camera != _camera && camera.GetViewport() == GetViewport())
		{
			return camera;
		}

		foreach (Node child in node.GetChildren())
		{
			Camera3D found = FindGameCamera(child);
			if (found != null)
			{
				return found;
			}
		}

		return null;
	}

	private void PlaceOrigin(Basis desired, float height)
	{
		if (!_attached)
		{
			return;
		}

		Basis inverse = _player.GlobalBasis.Orthonormalized().Inverse();

		_origin.Transform = new Transform3D(
			inverse * desired,
			inverse * new Vector3(_originOffset.X, height, _originOffset.Y));
	}

	private void Attach()
	{
		if (_attached || !GodotObject.IsInstanceValid(_player) || !GodotObject.IsInstanceValid(_origin))
		{
			return;
		}

		_origin.Reparent(_player, keepGlobalTransform: false);
		_player.TreeExiting += Detach;
		_attached = true;
		_originOffset = Vector2.Zero;
		_prevAnchor = new Vector2(_player.GlobalPosition.X, _player.GlobalPosition.Z);

		if (GodotObject.IsInstanceValid(_interaction))
		{
			_interaction.Bind(_player, _movement.Camera);
		}

		AttachHandIk();

		GD.Print("[PratfallVR] rig attached to player body");
	}

	private void AttachHandIk()
	{
		if (GodotObject.IsInstanceValid(_handIk))
		{
			_handIk.QueueFree();
			_handIk = null;
		}

		Skeleton3D skeleton = VrHandIk.FindSkeleton(_player);
		if (skeleton == null)
		{
			GD.PrintErr("[PratfallVR] no skeleton on the player, hands not wired");
			return;
		}

		_handIk = new VrHandIk { Name = "VrHandIk" };
		_handIk.Setup(_hands);
		skeleton.AddChild(_handIk);
		_handIk.Resolve(_player, skeleton);
	}

	private void Detach()
	{
		if (!_attached)
		{
			return;
		}

		if (GodotObject.IsInstanceValid(_handIk))
		{
			_handIk.QueueFree();
		}
		_handIk = null;

		_attached = false;
		_originOffset = Vector2.Zero;

		if (GodotObject.IsInstanceValid(_interaction))
		{
			_interaction.Unbind();
		}

		if (GodotObject.IsInstanceValid(_player))
		{
			_player.TreeExiting -= Detach;
		}

		if (GodotObject.IsInstanceValid(_origin) && _origin.IsInsideTree())
		{
			_origin.Reparent(this, keepGlobalTransform: true);
			GD.Print("[PratfallVR] rig detached from player body");
		}
	}

	private void ApplyHeadRotation()
	{
		Vector3 euler = _camera.GlobalBasis.Orthonormalized().GetEuler(EulerOrder.Yxz);
		float pitch = Mathf.Clamp(-euler.X, -PitchLimit, PitchLimit);
		float yaw = Mathf.Wrap(euler.Y + Mathf.Pi, -Mathf.Pi, Mathf.Pi);

		_movement.SetRotation(new Vector2(pitch, yaw));
	}

	private void FollowGameCamera()
	{
		if (!GodotObject.IsInstanceValid(_gameCamera))
		{
			return;
		}

		float yaw = _gameCamera.GlobalBasis.Orthonormalized().GetEuler(EulerOrder.Yxz).Y;
		_origin.GlobalTransform = new Transform3D(
			Basis.FromEuler(new Vector3(0f, yaw, 0f), EulerOrder.Yxz),
			_gameCamera.GlobalPosition - Vector3.Up * _standingHeight);
	}

	private void HandleHandKeys()
	{
		bool toggle = Input.IsPhysicalKeyPressed(Key.Kp0);
		if (toggle && !_handToggleHeld)
		{
			VrSettings.HandIk = !VrSettings.HandIk;
			GD.Print($"[PratfallVR] hand ik {(VrSettings.HandIk ? "on" : "off")}");
		}
		_handToggleHeld = toggle;

		bool left = Input.IsPhysicalKeyPressed(Key.Kp1);
		if (left && !_calibrateLeftHeld && GodotObject.IsInstanceValid(_handIk))
		{
			_handIk.Calibrate(right: false);
		}
		_calibrateLeftHeld = left;

		bool right = Input.IsPhysicalKeyPressed(Key.Kp3);
		if (right && !_calibrateRightHeld && GodotObject.IsInstanceValid(_handIk))
		{
			_handIk.Calibrate(right: true);
		}
		_calibrateRightHeld = right;

		bool mirror = Input.IsPhysicalKeyPressed(Key.Kp2);
		if (mirror && !_mirrorHeld)
		{
			VrHandIk.MirrorToRight();
		}
		_mirrorHeld = mirror;

		bool save = Input.IsPhysicalKeyPressed(Key.Kp5);
		if (save && !_handPrintHeld)
		{
			VrSettings.SaveHands();
		}
		_handPrintHeld = save;
	}

	private void HandleScaleKeys()
	{
		bool down = Input.IsPhysicalKeyPressed(Key.F6);
		bool up = Input.IsPhysicalKeyPressed(Key.F7);
		bool reset = Input.IsPhysicalKeyPressed(Key.F8);

		if (down && !_scaleDownHeld)
		{
			SetWorldScale(VrSettings.WorldScale - VrSettings.WorldScaleStep);
		}
		if (up && !_scaleUpHeld)
		{
			SetWorldScale(VrSettings.WorldScale + VrSettings.WorldScaleStep);
		}
		if (reset && !_scaleResetHeld)
		{
			SetWorldScale(VrSettings.WorldScaleDefault);
		}

		_scaleDownHeld = down;
		_scaleUpHeld = up;
		_scaleResetHeld = reset;
	}

	private void SetWorldScale(float scale)
	{
		VrSettings.WorldScale = Mathf.Clamp(scale, VrSettings.WorldScaleMin, VrSettings.WorldScaleMax);
		XRServer.WorldScale = VrSettings.WorldScale;
		_calibrated = false;
		GD.Print($"[PratfallVR] world scale {VrSettings.WorldScale:F2} (F6 smaller, F7 bigger, F8 reset)");
	}

	private void Calibrate()
	{
		if (_calibrated)
		{
			return;
		}

		float height = _camera.Position.Y;
		if (height < 0.1f)
		{
			return;
		}

		_standingHeight = height;
		_headReference = height;
		_calibrated = true;
		GD.Print($"[PratfallVR] standing height calibrated to {_standingHeight}");
	}

	private void ApplyTurnInput(double delta)
	{
		float turn = Input.GetAxis(InputActions.LookLeft, InputActions.LookRight);
		if (GodotObject.IsInstanceValid(_input) && Mathf.Abs(_input.TurnAxis) > Mathf.Abs(turn))
		{
			turn = _input.TurnAxis;
		}

		if (Mathf.Abs(turn) > 0.001f)
		{
			float previous = _turnYaw;
			_turnYaw = Mathf.Wrap(_turnYaw - turn * TurnSpeed * (float)delta, -Mathf.Pi, Mathf.Pi);
			PivotAroundHead(previous, _turnYaw);
		}
	}

	private void PivotAroundHead(float from, float to)
	{
		Vector3 head = _camera.Position;
		Vector3 before = Basis.FromEuler(new Vector3(0f, from, 0f), EulerOrder.Yxz) * head;
		Vector3 after = Basis.FromEuler(new Vector3(0f, to, 0f), EulerOrder.Yxz) * head;

		_originOffset -= new Vector2(after.X - before.X, after.Z - before.Z);
	}

	private static void LogTrackers()
	{
		Godot.Collections.Dictionary trackers = XRServer.GetTrackers((int)XRServer.TrackerType.Any);
		GD.Print($"[PratfallVR] trackers: {trackers.Count}");
		foreach (Variant key in trackers.Keys)
		{
			GD.Print($"[PratfallVR]   tracker {key}");
		}
	}

	private void DumpHierarchy()
	{
		if (_dumped)
		{
			return;
		}
		_dumped = true;

		GD.Print($"[PratfallVR] player      {_player.GetPath()} pos={_player.GlobalPosition}");
		GD.Print($"[PratfallVR] head        {Describe(_movement.Head)}");
		GD.Print($"[PratfallVR] game camera {Describe(_movement.Camera)}");
		GD.Print($"[PratfallVR] camera fwd  {Describe(_player.CameraForward)}");
		GD.Print($"[PratfallVR] camera under head: {GodotObject.IsInstanceValid(_movement.Camera) && _movement.Head.IsAncestorOf(_movement.Camera)}");
		GD.Print($"[PratfallVR] world scale {XRServer.WorldScale}");

		XRInterface xr = XRServer.PrimaryInterface;
		if (xr != null)
		{
			GD.Print($"[PratfallVR] play area mode {xr.GetPlayAreaMode()}");
		}
	}

	private static string Describe(Node3D node)
	{
		if (!GodotObject.IsInstanceValid(node))
		{
			return "<invalid>";
		}
		return $"{node.GetPath()} pos={node.GlobalPosition}";
	}
}
