using Godot;

public partial class VrTunnel : MeshInstance3D
{
	private const float Distance = 0.5f;
	private const float Span = 3f;
	private const int Priority = 96;

	private const string ShaderCode = @"
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, depth_test_disabled, blend_mix;

uniform float amount = 0.0;

void fragment() {
	float r = length(UV - vec2(0.5)) * 2.0;
	float clear = mix(1.6, 0.15, amount);
	ALBEDO = vec3(0.0);
	ALPHA = smoothstep(clear, clear + 0.35, r);
}
";

	private ShaderMaterial _material;
	private float _current;
	private float _hold;

	public override void _Ready()
	{
		Name = "VrTunnel";
		Mesh = new QuadMesh { Size = new Vector2(Span, Span) };
		Position = new Vector3(0f, 0f, -Distance);
		Layers = VrSettings.UiLayer;
		CastShadow = ShadowCastingSetting.Off;
		PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
		Visible = false;

		_material = new ShaderMaterial
		{
			Shader = new Shader { Code = ShaderCode },
			RenderPriority = Priority
		};
		MaterialOverride = _material;
	}

	public void Drive(float delta, bool closing)
	{
		float target = VrSettings.Tunneling && closing ? 1f : 0f;

		if (target >= _current)
		{
			_hold = 0f;
			_current = Mathf.MoveToward(_current, target, delta / Mathf.Max(VrSettings.TunnelingFadeIn, 0.01f));
		}
		else
		{
			_hold += delta;
			if (_hold >= VrSettings.TunnelingHold)
			{
				_current = Mathf.MoveToward(_current, target, delta / Mathf.Max(VrSettings.TunnelingFadeOut, 0.01f));
			}
		}

		bool visible = _current > 0.002f;
		if (Visible != visible)
		{
			Visible = visible;
		}

		if (visible)
		{
			_material.SetShaderParameter("amount", _current * Mathf.Clamp(VrSettings.TunnelingStrength, 0f, 1f));
		}
	}
}
