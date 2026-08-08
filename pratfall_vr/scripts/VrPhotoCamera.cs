using Godot;

public partial class VrPhotoCamera : Node
{
	private int _stripped;

	public override void _Ready()
	{
		GetTree().NodeAdded += OnNodeAdded;
		Sweep(GetTree().Root);
		GD.Print($"[PratfallVR] photo cameras cleared of the VR layer: {_stripped}");
	}

	public override void _ExitTree()
	{
		if (GodotObject.IsInstanceValid(GetTree()))
		{
			GetTree().NodeAdded -= OnNodeAdded;
		}
	}

	private void OnNodeAdded(Node node)
	{
		if (node is ScreenshotComponent shot)
		{
			Callable.From(() => Strip(shot)).CallDeferred();
		}
	}

	private void Sweep(Node node)
	{
		if (node is ScreenshotComponent shot)
		{
			Strip(shot);
			return;
		}

		foreach (Node child in node.GetChildren())
		{
			Sweep(child);
		}
	}

	private void Strip(ScreenshotComponent shot)
	{
		if (!GodotObject.IsInstanceValid(shot) || !GodotObject.IsInstanceValid(shot.Camera))
		{
			return;
		}

		uint mask = shot.Camera.CullMask;
		if ((mask & VrSettings.UiLayer) == 0)
		{
			return;
		}

		shot.Camera.CullMask = mask & ~VrSettings.UiLayer;
		_stripped++;
		GD.Print($"[PratfallVR] photo camera '{shot.Camera.Name}' cull mask {mask} -> {shot.Camera.CullMask}");
	}
}
