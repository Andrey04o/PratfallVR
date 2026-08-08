using System;
using System.Collections.Generic;
using Godot;

public partial class VrMarkers : Node3D
{
	private class Entry
	{
		public HudMarkerComponent Marker;
		public Node3D Root;
		public Label3D Label;
		public int LastDistance = -1;
		public bool LastEnabled;
	}

	private const int DiscoverInterval = 10;
	private const int MaxMarkers = 24;
	private const int MaxLayers = 4;
	private const int Priority = 48;

	private readonly Dictionary<HudMarkerComponent, Entry> _entries = new Dictionary<HudMarkerComponent, Entry>();
	private readonly List<HudMarkerComponent> _stale = new List<HudMarkerComponent>();
	private readonly HashSet<ulong> _rejected = new HashSet<ulong>();

	private Action<HudMarkerComponent> _discover;
	private XRCamera3D _camera;
	private Player _player;
	private int _frame;
	private bool _vanillaStopped;

	public void Setup(XRCamera3D camera)
	{
		_camera = camera;
	}

	public void Bind(Player player)
	{
		_player = player;
	}

	public void Unbind()
	{
		_player = null;
	}

	public override void _Ready()
	{
		ProcessPriority = 1004;
		PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
		_discover = OnMarker;
	}

	public override void _Process(double delta)
	{
		if (!VrSettings.Markers || !GodotObject.IsInstanceValid(_player) || VrUi.IsMenuMode())
		{
			HideAll();
			return;
		}

		ulong profile = VrProfile.Begin();

		StopVanilla();

		if (++_frame % DiscoverInterval == 0 && NodeInstanceRegistry.Instance.IsValid())
		{
			NodeInstanceRegistry.Instance.GetInstances(_discover);
		}

		Place();
		VrProfile.End("markers", profile);
	}

	private void StopVanilla()
	{
		if (_vanillaStopped)
		{
			return;
		}

		HudMarkerUIController controller = HudMarkerUIController.Instance;
		if (!GodotObject.IsInstanceValid(controller))
		{
			return;
		}

		controller.ProcessMode = ProcessModeEnum.Disabled;
		_vanillaStopped = true;
		GD.Print("[PratfallVR] vanilla hud markers disabled, drawing them in world space");
	}

	private void OnMarker(HudMarkerComponent marker)
	{
		if (!GodotObject.IsInstanceValid(marker) || _entries.ContainsKey(marker) || _entries.Count >= MaxMarkers)
		{
			return;
		}

		Control source = marker.Control;
		if (!GodotObject.IsInstanceValid(source))
		{
			Reject(marker, "no control");
			return;
		}

		List<TextureRect> icons = new List<TextureRect>();
		Collect(source, icons);

		if (icons.Count == 0)
		{
			Reject(marker, "no visible icons");
			return;
		}

		Rect2 bounds = new Rect2();
		bool first = true;

		foreach (TextureRect icon in icons)
		{
			Rect2 rect = RectIn(source, icon);
			bounds = first ? rect : bounds.Merge(rect);
			first = false;
		}

		float height = bounds.Size.Y;
		if (height < 1f)
		{
			Reject(marker, "zero size");
			return;
		}

		Vector2 origin = bounds.Position + bounds.Size * 0.5f;

		Node3D root = new Node3D
		{
			Name = "Marker",
			TopLevel = true,
			Visible = false
		};
		root.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
		AddChild(root);

		System.Text.StringBuilder layers = new System.Text.StringBuilder();

		for (int i = 0; i < icons.Count && i < MaxLayers; i++)
		{
			TextureRect icon = icons[i];
			Rect2 rect = RectIn(source, icon);
			Vector2 centre = rect.Position + rect.Size * 0.5f - origin;

			Sprite3D sprite = new Sprite3D
			{
				Name = icon.Name,
				Texture = icon.Texture,
				Billboard = BaseMaterial3D.BillboardModeEnum.Disabled,
				NoDepthTest = true,
				Shaded = false,
				DoubleSided = true,
				RenderPriority = Priority + i,
				Modulate = icon.Modulate * icon.SelfModulate,
				PixelSize = rect.Size.Y / height / Mathf.Max(icon.Texture.GetHeight(), 1),
				Position = new Vector3(centre.X / height, -centre.Y / height, i * 0.001f),
				Layers = VrSettings.UiLayer
			};
			root.AddChild(sprite);

			layers.Append($"{icon.Name}{rect.Size} ");
		}

		Entry entry = new Entry { Marker = marker, Root = root };

		if (marker.ShowDistance)
		{
			entry.Label = new Label3D
			{
				Name = "MarkerDistance",
				Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
				NoDepthTest = true,
				Shaded = false,
				DoubleSided = true,
				RenderPriority = Priority + 1,
				OutlineRenderPriority = Priority,
				FontSize = 96,
				OutlineSize = 24,
				PixelSize = 1f / 96f,
				Position = new Vector3(0f, -0.75f, 0f),
				Layers = VrSettings.UiLayer,
				Visible = false
			};
			root.AddChild(entry.Label);
		}

		_entries[marker] = entry;

		GD.Print($"[PratfallVR] marker '{marker.Name}' {icons.Count} layers [{layers}] "
			+ $"bounds {bounds.Size} distance label {marker.ShowDistance}");
	}

	private void Reject(HudMarkerComponent marker, string reason)
	{
		if (_rejected.Add(marker.GetInstanceId()))
		{
			GD.Print($"[PratfallVR] marker '{marker.Name}' skipped: {reason}");
		}
	}

	private static void Collect(Node node, List<TextureRect> icons)
	{
		if (node is TextureRect rect && rect.Texture != null && rect.Visible)
		{
			icons.Add(rect);
		}

		foreach (Node child in node.GetChildren())
		{
			Collect(child, icons);
		}
	}

	private static Rect2 RectIn(Control root, Control node)
	{
		Vector2 position = Vector2.Zero;

		for (Control current = node; GodotObject.IsInstanceValid(current) && current != root; )
		{
			position += current.Position;
			current = current.GetParent() as Control;
		}

		return new Rect2(position, Extent(node));
	}

	private static Vector2 Extent(Control node)
	{
		if (node.Size.Y > 1f && node.Size.X > 1f)
		{
			return node.Size;
		}

		if (node is TextureRect rect && rect.Texture != null)
		{
			return rect.Texture.GetSize();
		}

		Vector2 minimum = node.GetCombinedMinimumSize();
		return minimum.Y > 1f ? minimum : Vector2.One;
	}

	private void Place()
	{
		if (!GodotObject.IsInstanceValid(_camera))
		{
			return;
		}

		Vector3 eye = _camera.GlobalPosition;
		Basis facing = _camera.GlobalBasis.Orthonormalized();
		_stale.Clear();

		foreach (KeyValuePair<HudMarkerComponent, Entry> pair in _entries)
		{
			Entry entry = pair.Value;

			if (!GodotObject.IsInstanceValid(entry.Marker) || !GodotObject.IsInstanceValid(entry.Root))
			{
				_stale.Add(pair.Key);
				continue;
			}

			if (entry.Marker.Enabled != entry.LastEnabled)
			{
				entry.LastEnabled = entry.Marker.Enabled;
				GD.Print($"[PratfallVR] marker '{entry.Marker.Name}' enabled {entry.LastEnabled} "
					+ $"at {_player.GlobalPosition.DistanceTo(entry.Marker.GlobalPosition):F1} m");
			}

			if (!ShouldShow(entry.Marker))
			{
				entry.Root.Visible = false;
				continue;
			}

			Vector3 position = entry.Marker.GlobalPosition;
			float distance = eye.DistanceTo(position);
			float scale = AngularSize(distance);

			entry.Root.GlobalTransform = new Transform3D(facing.Scaled(Vector3.One * scale), position);
			entry.Root.Visible = true;

			UpdateLabel(entry, position);
		}

		foreach (HudMarkerComponent marker in _stale)
		{
			Free(_entries[marker]);
			_entries.Remove(marker);
		}
	}

	private void UpdateLabel(Entry entry, Vector3 position)
	{
		if (!GodotObject.IsInstanceValid(entry.Label))
		{
			return;
		}

		float distance = _player.GlobalPosition.DistanceTo(position);
		if (distance > entry.Marker.MinDistanceToShowLabel)
		{
			entry.Label.Visible = false;
			return;
		}

		entry.Label.Visible = true;

		int units = Helper.ConvertMetersToUserUnits(distance);
		if (units == entry.LastDistance)
		{
			return;
		}

		entry.LastDistance = units;
		entry.Label.Text = SettingsManager.Current.General.UseMetricUnits ? $"{units}m" : $"{units}ft";
	}

	private static float AngularSize(float distance)
	{
		return 2f * Mathf.Max(distance, VrSettings.MarkerNear)
			* Mathf.Tan(Mathf.DegToRad(VrSettings.MarkerAngle) * 0.5f);
	}

	private bool ShouldShow(HudMarkerComponent marker)
	{
		if (!marker.Enabled || !GodotObject.IsInstanceValid(_player))
		{
			return false;
		}

		float distance = _player.GlobalPosition.DistanceTo(marker.GlobalPosition);

		if (marker.MaxDistance > 0f && distance > marker.MaxDistance)
		{
			return false;
		}

		return !(marker.MinDistance > 0f && distance < marker.MinDistance);
	}

	private void HideAll()
	{
		foreach (Entry entry in _entries.Values)
		{
			if (GodotObject.IsInstanceValid(entry.Root))
			{
				entry.Root.Visible = false;
			}
		}
	}

	private static void Free(Entry entry)
	{
		if (GodotObject.IsInstanceValid(entry.Root))
		{
			entry.Root.QueueFree();
		}
	}

	public override void _ExitTree()
	{
		foreach (Entry entry in _entries.Values)
		{
			Free(entry);
		}
		_entries.Clear();
	}
}
