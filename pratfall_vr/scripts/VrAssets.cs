using System.IO;
using System.Reflection;
using Godot;

public static class VrAssets
{
	private static string _root;

	private static string Root
	{
		get
		{
			if (_root == null)
			{
				string location = Assembly.GetExecutingAssembly().Location;
				string directory = string.IsNullOrEmpty(location) ? "." : Path.GetDirectoryName(location);
				_root = Path.Combine(directory, "assets");
			}
			return _root;
		}
	}

	public static Texture2D LoadTexture(string fileName)
	{
		string path = Path.Combine(Root, fileName);
		if (!File.Exists(path))
		{
			GD.PrintErr($"[PratfallVR] missing asset {path}");
			return null;
		}

		Image image = Image.LoadFromFile(path);
		if (image == null)
		{
			GD.PrintErr($"[PratfallVR] could not decode {path}");
			return null;
		}

		return ImageTexture.CreateFromImage(image);
	}

	public static Node3D LoadModel(string fileName)
	{
		string path = Path.Combine(Root, fileName);
		if (!File.Exists(path))
		{
			GD.PrintErr($"[PratfallVR] missing asset {path}");
			return null;
		}

		GltfDocument document = new GltfDocument();
		GltfState state = new GltfState();
		Error error = document.AppendFromFile(path, state);
		if (error != Error.Ok)
		{
			GD.PrintErr($"[PratfallVR] could not load {path}: {error}");
			return null;
		}

		return document.GenerateScene(state) as Node3D;
	}
}
