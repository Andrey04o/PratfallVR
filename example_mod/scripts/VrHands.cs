using System.Collections.Generic;
using Godot;

public partial class VrHands : Node3D
{
	private static readonly StringName[] ClickButtons =
	{
		"trigger_click",
		"select_button",
		"ax_button"
	};

	private const float LaserRadius = 0.003f;
	private const float DefaultLaserLength = 3f;
	private const float ReticleAngularScale = 0.03f;
	private const float ReticlePadding = 0.01f;
	private const int LaserPriority = 32;
	private const int ReticlePriority = 64;

	private XRController3D _leftGrip;
	private XRController3D _rightGrip;
	private XRController3D _rightAim;
	private MeshInstance3D _laser;
	private Sprite3D _reticle;

	private readonly HashSet<string> _seenButtons = new HashSet<string>();
	private bool _held;
	private bool _justPressed;
	private bool _justReleased;

	public bool PointerJustPressed => _justPressed;

	public bool PointerJustReleased => _justReleased;

	public XRController3D Left => _leftGrip;

	public XRController3D Right => _rightGrip;

	public XRController3D RightAim => _rightAim;

	public override void _Ready()
	{
		ProcessPriority = 999;

		_leftGrip = CreateController("LeftGrip", "left_hand", "default", withModel: true);
		_rightGrip = CreateController("RightGrip", "right_hand", "default", withModel: true);
		_rightAim = CreateController("RightAim", "right_hand", "aim", withModel: false);

		CreateLaser();
		CreateReticle();
		HidePointer();
	}

	private XRController3D CreateController(string name, string tracker, string pose, bool withModel)
	{
		XRController3D controller = new XRController3D
		{
			Name = name,
			Tracker = tracker,
			Pose = pose
		};
		AddChild(controller);

		if (withModel)
		{
			Node3D model = VrAssets.LoadModel("controller.glb");
			if (model != null)
			{
				controller.AddChild(model);
			}
		}

		controller.ButtonPressed += buttonName => LogButton(buttonName);
		return controller;
	}

	private void CreateLaser()
	{
		_laser = new MeshInstance3D
		{
			Name = "Laser",
			Mesh = new CylinderMesh
			{
				TopRadius = LaserRadius,
				BottomRadius = LaserRadius,
				Height = 1f,
				RadialSegments = 6,
				Rings = 0
			},
			MaterialOverride = new StandardMaterial3D
			{
				AlbedoColor = new Color(0.4f, 0.8f, 1f, 0.7f),
				ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
				Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
				NoDepthTest = true,
				RenderPriority = LaserPriority
			},
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
		};
		_rightAim.AddChild(_laser);
		_laser.RotateX(-Mathf.Pi / 2f);
		SetLaserLength(DefaultLaserLength);
	}

	private void CreateReticle()
	{
		Texture2D texture = VrAssets.LoadTexture("reticle.png");
		_reticle = new Sprite3D
		{
			Name = "Reticle",
			Texture = texture,
			Billboard = BaseMaterial3D.BillboardModeEnum.Disabled,
			NoDepthTest = true,
			Shaded = false,
			RenderPriority = ReticlePriority,
			TopLevel = true
		};

		int height = texture != null ? texture.GetHeight() : 0;
		_reticle.PixelSize = 1f / Mathf.Max(height, 1);

		AddChild(_reticle);
	}

	public override void _Process(double delta)
	{
		bool held = IsClickHeld();
		_justPressed = held && !_held;
		_justReleased = !held && _held;
		_held = held;
	}

	private bool IsClickHeld()
	{
		if (!GodotObject.IsInstanceValid(_rightAim) || !_rightAim.GetHasTrackingData())
		{
			return false;
		}

		foreach (StringName button in ClickButtons)
		{
			if (_rightAim.IsButtonPressed(button))
			{
				return true;
			}
		}

		return _rightAim.GetFloat("trigger") > 0.7f;
	}

	public bool TryGetRay(out Vector3 origin, out Vector3 direction)
	{
		origin = Vector3.Zero;
		direction = Vector3.Forward;

		if (!GodotObject.IsInstanceValid(_rightAim) || !_rightAim.GetHasTrackingData())
		{
			return false;
		}

		origin = _rightAim.GlobalPosition;
		direction = -_rightAim.GlobalBasis.Z;
		return true;
	}

	public void HidePointer()
	{
		_laser.Visible = false;
		_reticle.Visible = false;
	}

	public void ShowHit(Vector3 position, Basis surface, float distance)
	{
		SetLaserLength(distance);
		_laser.Visible = true;

		Basis oriented = surface.Orthonormalized();
		float scale = ReticleAngularScale * distance;
		_reticle.GlobalTransform = new Transform3D(
			oriented.Scaled(Vector3.One * scale),
			position + oriented.Z * ReticlePadding);
		_reticle.Visible = true;
	}

	public void ShowNoHit(float length = DefaultLaserLength)
	{
		SetLaserLength(length);
		_laser.Visible = true;
		_reticle.Visible = false;
	}

	private void SetLaserLength(float length)
	{
		_laser.Scale = new Vector3(1f, length, 1f);
		_laser.Position = new Vector3(0f, 0f, -length / 2f);
	}

	private void LogButton(string buttonName)
	{
		if (_seenButtons.Add(buttonName))
		{
			GD.Print($"[PratfallVR] controller button '{buttonName}'");
		}
	}
}
