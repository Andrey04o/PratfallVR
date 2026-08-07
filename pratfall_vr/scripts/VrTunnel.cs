using Godot;

public partial class VrTunnel : MeshInstance3D
{
	private const float Distance = 0.5f;
	private const float Span = 3f;
	private const int Priority = 96;

	private const float ClearRadius = 0.35f;
	private const float DarkRadius = 0.70f;
	private const float MaxClose = 7f;

	private const string ShaderCode = @"
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, depth_test_disabled, blend_mix;

uniform float tiling = 1.0;
uniform float clear_radius = 0.35;
uniform float dark_radius = 0.70;

void fragment() {
	float r = length(UV - vec2(0.5)) * 2.0 * tiling;
	ALBEDO = vec3(0.0);
	ALPHA = smoothstep(clear_radius, dark_radius, r);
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
		_material.SetShaderParameter("clear_radius", ClearRadius);
		_material.SetShaderParameter("dark_radius", DarkRadius);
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
			float maxTiling = Mathf.Lerp(1f, MaxClose, Mathf.Clamp(VrSettings.TunnelingStrength, 0f, 1f));
			_material.SetShaderParameter("tiling", Mathf.Lerp(1f, maxTiling, _current));
		}
	}
}
