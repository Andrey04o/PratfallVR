using System;
using System.Linq;
using System.Reflection;
using Godot;

public static class VrModConfig
{
	private const string ApiTypeName = "UniversalModConfig.UniversalConfigApi";
	private const string ModId = "andrey04o.pratfall-vr";

	private static Type _api;

	public static bool Available => Find() != null;

	public static bool Open()
	{
		Type api = Find();
		if (api == null)
		{
			return false;
		}

		try
		{
			MethodInfo method = api.GetMethod(
				"Open",
				BindingFlags.Public | BindingFlags.Static,
				binder: null,
				new[] { typeof(string) },
				modifiers: null);

			return method?.Invoke(null, new object[] { ModId }) is true;
		}
		catch (Exception e)
		{
			GD.PrintErr($"[PratfallVR] could not open the mod config menu: {e.Message}");
			_api = null;
			return false;
		}
	}

	private static Type Find()
	{
		if (_api != null)
		{
			return _api;
		}

		_api = AppDomain.CurrentDomain.GetAssemblies()
			.Select(assembly => assembly.GetType(ApiTypeName, throwOnError: false, ignoreCase: false))
			.FirstOrDefault(type => type != null);

		return _api;
	}
}
