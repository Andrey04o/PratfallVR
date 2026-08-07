using System;
using System.Collections.Generic;
using System.Text;
using Godot;

public partial class VrUiInspector : Node
{
	private const Key DumpKey = Key.F9;

	private string _mode = "unknown";
	private bool _held;

	public void Setup(string mode)
	{
		_mode = mode;
	}

	public override void _Ready()
	{
		ProcessPriority = 2000;
		GD.Print($"[PratfallVR] ui inspector ready ({_mode}), press F9 to dump");
	}

	public override void _Process(double delta)
	{
		bool pressed = Input.IsPhysicalKeyPressed(DumpKey);
		if (pressed && !_held)
		{
			Dump();
		}
		_held = pressed;
	}

	private void Dump()
	{
		List<string> entries = new List<string>();
		Collect(GetTree().Root, entries);
		entries.Sort(StringComparer.Ordinal);

		StringBuilder text = new StringBuilder();
		text.AppendLine($"# PratfallVR ui dump mode={_mode} at {Time.GetDatetimeStringFromSystem()}");
		text.AppendLine($"# entries={entries.Count}");
		foreach (string entry in entries)
		{
			text.AppendLine(entry);
		}

		string path = $"user://pratfallvr_ui_{_mode}.log";
		try
		{
			using Godot.FileAccess file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Write);
			if (file == null)
			{
				GD.PrintErr($"[PratfallVR] cannot write {path}: {Godot.FileAccess.GetOpenError()}");
				return;
			}
			file.StoreString(text.ToString());
			GD.Print($"[PratfallVR] wrote {entries.Count} ui entries to {ProjectSettings.GlobalizePath(path)}");
		}
		catch (Exception e)
		{
			GD.PrintErr($"[PratfallVR] ui dump failed: {e}");
		}
	}

	private static void Collect(Node node, List<string> entries)
	{
		if (node is Control control)
		{
			entries.Add(Format("Control", control.GetType().Name, control.Name,
				control.IsVisibleInTree(), control.Modulate.A, control.GetGlobalRect(), control));
		}
		else if (node is Node2D node2d)
		{
			entries.Add(Format("Node2D", node2d.GetType().Name, node2d.Name,
				node2d.IsVisibleInTree(), node2d.Modulate.A,
				new Rect2(node2d.GlobalPosition, Vector2.Zero), node2d));
		}
		else if (node is CanvasLayer layer)
		{
			entries.Add($"CanvasLayer  {layer.GetType().Name,-24} {layer.Name,-30} shown={layer.Visible,-5} order={layer.Layer,-4} owner=-");
		}

		foreach (Node child in node.GetChildren())
		{
			Collect(child, entries);
		}
	}

	private static string Format(string kind, string type, string name, bool visibleInTree, float alpha, Rect2 rect, Node node)
	{
		CanvasLayer layer = FindLayer(node);
		bool layerVisible = layer == null || layer.Visible;

		Rect2 canvas = node.GetViewport() != null ? node.GetViewport().GetVisibleRect() : new Rect2();
		bool onCanvas = rect.Size == Vector2.Zero
			? canvas.HasPoint(rect.Position)
			: canvas.Intersects(rect);

		bool shown = visibleInTree && layerVisible && onCanvas;
		string owner = layer != null ? layer.Name.ToString() : "<root>";

		return $"{kind,-12} {type,-24} {name,-30} shown={shown,-5} inTree={visibleInTree,-5} layerVis={layerVisible,-5} onCanvas={onCanvas,-5} alpha={alpha:F2} pos=({rect.Position.X:F0},{rect.Position.Y:F0}) size=({rect.Size.X:F0},{rect.Size.Y:F0}) canvas=({canvas.Size.X:F0},{canvas.Size.Y:F0}) owner={owner}";
	}

	private static CanvasLayer FindLayer(Node node)
	{
		for (Node current = node.GetParent(); current != null; current = current.GetParent())
		{
			if (current is CanvasLayer layer)
			{
				return layer;
			}
		}
		return null;
	}
}
