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
	private VrGrab _grab;
	private VrTriggers _triggers;
	private VrPickaxe _pickaxe;
	private VrBelt _belt;
	private VrFlare _flare;
	private VrPanelButtons _panelButtons;
	private VrHandUi _promptUi;
	private VrPing _ping;
	private VrMarkers _markers;
	private VrMenuDog _menuDog;
	private VrHandUi _leftUi;
	private VrHandUi _rightUi;
	private VrSlotPointer _slots;
	private VrHandIk _handIk;
	private VrNetSync _netSync;
	private VrTunnel _tunnel;
	private bool _snapReady = true;
	private bool _turning;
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
	private bool _grabToggleHeld;
	private bool _triggerToggleHeld;
	private bool _autoGrabHeld;
	private bool _throwDownHeld;
	private bool _throwUpHeld;
	private bool _dumpHeld;
	private bool _rangeDownHeld;
	private bool _rangeUpHeld;
	private bool _modeHeld;
	private bool _rollHeld;
	private bool _panelsHeld;
	private bool _aimHeld;
	private Node3D _spectator;
	private bool _calibrateLeftHeld;
	private bool _calibrateRightHeld;
	private bool _mirrorHeld;

	public static VrRig Instance { get; private set; }

	public VrHands Hands => _hands;

	public VrUi Ui => _ui;

	public bool BothGripsHeld =>
		GodotObject.IsInstanceValid(_input) && _input.GripLeft && _input.GripRight;

	public override void _Ready()
	{
		ProcessPriority = 1000;
		ProcessPhysicsPriority = 1000;
		TopLevel = true;
		Instance = this;

		VrSettings.LoadHands();
		VrSettings.LoadScale();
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

		_tunnel = new VrTunnel();
		_camera.AddChild(_tunnel);

		_input = new VrInput { Name = "VrInput" };
		_input.Setup(_hands);
		AddChild(_input);

		_ui = new VrUi { Name = "VrUi" };
		_ui.Setup(_camera, _hands, _origin);
		AddChild(_ui);

		_interaction = new VrInteraction { Name = "VrInteraction" };
		_interaction.Setup(_hands);
		AddChild(_interaction);

		_grab = new VrGrab { Name = "VrGrab" };
		_grab.Setup(_hands, _input, this);
		AddChild(_grab);

		_triggers = new VrTriggers { Name = "VrTriggers" };
		_triggers.Setup(_hands, _input, _origin);
		AddChild(_triggers);
		_grab.SetTriggers(_triggers);
		_grab.SetInteractionView(_interaction);

		_pickaxe = new VrPickaxe { Name = "VrPickaxe" };
		_pickaxe.Setup(_hands, _input, _triggers);
		AddChild(_pickaxe);

		_belt = new VrBelt { Name = "VrBelt" };
		_belt.Setup(_hands, _input, _triggers, _grab);
		AddChild(_belt);

		_flare = new VrFlare { Name = "VrFlare" };
		_flare.Setup(_hands, _input, _triggers, _grab);
		AddChild(_flare);

		AddChild(new VrGlyphs { Name = "VrGlyphs" });
		AddChild(new VrGraphics { Name = "VrGraphics" });

		_ping = new VrPing { Name = "VrPing" };
		_ping.Setup(_hands);
		AddChild(_ping);

		_markers = new VrMarkers { Name = "VrMarkers" };
		_markers.Setup(_camera);
		AddChild(_markers);

		_menuDog = new VrMenuDog { Name = "VrMenuDog" };
		_menuDog.Setup(_hands, _ui, _camera);
		AddChild(_menuDog);

		_netSync = VrNetSync.Instance;
		_netSync?.Setup(_hands);

		CreateHandUi();

		PlayerManager.OnPlayerJoined += OnPlayerJoined;
		PlayerManager.OnPlayerLeft += OnPlayerLeft;

		RenderingServer.FramePreDraw += OnFramePreDraw;

		GD.Print($"[PratfallVR] physics interpolation: {ProjectSettings.GetSetting("physics/common/physics_interpolation", false)}");
		LogTrackers();
		FocusWindow();
		GD.Print("[PratfallVR] rig ready");
	}

	private const int PromptWidth = 1300;

	private static void Centre(Control node)
	{
		node.Size = new Vector2(PromptWidth, Mathf.Min(node.Size.Y, 110f));
		node.GrowHorizontal = Control.GrowDirection.Both;
		node.GrowVertical = Control.GrowDirection.End;

		Align(node);
	}

	private static void Stack(Control node)
	{
		node.Size = new Vector2(PromptWidth, 150f);
		node.GrowHorizontal = Control.GrowDirection.Both;
		node.GrowVertical = Control.GrowDirection.End;

		if (node is BoxContainer box)
		{
			box.Alignment = BoxContainer.AlignmentMode.Begin;
		}

		Align(node);
	}

	private static void Align(Node node)
	{
		if (node is BoxContainer container)
		{
			container.Alignment = container is VBoxContainer
				? container.Alignment
				: BoxContainer.AlignmentMode.Center;
		}

		if (node is Label label)
		{
			label.HorizontalAlignment = HorizontalAlignment.Center;
		}

		foreach (Node child in node.GetChildren())
		{
			if (child is Control control)
			{
				control.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
				Align(control);
			}
		}
	}

	private void CreateHandUi()
	{
		_leftUi = new VrHandUi { Name = "VrLeftUi" };
		VrSettings.LoadPanels();

		_leftUi.Setup(_camera, new Vector2I(640, 1010), VrSettings.LeftPanelOffset, VrSettings.LeftPanelEuler);
		_leftUi.Add("HitPointsBarBox", new Vector2(0f, 0f));
		_leftUi.Add("ToolsContainer", new Vector2(130f, 355f));
		_leftUi.Add(hud => hud.BuffBar, new Vector2(130f, 230f), bar =>
		{
			if (bar is BoxContainer box)
			{
				box.Alignment = BoxContainer.AlignmentMode.Begin;
			}
			bar.GrowHorizontal = Control.GrowDirection.End;
			bar.GrowVertical = Control.GrowDirection.End;
		});
		_hands.Left.AddChild(_leftUi);

		_rightUi = new VrHandUi { Name = "VrRightUi" };
		_rightUi.Setup(_camera, new Vector2I(1090, 620), VrSettings.RightPanelOffset, VrSettings.RightPanelEuler);
		_rightUi.Add("GoldCoinsBox", new Vector2(195f, 0f));
		_rightUi.Add("InventorySlots", new Vector2(13f, 140f));
		_rightUi.Add(_ => DepthMeterUIController.Instance?.Parent, new Vector2(790f, 20f));
		_rightUi.Add(hud => hud.ModeIcon, new Vector2(615f, 14f));
		_hands.Right.AddChild(_rightUi);

		_promptUi = new VrHandUi { Name = "VrPromptUi" };
		_promptUi.Setup(_camera, new Vector2I(1300, 460), VrSettings.PromptOffset, VrSettings.PromptEuler);
		_promptUi.Billboard = true;
		_promptUi.Add(hud => hud.InteractionPanel, new Vector2(0f, 20f), Centre);
		_promptUi.Add(hud => hud.InteractionButtonPrompt, new Vector2(0f, 130f), Centre);
		_promptUi.Add(hud => hud.InteractionDetailPanel, new Vector2(0f, 240f), Centre);
		_promptUi.Add(_ => ButtonPrompBarController.Instance?.BoxContainer, new Vector2(0f, 300f), Stack);
		_promptUi.Add(hud => hud.PrimaryActionProgressBar, new Vector2(560f, 30f));
		_hands.Right.AddChild(_promptUi);

		_panelButtons = new VrPanelButtons { Name = "VrPanelButtons" };
		_panelButtons.Setup(_hands, _input, _leftUi, _rightUi);
		AddChild(_panelButtons);

		_slots = new VrSlotPointer { Name = "VrSlotPointer" };
		_slots.Setup(_hands, _rightUi, _input);
		AddChild(_slots);
		_grab.SetSlotPointer(_slots);
		_pickaxe.SetSlotPointer(_slots);
	}

	public override void _ExitTree()
	{
		if (Instance == this)
		{
			Instance = null;
		}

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
		if (UpdateSpectator())
		{
			return;
		}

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
		ApplyHeadTilt();
	}

	private void ApplyHeadTilt()
	{
		bool active = VrSettings.HeadTilt
			&& GodotObject.IsInstanceValid(_movement)
			&& GodotObject.IsInstanceValid(_movement.Head)
			&& !IsRagdolling();

		float roll = active ? HeadRoll() : 0f;
		Vector3 axis = active ? _movement.Head.GlobalBasis.Z : Vector3.Forward;

		if (GodotObject.IsInstanceValid(_handIk))
		{
			_handIk.SetHeadRoll(axis, roll);
		}

		if (GodotObject.IsInstanceValid(_netSync))
		{
			_netSync.SetRoll(roll);
		}
	}

	private float HeadRoll()
	{
		Basis basis = _camera.Transform.Basis.Orthonormalized();
		Vector3 forward = -basis.Z;
		Vector3 up = basis.Y;

		Vector3 flatUp = Vector3.Up - forward * Vector3.Up.Dot(forward);
		if (flatUp.LengthSquared() < 0.0001f)
		{
			return 0f;
		}

		float roll = flatUp.Normalized().SignedAngleTo(up, forward);
		if (Mathf.Abs(roll) < Mathf.DegToRad(VrSettings.HeadTiltDeadzone))
		{
			return 0f;
		}

		float limit = Mathf.DegToRad(VrSettings.HeadTiltLimit);
		return Mathf.Clamp(roll * VrSettings.HeadTiltScale, -limit, limit);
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
		_netSync?.Bind(player);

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
		ulong profile = VrProfile.Begin();
		VrProfile.Frame();

		ShadowGameCamera();
		HandleScaleKeys();
		HandleHandKeys();
		Calibrate();
		DriveTunnel((float)delta);
		HideCrosshair();

		if (GodotObject.IsInstanceValid(_promptUi))
		{
			_promptUi.Enabled = !VrSettings.HidePrompts;
		}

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

		VrProfile.End("rig", profile);
	}

	private void FocusWindow()
	{
		if (!VrSettings.FocusOnStart)
		{
			return;
		}

		DisplayServer.WindowMoveToForeground();
		GetTree().Root.GrabFocus();

		GD.Print($"[PratfallVR] window pulled to foreground, focused {DisplayServer.WindowIsFocused()}");
	}

	private static void HideCrosshair()
	{
		if (!VrSettings.HideCrosshair)
		{
			return;
		}

		Control crosshair = PlayerHudController.Instance?.Crosshair;
		if (GodotObject.IsInstanceValid(crosshair) && crosshair.Visible)
		{
			crosshair.Visible = false;
		}
	}

	private void DriveTunnel(float delta)
	{
		if (!GodotObject.IsInstanceValid(_tunnel))
		{
			return;
		}

		bool moving = false;

		if (_player is RigidBody3D body && GodotObject.IsInstanceValid(body))
		{
			Vector3 velocity = body.LinearVelocity;
			float horizontal = new Vector2(velocity.X, velocity.Z).Length();
			float vertical = Mathf.Abs(velocity.Y);

			moving = horizontal > VrSettings.TunnelingSpeed
				|| vertical > VrSettings.TunnelingFallSpeed;
		}

		_tunnel.Drive(delta, moving || (_turning && VrSettings.SmoothTurn));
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
		Basis tilt = BodyTilt();

		Vector3 head = _camera.Position;
		Vector3 shift = tilt * (desired * head) - desired * head;
		Vector3 local = new Vector3(_originOffset.X, height, _originOffset.Y) - shift;

		_origin.Transform = new Transform3D(inverse * tilt * desired, inverse * local);
	}

	private Basis BodyTilt()
	{
		if (!VrSettings.CameraRoll)
		{
			return Basis.Identity;
		}

		if (!IsRagdolling() || !GodotObject.IsInstanceValid(_movement.Head))
		{
			return Basis.Identity;
		}

		Basis head = _movement.Head.GlobalBasis.Orthonormalized();
		Basis body = _player.GlobalBasis.Orthonormalized();
		Vector3 euler = (body.Inverse() * head).GetEuler(EulerOrder.Yxz);

		float roll = Mathf.Wrap(euler.Z, -Mathf.Pi, Mathf.Pi) * VrSettings.CameraRollStrength;
		float pitch = Mathf.Wrap(euler.X, -Mathf.Pi, Mathf.Pi) * VrSettings.CameraRollStrength;

		return Basis.FromEuler(new Vector3(pitch, 0f, roll), EulerOrder.Yxz);
	}

	private bool IsRagdolling()
	{
		if (!GodotObject.IsInstanceValid(_player))
		{
			return false;
		}

		PlayerUnconsciousComponent unconscious = _player.PlayerUnconsciousComponent;
		if (unconscious != null && unconscious.IsUnconscious)
		{
			return true;
		}

		DeathComponent death = _player.DeathComponent;
		return death != null && death.IsDead();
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

		if (GodotObject.IsInstanceValid(_grab))
		{
			_grab.Bind(_player);
		}

		if (GodotObject.IsInstanceValid(_triggers))
		{
			_triggers.Bind(_player, _camera);
		}

		if (GodotObject.IsInstanceValid(_pickaxe))
		{
			_pickaxe.Bind(_player);
		}

		if (GodotObject.IsInstanceValid(_belt))
		{
			_belt.Bind(_player);
		}

		if (GodotObject.IsInstanceValid(_flare))
		{
			_flare.Bind(_player);
		}

		if (GodotObject.IsInstanceValid(_panelButtons))
		{
			_panelButtons.Bind(_player);
		}

		if (GodotObject.IsInstanceValid(_ping))
		{
			_ping.Bind(_player);
		}

		if (GodotObject.IsInstanceValid(_markers))
		{
			_markers.Bind(_player);
		}

		if (VrSettings.LineUsesSkinColor)
		{
			_hands.SetLineColor(_player.GetColor());
			_player.OnPlayerColorChanged += OnPlayerColorChanged;
		}

		HideCrosshair();
		AttachHandIk();

		GD.Print("[PratfallVR] rig attached to player body");
	}

	private Node3D DetachedEye()
	{
		CharacterEditorUIController editor = CharacterEditorUIController.Instance;
		if (GodotObject.IsInstanceValid(editor) && editor.IsVisible())
		{
			CharacterEditorCamera found = FindEditorCamera(_player);
			if (GodotObject.IsInstanceValid(found))
			{
				return GodotObject.IsInstanceValid(found.Camera) ? found.Camera : found;
			}

			Camera3D active = GetViewport().GetCamera3D();
			if (GodotObject.IsInstanceValid(active) && active != _camera)
			{
				return active;
			}
		}

		return null;
	}

	private static CharacterEditorCamera FindEditorCamera(Node node)
	{
		if (!GodotObject.IsInstanceValid(node))
		{
			return null;
		}

		foreach (Node child in node.GetChildren())
		{
			if (child is CharacterEditorCamera editor)
			{
				return editor;
			}
		}

		return null;
	}

	private bool UpdateSpectator()
	{
		Node3D camera = GodotObject.IsInstanceValid(_player)
			? _player.PlayerSpectateOnDeathComponent?.SpectatorCamera
			: null;

		camera ??= DetachedEye();

		if (!GodotObject.IsInstanceValid(camera))
		{
			if (_spectator != null)
			{
				_spectator = null;
				ShowBody(false);
				_headReference = 0f;
				_calibrated = false;
				Attach();
				_netSync?.SetActive(true);
				GD.Print("[PratfallVR] left spectator mode");
			}
			return false;
		}

		if (_spectator != camera)
		{
			_spectator = camera;
			Detach();
			ShowBody(true);
			_netSync?.SetActive(false);
			GD.Print("[PratfallVR] entered spectator mode");
		}

		Node3D eye = camera is SpectatorCamera spectator && GodotObject.IsInstanceValid(spectator.Camera)
			? spectator.Camera
			: camera;

		if (!GodotObject.IsInstanceValid(eye) || !GodotObject.IsInstanceValid(_origin) || !_origin.IsInsideTree())
		{
			return true;
		}

		Transform3D target = eye.GlobalTransform;
		Vector3 forward = -target.Basis.Z;
		Basis yaw = Basis.FromEuler(new Vector3(0f, Mathf.Atan2(-forward.X, -forward.Z), 0f), EulerOrder.Yxz);

		_origin.GlobalTransform = new Transform3D(yaw, target.Origin - yaw * _camera.Position);

		if (VrSettings.SpectatorLook && IsBound())
		{
			WriteHeadRotation();
		}

		return true;
	}

	private void ShowBody(bool spectating)
	{
		if (GodotObject.IsInstanceValid(_player))
		{
			_player.SetNodesHiddenLocally(!spectating);
		}
	}

	private void OnPlayerColorChanged(Color color)
	{
		if (GodotObject.IsInstanceValid(_hands))
		{
			_hands.SetLineColor(color);
		}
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
		_handIk.AttachTo(skeleton);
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

		if (GodotObject.IsInstanceValid(_grab))
		{
			_grab.Unbind();
		}

		if (GodotObject.IsInstanceValid(_triggers))
		{
			_triggers.Unbind();
		}

		if (GodotObject.IsInstanceValid(_pickaxe))
		{
			_pickaxe.Unbind();
		}

		if (GodotObject.IsInstanceValid(_belt))
		{
			_belt.Unbind();
		}

		if (GodotObject.IsInstanceValid(_flare))
		{
			_flare.Unbind();
		}

		if (GodotObject.IsInstanceValid(_panelButtons))
		{
			_panelButtons.Unbind();
		}

		if (GodotObject.IsInstanceValid(_ping))
		{
			_ping.Unbind();
		}

		if (GodotObject.IsInstanceValid(_player))
		{
			_player.TreeExiting -= Detach;
			_player.OnPlayerColorChanged -= OnPlayerColorChanged;
		}

		if (GodotObject.IsInstanceValid(_origin) && _origin.IsInsideTree())
		{
			_origin.Reparent(this, keepGlobalTransform: true);
			GD.Print("[PratfallVR] rig detached from player body");
		}
	}

	private void ApplyHeadRotation()
	{
		bool ragdoll = VrSettings.CameraRoll && IsRagdolling();

		if (GodotObject.IsInstanceValid(_handIk))
		{
			_handIk.Suspended = ragdoll;
		}

		if (ragdoll)
		{
			return;
		}

		WriteHeadRotation();
	}

	private void WriteHeadRotation()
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

		bool grab = Input.IsPhysicalKeyPressed(Key.Kp6);
		if (grab && !_grabToggleHeld)
		{
			VrSettings.Grab = !VrSettings.Grab;
			GD.Print($"[PratfallVR] grip grabbing {(VrSettings.Grab ? "on" : "off")}");
		}
		_grabToggleHeld = grab;

		bool aim = Input.IsPhysicalKeyPressed(Key.F5);
		if (aim && !_aimHeld)
		{
			VrSettings.PickaxeAimEuler = new Vector3(
				VrSettings.PickaxeAimEuler.X,
				Mathf.Wrap(VrSettings.PickaxeAimEuler.Y + 90f, 0f, 360f),
				VrSettings.PickaxeAimEuler.Z);
			GD.Print($"[PratfallVR] pickaxe aim euler {VrSettings.PickaxeAimEuler} (F5 to rotate)");
		}
		_aimHeld = aim;

		bool panels = Input.IsPhysicalKeyPressed(Key.F4);
		if (panels && !_panelsHeld)
		{
			VrSettings.ReloadPanels();
			_leftUi?.SetPlacement(VrSettings.LeftPanelOffset, VrSettings.LeftPanelEuler);
			_rightUi?.SetPlacement(VrSettings.RightPanelOffset, VrSettings.RightPanelEuler);
			_promptUi?.SetPlacement(VrSettings.PromptOffset, VrSettings.PromptEuler);
		}
		_panelsHeld = panels;

		bool roll = Input.IsPhysicalKeyPressed(Key.F3);
		if (roll && !_rollHeld)
		{
			VrSettings.CameraRoll = !VrSettings.CameraRoll;
			GD.Print($"[PratfallVR] camera roll {(VrSettings.CameraRoll ? "on" : "off")}");
		}
		_rollHeld = roll;

		bool mode = Input.IsPhysicalKeyPressed(Key.KpPeriod);
		if (mode && !_modeHeld)
		{
			VrSettings.DoubleHand = !VrSettings.DoubleHand;
			GD.Print($"[PratfallVR] double hand mode {(VrSettings.DoubleHand ? "on" : "off")} (numpad * to save)");
		}
		_modeHeld = mode;

		bool auto = Input.IsPhysicalKeyPressed(Key.Kp4);
		if (auto && !_autoGrabHeld)
		{
			VrSettings.AutoGrab = !VrSettings.AutoGrab;
			GD.Print($"[PratfallVR] auto grab {(VrSettings.AutoGrab ? "on" : "off")}");
		}
		_autoGrabHeld = auto;

		bool weaker = Input.IsPhysicalKeyPressed(Key.F10);
		if (weaker && !_throwDownHeld)
		{
			SetThrowPower(VrSettings.ThrowVelocityScale - VrSettings.ThrowVelocityStep);
		}
		_throwDownHeld = weaker;

		bool stronger = Input.IsPhysicalKeyPressed(Key.F11);
		if (stronger && !_throwUpHeld)
		{
			SetThrowPower(VrSettings.ThrowVelocityScale + VrSettings.ThrowVelocityStep);
		}
		_throwUpHeld = stronger;

		bool shorter = Input.IsPhysicalKeyPressed(Key.F1);
		if (shorter && !_rangeDownHeld)
		{
			SetPickaxeRange(VrSettings.PickaxeRange - VrSettings.PickaxeRangeStep);
		}
		_rangeDownHeld = shorter;

		bool longer = Input.IsPhysicalKeyPressed(Key.F2);
		if (longer && !_rangeUpHeld)
		{
			SetPickaxeRange(VrSettings.PickaxeRange + VrSettings.PickaxeRangeStep);
		}
		_rangeUpHeld = longer;

		bool dump = Input.IsPhysicalKeyPressed(Key.F12);
		if (dump && !_dumpHeld)
		{
			DumpBindings();
			_promptUi?.DumpContents();
			_rightUi?.DumpContents();
			_leftUi?.DumpContents();
		}
		_dumpHeld = dump;

		bool triggers = Input.IsPhysicalKeyPressed(Key.KpSubtract);
		if (triggers && !_triggerToggleHeld)
		{
			VrSettings.Triggers = !VrSettings.Triggers;
			GD.Print($"[PratfallVR] triggers {(VrSettings.Triggers ? "on" : "off")}");
		}
		_triggerToggleHeld = triggers;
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

	private static void DumpBindings()
	{
		string[] actions =
		{
			"interact", "use_pickaxe", "primary_action", "drop_item",
			"catch", "catch_toggle", "item_stash", "throw_flare",
			"honk", "ping", "emote", "item_select_next", "item_select_previous"
		};

		foreach (string action in actions)
		{
			StringName name = new StringName(action);
			if (!InputMap.HasAction(name))
			{
				GD.Print($"[PratfallVR] action '{action}' missing");
				continue;
			}

			foreach (InputEvent bound in InputMap.ActionGetEvents(name))
			{
				GD.Print($"[PratfallVR] '{action}' <- {bound.AsText()} [{bound.GetType().Name}]");
			}
		}
	}

	private void SetPickaxeRange(int range)
	{
		VrSettings.PickaxeRange = Mathf.Clamp(range, 1, 12);
		if (GodotObject.IsInstanceValid(_player) && _player.PlayerPickaxeComponent != null)
		{
			_player.PlayerPickaxeComponent.Range = VrSettings.PickaxeRange;
		}
		GD.Print($"[PratfallVR] pickaxe range {VrSettings.PickaxeRange} (F1 shorter, F2 longer)");
	}

	private static void SetThrowPower(float scale)
	{
		VrSettings.ThrowVelocityScale = Mathf.Clamp(scale, 0.2f, 8f);
		GD.Print($"[PratfallVR] throw power {VrSettings.ThrowVelocityScale:F2} (F10 weaker, F11 stronger)");
	}

	private void SetWorldScale(float scale)
	{
		VrSettings.WorldScale = Mathf.Clamp(scale, VrSettings.WorldScaleMin, VrSettings.WorldScaleMax);
		XRServer.WorldScale = VrSettings.WorldScale;
		_calibrated = false;
		GD.Print($"[PratfallVR] world scale {VrSettings.WorldScale:F2} (F6 smaller, F7 bigger, F8 reset)");
	}

	public bool TryMeasureWingspan(out float wingspan, out float suggested)
	{
		wingspan = 0f;
		suggested = VrSettings.WorldScale;

		if (!GodotObject.IsInstanceValid(_hands)
			|| !_hands.Left.GetHasTrackingData()
			|| !_hands.Right.GetHasTrackingData())
		{
			return false;
		}

		float tracked = _hands.Left.GlobalPosition.DistanceTo(_hands.Right.GlobalPosition);
		if (tracked < 0.2f || VrSettings.WorldScale < 0.01f)
		{
			return false;
		}

		wingspan = tracked / VrSettings.WorldScale;

		suggested = Mathf.Clamp(
			VrSettings.WorldScaleDefault * VrSettings.ReferenceWingspan / wingspan,
			VrSettings.WorldScaleMin,
			VrSettings.WorldScaleMax);

		return true;
	}

	public void ApplyWorldScale(float scale)
	{
		SetWorldScale(scale);
		VrSettings.SaveScale();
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

		float previous = _turnYaw;
		_turning = false;

		if (VrSettings.SmoothTurn)
		{
			if (Mathf.Abs(turn) > 0.001f)
			{
				float speed = Mathf.DegToRad(VrSettings.SmoothTurnSpeed);
				_turnYaw = Mathf.Wrap(_turnYaw - turn * speed * (float)delta, -Mathf.Pi, Mathf.Pi);
				_turning = true;
			}
		}
		else if (_snapReady && Mathf.Abs(turn) > VrSettings.SnapTurnThreshold)
		{
			float step = Mathf.DegToRad(VrSettings.SnapTurnAngle) * Mathf.Sign(turn);
			_turnYaw = Mathf.Wrap(_turnYaw - step, -Mathf.Pi, Mathf.Pi);
			_snapReady = false;
		}
		else if (Mathf.Abs(turn) < VrSettings.SnapTurnRelease)
		{
			_snapReady = true;
		}

		if (!Mathf.IsEqualApprox(previous, _turnYaw))
		{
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
