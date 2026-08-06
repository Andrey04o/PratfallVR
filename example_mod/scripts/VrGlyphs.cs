using Godot;
using Godot.Collections;

public partial class VrGlyphs : Node
{
	private const int Interval = 60;

	private Texture2D _gripLeft;
	private Texture2D _gripRight;
	private Texture2D _triggerLeft;
	private Texture2D _triggerRight;

	private int _frame;
	private bool _applied;

	public override void _Ready()
	{
		ProcessPriority = 1010;

		_gripLeft = VrAssets.LoadTexture("quest_grip_left.png");
		_gripRight = VrAssets.LoadTexture("quest_grip_right.png");
		_triggerLeft = VrAssets.LoadTexture("quest_trigger_left.png");
		_triggerRight = VrAssets.LoadTexture("quest_trigger_right.png");
	}

	public override void _Process(double delta)
	{
		if (_applied || !VrSettings.VrGlyphs || ++_frame % Interval != 0)
		{
			return;
		}

		InputButtonMappingManager manager = InputButtonMappingManager.Instance;
		if (!GodotObject.IsInstanceValid(manager) || manager.InputSourceButtonMappings == null)
		{
			return;
		}

		int replaced = 0;
		foreach (InputSourceButtonMapping mapping in manager.InputSourceButtonMappings.Values)
		{
			replaced += Apply(mapping);
		}

		if (replaced > 0)
		{
			_applied = true;
			GD.Print($"[PratfallVR] replaced {replaced} button glyphs with quest icons");
			Refresh();
		}
	}

	private int Apply(InputSourceButtonMapping mapping)
	{
		if (mapping?.Entries == null)
		{
			return 0;
		}

		int replaced = 0;
		foreach (InputSourceButtonMappingEntry entry in mapping.Entries)
		{
			Texture2D glyph = GlyphFor(entry?.InputEvent);
			if (glyph == null)
			{
				continue;
			}

			entry.Icon = glyph;
			replaced++;
		}

		return replaced;
	}

	private Texture2D GlyphFor(InputEvent inputEvent)
	{
		if (inputEvent is InputEventJoypadMotion motion)
		{
			return motion.Axis switch
			{
				JoyAxis.TriggerLeft => _triggerLeft,
				JoyAxis.TriggerRight => _triggerRight,
				_ => null
			};
		}

		if (inputEvent is InputEventJoypadButton button)
		{
			return button.ButtonIndex switch
			{
				JoyButton.X => _gripRight,
				JoyButton.LeftShoulder => _gripLeft,
				JoyButton.RightShoulder => _gripRight,
				_ => null
			};
		}

		return null;
	}

	private static void Refresh()
	{
		Array<Node> prompts = Engine.GetMainLoop() is SceneTree tree
			? tree.Root.FindChildren("*", nameof(ButtonPromptControl), recursive: true, owned: false)
			: new Array<Node>();

		foreach (Node node in prompts)
		{
			if (node is ButtonPromptControl prompt)
			{
				prompt.UpdateWithActionName(prompt.ActionName, prompt.Description);
			}
		}
	}
}
