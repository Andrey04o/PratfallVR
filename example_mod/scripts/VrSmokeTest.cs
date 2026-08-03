using System;
using System.Text;
using Godot;

public static class VrSmokeTest
{
	private const string LogPath = "user://pratfallvr_smoketest.log";

	private static readonly StringBuilder Report = new StringBuilder();

	private static XRInterface _interface;
	private static Viewport _viewport;
	private static bool _didInitialize;
	private static bool _didSetUseXr;
	private static bool _didChangeVSync;
	private static DisplayServer.VSyncMode _previousVSync;

	public static bool Active { get; private set; }

	public static void Run()
	{
		Report.Clear();
		Line($"--- PratfallVR smoke test {Time.GetDatetimeStringFromSystem()} ---");
		try
		{
			Probe();
		}
		catch (Exception e)
		{
			Line($"EXCEPTION: {e}");
			Line("RESULT: FAIL - threw before reaching a verdict");
		}
		Flush();
	}

	private static void Probe()
	{
		Line($"engine args: {string.Join(" ", System.Environment.GetCommandLineArgs())}");
		Line($"xr/openxr/enabled: {ProjectSettings.GetSetting("xr/openxr/enabled", false)}");
		Line($"renderer: {RenderingServer.GetCurrentRenderingMethod()} / {RenderingServer.GetCurrentRenderingDriverName()}");

		Godot.Collections.Array<Godot.Collections.Dictionary> interfaces = XRServer.GetInterfaces();
		Line($"XRServer reports {interfaces.Count} interface(s):");
		foreach (Godot.Collections.Dictionary entry in interfaces)
		{
			Line($"  {entry}");
		}

		_interface = XRServer.FindInterface("OpenXR");
		if (_interface == null)
		{
			Line("RESULT: FAIL - no OpenXR interface registered.");
			Line("        The engine did not create the OpenXR singleton at startup.");
			Line("        Launch with --xr-mode on, or the module is unavailable this run.");
			return;
		}

		bool alreadyUp = _interface.IsInitialized();
		Line($"OpenXR interface found, already initialized: {alreadyUp}");

		if (!alreadyUp)
		{
			_didInitialize = _interface.Initialize();
			Line($"Initialize() returned {_didInitialize}");
			if (!_didInitialize)
			{
				Line("RESULT: FAIL - interface exists but refused to start a session.");
				Line("        Check that a runtime is active and the headset is connected.");
				return;
			}
		}

		XRInterface primary = XRServer.PrimaryInterface;
		Line($"primary interface: {(primary == null ? "<none>" : primary.GetName().ToString())}");
		Line($"render target size: {_interface.GetRenderTargetSize()}");
		Line($"tracking status: {_interface.GetTrackingStatus()}");

		if (_interface is OpenXRInterface openXr)
		{
			Line($"display refresh rate: {openXr.DisplayRefreshRate}");
			Line($"render target size multiplier: {openXr.RenderTargetSizeMultiplier}");
		}

		if (!GodotObject.IsInstanceValid(Game.RootNode))
		{
			Line("RESULT: PARTIAL - XR session is up but Game.RootNode is gone; viewport not switched.");
			return;
		}

		_viewport = Game.RootNode.GetViewport();
		if (_viewport == null)
		{
			Line("RESULT: PARTIAL - XR session is up but no viewport was reachable.");
			return;
		}

		_previousVSync = DisplayServer.WindowGetVsyncMode();
		DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
		_didChangeVSync = true;

		_viewport.UseXR = true;
		_didSetUseXr = true;
		Active = true;

		Line($"viewport '{_viewport.GetPath()}' UseXR = true");
		Line("RESULT: OK - XR session running and the viewport is rendering to the headset.");
	}

	public static void Shutdown()
	{
		try
		{
			if (_didSetUseXr && GodotObject.IsInstanceValid(_viewport))
			{
				_viewport.UseXR = false;
			}
			if (_didChangeVSync)
			{
				DisplayServer.WindowSetVsyncMode(_previousVSync);
			}
			if (_didInitialize && _interface != null)
			{
				_interface.Uninitialize();
			}
		}
		catch (Exception e)
		{
			GD.PrintErr($"[PratfallVR] shutdown failed: {e}");
		}

		Active = false;
		_viewport = null;
		_interface = null;
		_didInitialize = false;
		_didSetUseXr = false;
		_didChangeVSync = false;
	}

	private static void Line(string text)
	{
		Report.AppendLine(text);
		GD.Print($"[PratfallVR] {text}");
	}

	private static void Flush()
	{
		try
		{
			using Godot.FileAccess file = Godot.FileAccess.Open(LogPath, Godot.FileAccess.ModeFlags.Write);
			if (file == null)
			{
				GD.PrintErr($"[PratfallVR] could not open {LogPath}: {Godot.FileAccess.GetOpenError()}");
				return;
			}
			file.StoreString(Report.ToString());
			GD.Print($"[PratfallVR] report written to {ProjectSettings.GlobalizePath(LogPath)}");
		}
		catch (Exception e)
		{
			GD.PrintErr($"[PratfallVR] could not write report: {e}");
		}
	}
}
