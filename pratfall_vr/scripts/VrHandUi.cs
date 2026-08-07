using System.Collections.Generic;
using Godot;

public partial class VrHandUi : Node3D
{
	private class Entry
	{
		public string Name;
		public System.Func<PlayerHudController, Control> Resolve;
		public System.Action<Control> Configure;
		public Vector2 Position;
		public Control Node;
	}

	private const float PixelsPerMetre = 4200f;

	private Vector2I _size;
	private Vector2 _quadSize;
	private Vector3 _offset;
	private Vector3 _euler;
	private SubViewport _viewport;
	private Control _root;
	private MeshInstance3D _panel;
	private XRCamera3D _camera;
	private Control _hudRoot;
	private bool _adopted;
	private int _frame;

	private readonly List<Entry> _entries = new List<Entry>();

	public void Setup(XRCamera3D camera, Vector2I size, Vector3 offset, Vector3 eulerDegrees)
	{
		_camera = camera;
		_size = size;
		_offset = offset;
		_euler = eulerDegrees;
	}

	public void Add(string name, Vector2 position)
	{
		_entries.Add(new Entry { Name = name, Position = position });
	}

	public void Add(System.Func<PlayerHudController, Control> resolve, Vector2 position, System.Action<Control> configure = null)
	{
		_entries.Add(new Entry { Resolve = resolve, Position = position, Configure = configure });
	}

	private Control Find(PlayerHudController hud, Entry entry)
	{
		if (entry.Resolve != null)
		{
			return entry.Resolve(hud);
		}
		return hud.RootControl.FindChild(entry.Name, recursive: true, owned: false) as Control;
	}

	public override void _Ready()
	{
		ProcessPriority = 1003;
		PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;

		_viewport = new SubViewport
		{
			Name = "HandUiViewport",
			Size = _size,
			TransparentBg = true,
			RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
			HandleInputLocally = false
		};
		AddChild(_viewport);

		_root = new Control
		{
			Name = "HandUiRoot",
			Size = _size,
			ClipContents = true,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		_viewport.AddChild(_root);

		_quadSize = new Vector2(_size.X / PixelsPerMetre, _size.Y / PixelsPerMetre);

		_panel = new MeshInstance3D
		{
			Name = "HandUiPanel",
			Mesh = new QuadMesh { Size = _quadSize },
			Transform = new Transform3D(
				Basis.FromEuler(new Vector3(Mathf.DegToRad(_euler.X), Mathf.DegToRad(_euler.Y), Mathf.DegToRad(_euler.Z)), EulerOrder.Yxz),
				_offset),
			Layers = VrSettings.UiLayer,
			Visible = false
		};
		AddChild(_panel);

		ShaderMaterial material = new ShaderMaterial
		{
			Shader = new Shader { Code = VrUi.PanelShaderCode }
		};
		material.SetShaderParameter("ui_texture", _viewport.GetTexture());
		_panel.MaterialOverride = material;
	}

	public override void _Process(double delta)
	{
		ulong profile = VrProfile.Begin();

		if (_adopted && !GodotObject.IsInstanceValid(_hudRoot))
		{
			Release();
		}

		if (!_adopted)
		{
			TryAdopt();
		}

		UpdatePanel();
		Throttle();

		VrProfile.End(_adopted ? Name : $"{Name}(adopting)", profile);
	}

	private void Throttle()
	{
		if (!GodotObject.IsInstanceValid(_viewport) || !GodotObject.IsInstanceValid(_panel))
		{
			return;
		}

		if (!_panel.Visible)
		{
			if (_viewport.RenderTargetUpdateMode != SubViewport.UpdateMode.Disabled)
			{
				_viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
			}
			return;
		}

		int interval = Mathf.Max(VrSettings.HandUiInterval, 1);

		if (interval <= 1)
		{
			if (_viewport.RenderTargetUpdateMode != SubViewport.UpdateMode.Always)
			{
				_viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
			}
			return;
		}

		if (++_frame % interval == 0)
		{
			_viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
		}
	}

	public bool Enabled { get; set; } = true;

	private void TryAdopt()
	{
		PlayerHudController hud = PlayerHudController.Instance;
		if (!GodotObject.IsInstanceValid(hud) || !GodotObject.IsInstanceValid(hud.RootControl))
		{
			return;
		}

		foreach (Entry entry in _entries)
		{
			if (!GodotObject.IsInstanceValid(Find(hud, entry)))
			{
				return;
			}
		}

		_hudRoot = hud.RootControl;

		foreach (Entry entry in _entries)
		{
			Control node = Find(hud, entry);
			Vector2 size = node.Size;

			node.Reparent(_root, keepGlobalTransform: false);
			node.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
			node.Position = entry.Position;

			if (size.X > 1f && size.Y > 1f)
			{
				node.Size = size;
			}

			entry.Configure?.Invoke(node);

			entry.Node = node;
		}

		_adopted = true;
		Generation++;
		GD.Print($"[PratfallVR] {Name} adopted {_entries.Count} hud elements (generation {Generation})");
	}

	private void Release()
	{
		foreach (Entry entry in _entries)
		{
			if (GodotObject.IsInstanceValid(entry.Node))
			{
				entry.Node.QueueFree();
			}
			entry.Node = null;
		}

		_hudRoot = null;
		_adopted = false;
	}

	private void UpdatePanel()
	{
		if (!GodotObject.IsInstanceValid(_panel))
		{
			return;
		}

		if (!Enabled || !_adopted || !GodotObject.IsInstanceValid(_camera) || IsHudHidden())
		{
			_panel.Visible = false;
			return;
		}

		if (Billboard)
		{
			PlaceBillboard();
			return;
		}

		Vector3 toCamera = _camera.GlobalPosition - _panel.GlobalPosition;
		_panel.Visible = _panel.GlobalBasis.Z.Dot(toCamera) > 0f;
	}

	public bool Billboard { get; set; }

	private void PlaceBillboard()
	{
		if (GetParent() is not Node3D hand)
		{
			return;
		}

		Vector3 position = hand.GlobalPosition
			+ Vector3.Up * VrSettings.PromptUp
			+ -hand.GlobalBasis.Z * VrSettings.PromptForward;

		Vector3 direction = position - _camera.GlobalPosition;
		if (direction.LengthSquared() < 0.0001f)
		{
			direction = -_camera.GlobalBasis.Z;
		}

		_panel.GlobalPosition = position;
		_panel.GlobalBasis = Basis.LookingAt(direction.Normalized(), Vector3.Up);
		_panel.Visible = true;
	}

	public void DumpContents()
	{
		foreach (Entry entry in _entries)
		{
			Control node = entry.Node;
			if (!GodotObject.IsInstanceValid(node))
			{
				GD.Print($"[PratfallVR] {Name}: entry '{entry.Name}' not adopted");
				continue;
			}

			GD.Print($"[PratfallVR] {Name}: '{node.Name}' pos={node.Position} size={node.Size} "
				+ $"visible={node.Visible} inTree={node.IsVisibleInTree()} children={node.GetChildCount()} "
				+ $"panel={_size}");
		}
	}

	public int Generation { get; private set; }

	public bool IsShown => GodotObject.IsInstanceValid(_panel) && _panel.Visible;

	public Control Surface => _root;

	public void SetPlacement(Vector3 offset, Vector3 eulerDegrees)
	{
		_offset = offset;
		_euler = eulerDegrees;
		ApplyPlacement();
	}

	private void ApplyPlacement()
	{
		if (!GodotObject.IsInstanceValid(_panel))
		{
			return;
		}

		_panel.Transform = new Transform3D(
			Basis.FromEuler(
				new Vector3(Mathf.DegToRad(_euler.X), Mathf.DegToRad(_euler.Y), Mathf.DegToRad(_euler.Z)),
				EulerOrder.Yxz),
			_offset);
	}

	public bool TryProject(Vector3 origin, Vector3 direction, out Vector2 pixel, out Vector3 hit)
	{
		pixel = Vector2.Zero;
		hit = Vector3.Zero;

		if (!IsShown)
		{
			return false;
		}

		Vector3 normal = _panel.GlobalBasis.Z;
		float denominator = normal.Dot(direction);
		if (Mathf.Abs(denominator) < 0.0001f)
		{
			return false;
		}

		float distance = normal.Dot(_panel.GlobalPosition - origin) / denominator;
		if (distance <= 0f)
		{
			return false;
		}

		hit = origin + direction * distance;
		Vector3 local = _panel.ToLocal(hit);

		float u = local.X / _quadSize.X + 0.5f;
		float v = 0.5f - local.Y / _quadSize.Y;
		if (u < 0f || u > 1f || v < 0f || v > 1f)
		{
			return false;
		}

		pixel = new Vector2(u * _size.X, v * _size.Y);
		return true;
	}

	private bool IsHudHidden()
	{
		if (!_hudRoot.IsVisibleInTree())
		{
			return true;
		}

		for (Node current = _hudRoot.GetParent(); current != null; current = current.GetParent())
		{
			if (current is CanvasLayer layer)
			{
				return !layer.Visible;
			}
		}

		return false;
	}
}
