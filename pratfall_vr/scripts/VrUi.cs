using System.Collections.Generic;
using Godot;

public partial class VrUi : Node3D
{
	private class Adoption
	{
		public CanvasLayer Origin;
		public Node OriginParent;
		public CanvasLayer Mirror;
	}

	private const float PanelWidth = 2.5f;
	private const float MenuDistance = 2.5f;
	private const float HudDistance = 2f;
	private const float RecenterDegrees = 35f;
	private const float BackdropAlpha = 0.45f;
	private const float BackdropCoverage = 0.95f;
	private const int HudUpdateInterval = 3;

	public const string PanelShaderCode = @"
shader_type spatial;
render_mode blend_premul_alpha, unshaded, cull_disabled, depth_draw_never, depth_test_disabled;

uniform sampler2D ui_texture : source_color, filter_linear, repeat_disable;

void fragment() {
	vec4 c = texture(ui_texture, UV);
	ALBEDO = c.rgb;
	ALPHA = c.a;
}
";

	private Vector2I _size = new Vector2I(1920, 1080);
	private Vector2 _quadSize = Vector2.One;
	private SubViewport _viewport;
	private MeshInstance3D _panel;
	private Node3D _surface;
	private XRCamera3D _camera;
	private VrHands _hands;
	private XROrigin3D _origin;
	private Vector2 _lastPointer = Vector2.Zero;
	private float _yaw;
	private bool _yawSet;
	private Camera3D _flatCamera;
	private int _search;

	private const int SearchInterval = 30;
	private bool _menuMode;
	private bool _initialised;
	private int _frame;
	private const int ReportInterval = 600;
	private int _fpsCountdown = ReportInterval;

	private readonly List<Adoption> _adoptions = new List<Adoption>();

	public void Setup(XRCamera3D camera, VrHands hands, XROrigin3D origin)
	{
		_camera = camera;
		_hands = hands;
		_origin = origin;
	}

	public override void _Ready()
	{
		ProcessPriority = 1001;
		TopLevel = true;

		_size = ResolveDesignSize();
		float aspect = (float)_size.Y / _size.X;
		_quadSize = new Vector2(PanelWidth, PanelWidth * aspect);

		_viewport = new SubViewport
		{
			Name = "VrUiViewport",
			Size = _size,
			TransparentBg = true,
			RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
			HandleInputLocally = true
		};

		AddChild(_viewport);

		_panel = new MeshInstance3D
		{
			Name = "VrUiPanel",
			Mesh = new QuadMesh { Size = _quadSize },
			Layers = VrSettings.UiLayer
		};
		_camera.AddChild(_panel);
		_panel.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
		_surface = _panel;

		ShaderMaterial material = new ShaderMaterial
		{
			Shader = new Shader { Code = PanelShaderCode },
			RenderPriority = 0
		};
		material.SetShaderParameter("ui_texture", _viewport.GetTexture());
		_panel.MaterialOverride = material;

		GetTree().NodeAdded += OnNodeAdded;
		AdoptExisting(GetTree().Root);

		GD.Print($"[PratfallVR] ui ready at {_size}, quad {_quadSize}");
	}

	public override void _ExitTree()
	{
		GetTree().NodeAdded -= OnNodeAdded;
	}

	private Vector2I ResolveDesignSize()
	{
		Window root = GetTree().Root;
		Vector2I contentScaleSize = root.ContentScaleSize;
		Vector2I windowSize = DisplayServer.WindowGetSize();

		if (contentScaleSize.X > 0 && contentScaleSize.Y > 0)
		{
			return contentScaleSize;
		}
		if (windowSize.X > 0 && windowSize.Y > 0)
		{
			return windowSize;
		}
		return new Vector2I(1920, 1080);
	}

	private void OnNodeAdded(Node node)
	{
		if (IsAdoptable(node))
		{
			Callable.From(() => Adopt(node)).CallDeferred();
			return;
		}

		if (node is ColorRect rect)
		{
			Callable.From(() => SoftenBackdrop(rect)).CallDeferred();
		}
	}

	private void SoftenBackdrop(ColorRect rect)
	{
		if (!GodotObject.IsInstanceValid(rect) || rect.GetViewport() != _viewport)
		{
			return;
		}

		if (rect.Size.X < _size.X * BackdropCoverage || rect.Size.Y < _size.Y * BackdropCoverage)
		{
			return;
		}

		Color modulate = rect.Modulate;
		if (modulate.A <= BackdropAlpha)
		{
			return;
		}

		modulate.A = BackdropAlpha;
		rect.Modulate = modulate;
		GD.Print($"[PratfallVR] softened backdrop '{rect.Name}' {rect.Size}");
	}

	private void SoftenBackdrops(Node node, int depth)
	{
		if (depth > 2)
		{
			return;
		}

		if (node is ColorRect rect)
		{
			SoftenBackdrop(rect);
			return;
		}

		foreach (Node child in node.GetChildren())
		{
			SoftenBackdrops(child, depth + 1);
		}
	}

	private void AdoptExisting(Node node)
	{
		if (IsAdoptable(node))
		{
			Adopt(node);
			return;
		}

		foreach (Node child in node.GetChildren())
		{
			AdoptExisting(child);
		}
	}

	private bool IsAdoptable(Node node)
	{
		if (!GodotObject.IsInstanceValid(node) || IsAncestorOf(node))
		{
			return false;
		}

		if (node.GetViewport() != GetTree().Root)
		{
			return false;
		}

		if (node is CanvasLayer)
		{
			return true;
		}

		if (node is Control)
		{
			return node.GetParent() is Window;
		}

		return false;
	}

	private void Adopt(Node node)
	{
		if (!IsAdoptable(node) || !GodotObject.IsInstanceValid(node.GetParent()))
		{
			return;
		}

		if (node is CanvasLayer layer)
		{
			MirrorLayer(layer);
			return;
		}

		if (node is Control control)
		{
			CanvasLayer host = CreateMirror(null, control.GetParent());
			control.Reparent(host, keepGlobalTransform: false);
			SoftenBackdrops(control, 0);
		}
	}

	private void MirrorLayer(CanvasLayer origin)
	{
		CanvasLayer mirror = CreateMirror(origin, origin.GetParent());

		foreach (Node child in new List<Node>(origin.GetChildren()))
		{
			MoveToMirror(child, mirror);
		}

		origin.ChildEnteredTree += child => Callable.From(() => MoveToMirror(child, mirror)).CallDeferred();
	}

	private CanvasLayer CreateMirror(CanvasLayer origin, Node originParent)
	{
		CanvasLayer mirror = new CanvasLayer
		{
			Name = $"Mirror{_adoptions.Count:D2}_{(origin != null ? origin.Name : "Control")}",
			Layer = origin != null ? origin.Layer : 1
		};
		_viewport.AddChild(mirror);

		_adoptions.Add(new Adoption
		{
			Origin = origin,
			OriginParent = originParent,
			Mirror = mirror
		});

		return mirror;
	}

	private void MoveToMirror(Node child, CanvasLayer mirror)
	{
		if (!GodotObject.IsInstanceValid(child) || !GodotObject.IsInstanceValid(mirror))
		{
			return;
		}

		if (child.GetParent() == mirror || child is not CanvasItem)
		{
			return;
		}

		child.Reparent(mirror, keepGlobalTransform: false);
		SoftenBackdrops(child, 0);
	}

	private void PruneAdoptions()
	{
		for (int i = _adoptions.Count - 1; i >= 0; i--)
		{
			Adoption adoption = _adoptions[i];

			if (!GodotObject.IsInstanceValid(adoption.Mirror))
			{
				_adoptions.RemoveAt(i);
				continue;
			}

			if (adoption.Origin == null)
			{
				if (!GodotObject.IsInstanceValid(adoption.OriginParent))
				{
					adoption.Mirror.QueueFree();
					_adoptions.RemoveAt(i);
				}
				continue;
			}

			if (!GodotObject.IsInstanceValid(adoption.Origin))
			{
				adoption.Mirror.QueueFree();
				_adoptions.RemoveAt(i);
				continue;
			}

			adoption.Mirror.Layer = adoption.Origin.Layer;
			adoption.Mirror.Visible = adoption.Origin.Visible && adoption.Origin.IsInsideTree();
		}
	}

	public override void _Process(double delta)
	{
		ulong profile = VrProfile.Begin();

		if (!GodotObject.IsInstanceValid(_camera) || !GodotObject.IsInstanceValid(_surface))
		{
			return;
		}

		bool menuMode = IsMenuMode();
		if (menuMode != _menuMode || !_initialised)
		{
			_menuMode = menuMode;
			_initialised = true;
			_yawSet = false;

			ApplyAnchoring(menuMode);
		}

		RefreshPlacement();

		if (menuMode)
		{
			UpdatePointer();
		}

		ThrottleViewport(menuMode);
		PruneAdoptions();
		VrProfile.End("vr-ui", profile);
		ReportPerformance();
	}

	private void ThrottleViewport(bool menuMode)
	{
		_frame++;

		if (menuMode)
		{
			if (_viewport.RenderTargetUpdateMode != SubViewport.UpdateMode.Always)
			{
				_viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
			}
			return;
		}

		if (_frame % HudUpdateInterval == 0)
		{
			_viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
		}
	}

	private void ReportPerformance()
	{
		if (--_fpsCountdown > 0)
		{
			return;
		}

		_fpsCountdown = ReportInterval;

		float speed = 0f;
		if (Player.LocalPlayer is RigidBody3D body && GodotObject.IsInstanceValid(body))
		{
			Vector3 velocity = body.LinearVelocity;
			speed = new Vector2(velocity.X, velocity.Z).Length();
		}

		GD.Print($"[PratfallVR] fps {Engine.GetFramesPerSecond()} "
			+ $"focused {DisplayServer.WindowIsFocused()} menu {_menuMode} "
			+ $"process {Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0:F2}ms "
			+ $"physics {Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0:F2}ms "
			+ $"draws {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} "
			+ $"prims {Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)} "
			+ $"speed {speed:F2}");

		if (VrProfile.Enabled)
		{
			GD.Print($"[PratfallVR] profile {VrProfile.Report()}");
		}
	}

	public bool PointerOnPanel { get; private set; }

	public Vector2 PointerPixel { get; private set; }

	public Vector3 PointerHit { get; private set; }

	public static bool IsMenuMode()
	{
		return InputManager.IsCursorVisible || !GodotObject.IsInstanceValid(Player.LocalPlayer);
	}

	private Camera3D FindFlatCamera()
	{
		if (GodotObject.IsInstanceValid(Player.LocalPlayer))
		{
			_flatCamera = null;
			return null;
		}

		if (GodotObject.IsInstanceValid(_flatCamera))
		{
			return _flatCamera;
		}

		if (++_search % SearchInterval != 0)
		{
			return null;
		}

		_flatCamera = FindCamera(GetTree().Root);
		return _flatCamera;
	}

	private Camera3D FindCamera(Node node)
	{
		if (node is Camera3D camera && camera != _camera && camera is not XRCamera3D)
		{
			return camera;
		}

		foreach (Node child in node.GetChildren())
		{
			Camera3D found = FindCamera(child);
			if (found != null)
			{
				return found;
			}
		}

		return null;
	}

	public void RefreshPlacement()
	{
		if (!GodotObject.IsInstanceValid(_camera) || !GodotObject.IsInstanceValid(_surface))
		{
			return;
		}

		if (_menuMode)
		{
			PlaceMenu(MenuDistance);
		}
	}

	private void ApplyAnchoring(bool menuMode)
	{
		if (menuMode)
		{
			_panel.TopLevel = true;
			return;
		}

		_panel.TopLevel = false;
		_panel.Transform = new Transform3D(Basis.Identity, new Vector3(0f, 0f, -HudDistance));
	}

	private void PlaceMenu(float distance)
	{
		Camera3D flat = FindFlatCamera();
		if (GodotObject.IsInstanceValid(flat))
		{
			Basis anchor = flat.GlobalBasis.Orthonormalized();
			_surface.GlobalTransform = new Transform3D(anchor, flat.GlobalPosition - anchor.Z * distance);
			return;
		}

		float headYaw = _camera.GlobalBasis.Orthonormalized().GetEuler(EulerOrder.Yxz).Y;
		if (!_yawSet || Mathf.Abs(Mathf.AngleDifference(_yaw, headYaw)) > Mathf.DegToRad(RecenterDegrees))
		{
			_yaw = headYaw;
			_yawSet = true;
		}

		Basis basis = Basis.FromEuler(new Vector3(0f, _yaw, 0f), EulerOrder.Yxz);
		_surface.GlobalTransform = new Transform3D(basis, _camera.GlobalPosition - basis.Z * distance);
	}

	private void UpdatePointer()
	{
		Vector3 origin = _camera.GlobalPosition;
		Vector3 direction = -_camera.GlobalBasis.Z;
		bool usingHands = false;

		if (GodotObject.IsInstanceValid(_hands) && _hands.TryGetRay(out Vector3 handOrigin, out Vector3 handDirection))
		{
			origin = handOrigin;
			direction = handDirection;
			usingHands = true;
		}

		Vector3 planeNormal = _surface.GlobalBasis.Z;

		float denominator = planeNormal.Dot(direction);
		if (Mathf.Abs(denominator) < 0.0001f)
		{
			MissedPanel();
			return;
		}

		float distance = planeNormal.Dot(_surface.GlobalPosition - origin) / denominator;
		if (distance <= 0f)
		{
			MissedPanel();
			return;
		}

		Vector3 hit = origin + direction * distance;
		Vector3 local = _surface.ToLocal(hit);
		float u = local.X / _quadSize.X + 0.5f;
		float v = 0.5f - local.Y / _quadSize.Y;
		if (u < 0f || u > 1f || v < 0f || v > 1f)
		{
			MissedPanel();
			return;
		}

		if (usingHands)
		{
			if (VrSettings.ShouldShowLine(VrSettings.MenuLine, onTarget: true))
			{
				_hands.SetLine(right: true, hit);
			}
			else
			{
				_hands.HideLine(right: true);
			}

			if (VrSettings.MenuReticle)
			{
				Basis surface = _surface.GlobalBasis.Orthonormalized();
				if (surface.Z.Dot(direction) > 0f)
				{
					surface = surface.Rotated(surface.Y, Mathf.Pi);
				}
				_hands.ShowReticle(hit, surface, distance);
			}
			else
			{
				_hands.HideReticle();
			}
		}

		Vector2 pointer = new Vector2(u * _size.X, v * _size.Y);

		PointerOnPanel = true;
		PointerPixel = pointer;
		PointerHit = hit;

		InputEventMouseMotion motion = new InputEventMouseMotion
		{
			Position = pointer,
			GlobalPosition = pointer,
			Relative = pointer - _lastPointer
		};
		_viewport.PushInput(motion, inLocalCoords: true);
		_lastPointer = pointer;

		bool handPressed = GodotObject.IsInstanceValid(_hands) && _hands.PointerJustPressed;
		bool handReleased = GodotObject.IsInstanceValid(_hands) && _hands.PointerJustReleased;

		if (handPressed || Input.IsActionJustPressed("ui_accept"))
		{
			PushClick(pointer, pressed: true);
		}
		if (handReleased || Input.IsActionJustReleased("ui_accept"))
		{
			PushClick(pointer, pressed: false);
		}
	}

	private void MissedPanel()
	{
		PointerOnPanel = false;

		if (!GodotObject.IsInstanceValid(_hands))
		{
			return;
		}

		_hands.HideReticle();

		if (VrSettings.MenuLine == VrSettings.LinePolicy.Always
			&& _hands.TryGetRay(out Vector3 origin, out Vector3 direction))
		{
			_hands.SetLine(right: true, origin + direction * MenuDistance);
		}
		else
		{
			_hands.HideLine(right: true);
		}
	}

	private void PushClick(Vector2 pointer, bool pressed)
	{
		InputEventMouseButton click = new InputEventMouseButton
		{
			ButtonIndex = MouseButton.Left,
			ButtonMask = MouseButtonMask.Left,
			Pressed = pressed,
			Position = pointer,
			GlobalPosition = pointer
		};
		_viewport.PushInput(click, inLocalCoords: true);
	}
}
