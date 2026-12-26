using System;
using Godot;

public static class ModEntry
{
	private static VrRig _rig;
	private static VrUiInspector _inspector;
	private static VrMenuButton _menuButton;
	private static VrNetSync _netSync;
	private static VrPhotoCamera _photo;
	private static VrPaintBridge _paintBridge;

	public static void ModInit()
	{
		try
		{
			GD.Print($"[PratfallVR] loading against game version {Game.Version.GetVersion()}");
			VrSettings.LoadSettings();
			VrSmokeTest.Run();
			AttachInspector(VrSmokeTest.Active ? "vr" : "flat");

			AttachMenuButton();
			AttachNetSync();

			if (!VrSmokeTest.Active)
			{
				GD.Print("[PratfallVR] no XR session, staying out of the way (flat mode)");
				return;
			}

			AttachPhotoCamera();
			AttachRig();
			AttachPaintBridge();
		}
		catch (Exception e)
		{
			GD.PrintErr($"[PratfallVR] ModInit failed: {e}");
		}
	}

	public static void ModDestroy()
	{
		try
		{
			if (GodotObject.IsInstanceValid(_rig))
			{
				_rig.QueueFree();
			}
			_rig = null;

			if (GodotObject.IsInstanceValid(_inspector))
			{
				_inspector.QueueFree();
			}
			_inspector = null;

			if (GodotObject.IsInstanceValid(_menuButton))
			{
				_menuButton.QueueFree();
			}
			_menuButton = null;

			if (GodotObject.IsInstanceValid(_netSync))
			{
				_netSync.QueueFree();
			}
			_netSync = null;

			if (GodotObject.IsInstanceValid(_photo))
			{
				_photo.QueueFree();
			}
			_photo = null;

			if (GodotObject.IsInstanceValid(_paintBridge))
			{
				_paintBridge.QueueFree();
			}
			_paintBridge = null;

			VrSmokeTest.Shutdown();
			GD.Print("[PratfallVR] unloaded");
		}
		catch (Exception e)
		{
			GD.PrintErr($"[PratfallVR] ModDestroy failed: {e}");
		}
	}

	private static void AttachInspector(string mode)
	{
		if (!GodotObject.IsInstanceValid(Game.RootNode))
		{
			return;
		}

		_inspector = new VrUiInspector { Name = "VrUiInspector" };
		_inspector.Setup(mode);
		Game.RootNode.AddChild(_inspector);
	}

	private static void AttachMenuButton()
	{
		if (!GodotObject.IsInstanceValid(Game.RootNode))
		{
			return;
		}

		_menuButton = new VrMenuButton { Name = "VrMenuButton" };
		Game.RootNode.AddChild(_menuButton);
	}

	private static void AttachNetSync()
	{
		if (!GodotObject.IsInstanceValid(Game.RootNode))
		{
			return;
		}

		_netSync = new VrNetSync { Name = "VrNetSync" };
		Game.RootNode.AddChild(_netSync);
	}

	private static void AttachPhotoCamera()
	{
		if (!GodotObject.IsInstanceValid(Game.RootNode))
		{
			return;
		}

		_photo = new VrPhotoCamera { Name = "VrPhotoCamera" };
		Game.RootNode.AddChild(_photo);
	}

	private static void AttachPaintBridge()
	{
		if (!GodotObject.IsInstanceValid(Game.RootNode))
		{
			return;
		}

		_paintBridge = new VrPaintBridge { Name = VrPaintBridge.NodeName };
		Game.RootNode.AddChild(_paintBridge);
		GD.Print($"[PratfallVR] paint bridge attached as '{_paintBridge.GetPath()}'");
	}

	private static void AttachRig()
	{
		if (!GodotObject.IsInstanceValid(Game.RootNode))
		{
			GD.PrintErr("[PratfallVR] no root node, rig not attached");
			return;
		}

		_rig = new VrRig { Name = "VrRig" };
		Game.RootNode.AddChild(_rig);
	}
}
