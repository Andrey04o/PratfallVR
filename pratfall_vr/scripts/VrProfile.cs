using System.Collections.Generic;
using System.Text;
using Godot;

public static class VrProfile
{
	private static readonly Dictionary<string, ulong> Totals = new Dictionary<string, ulong>();
	private static int _frames;

	public static readonly bool Enabled =
		System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--vr-profile") >= 0;

	public static ulong Begin()
	{
		return Enabled ? Time.GetTicksUsec() : 0uL;
	}

	public static void End(string id, ulong start)
	{
		if (!Enabled || start == 0uL)
		{
			return;
		}

		ulong elapsed = Time.GetTicksUsec() - start;
		Totals[id] = Totals.TryGetValue(id, out ulong total) ? total + elapsed : elapsed;
	}

	public static void Frame()
	{
		_frames++;
	}

	public static string Report()
	{
		if (_frames <= 0 || Totals.Count == 0)
		{
			return "no samples";
		}

		List<KeyValuePair<string, ulong>> ordered = new List<KeyValuePair<string, ulong>>(Totals);
		ordered.Sort((a, b) => b.Value.CompareTo(a.Value));

		StringBuilder text = new StringBuilder();
		double totalMs = 0.0;

		foreach (KeyValuePair<string, ulong> entry in ordered)
		{
			double ms = entry.Value / 1000.0 / _frames;
			totalMs += ms;
			text.Append($"{entry.Key} {ms:F3} ");
		}

		text.Append($"| mod total {totalMs:F3}ms/frame over {_frames} frames");

		Totals.Clear();
		_frames = 0;
		return text.ToString();
	}
}
