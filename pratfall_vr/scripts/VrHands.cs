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

	private static readonly StringName TriggerValue = "trigger";

	private const float LaserRadius = 0.003f;
	private const float TriggerThreshold = 0.7f;
	private const float ReticleAngularScale = 0.03f;
	private const float ReticlePadding = 0.01f;
	private const int LaserPriority = 32;
	private const int ReticlePriority = 64;

	private XRController3D _leftGrip;
	private XRController3D _rightGrip;
	private XRController3D _leftAim;
	private XRController3D _rightAim;
	private MeshInstance3D _leftLaser;
	private MeshInstance3D _rightLaser;
	private Sprite3D _reticle;
	private Sprite3D _aimReticle;

	private readonly List<Node3D> _models = new List<Node3D>();
	private readonly HashSet<string> _seenButtons = new HashSet<string>();

	public void SetModelsVisible(bool visible)
	{
		foreach (Node3D model in _models)
		{
			if (GodotObject.IsInstanceValid(model))
			{
				model.Visible = visible;
			}
		}
	}
	private bool _rightHeld;
	private bool _leftHeld;
	private bool _rightJustPressed;
	private bool _rightJustReleased;
	private bool _leftJustPressed;

	public bool PointerHeld => _rightHeld;

	public bool PointerJustPressed => _rightJustPressed;

	public bool PointerJustReleased => _rightJustReleased;

	public bool LeftJustPressed => _leftJustPressed;

	public bool LeftHeld => _leftHeld;

	public XRController3D Left => _leftGrip;

	public XRController3D Right => _rightGrip;

	public XRController3D RightAim => _rightAim;

	public XRController3D LeftAim => _leftAim;

	public override void _Ready()
	{
		ProcessPriority = 999;

		_leftGrip = CreateController("LeftGrip", "left_hand", "default", withModel: true);
		_rightGrip = CreateController("RightGrip", "right_hand", "default", withModel: true);
		_leftAim = CreateController("LeftAim", "left_hand", "aim", withModel: false);
		_rightAim = CreateController("RightAim", "right_hand", "aim", withModel: false);

		_leftLaser = CreateLaser("LeftLaser", _leftAim);
		_rightLaser = CreateLaser("RightLaser", _rightAim);
		CreateReticle();
		_aimReticle = CreateSprite("PickaxeReticle", "reticle_pickaxe.png");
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
				_models.Add(model);
			}
		}

		controller.ButtonPressed += buttonName => LogButton(buttonName);
		return controller;
	}

	private MeshInstance3D CreateLaser(string name, XRController3D aim)
	{
		MeshInstance3D laser = new MeshInstance3D
		{
			Name = name,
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
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
			Layers = VrSettings.UiLayer,
			Visible = false
		};
		aim.AddChild(laser);
		return laser;
	}

	private void CreateReticle()
	{
		_reticle = CreateSprite("Reticle", "reticle.png");
	}

	private Sprite3D CreateSprite(string name, string fileName)
	{
		Texture2D texture = VrAssets.LoadTexture(fileName);
		Sprite3D sprite = new Sprite3D
		{
			Name = name,
			Texture = texture,
			Billboard = BaseMaterial3D.BillboardModeEnum.Disabled,
			NoDepthTest = true,
			Shaded = false,
			RenderPriority = ReticlePriority,
			TopLevel = true,
			Layers = VrSettings.UiLayer,
			Visible = false
		};

		int height = texture != null ? texture.GetHeight() : 0;
		sprite.PixelSize = 1f / Mathf.Max(height, 1);

		AddChild(sprite);
		return sprite;
	}

	public override void _Process(double delta)
	{
		SetModelsVisible(!VrSettings.HideControllers || VrUi.IsMenuMode());

		bool rightHeld = IsClickHeld(_rightAim);
		_rightJustPressed = rightHeld && !_rightHeld;
		_rightJustReleased = !rightHeld && _rightHeld;
		_rightHeld = rightHeld;

		bool leftHeld = IsClickHeld(_leftAim);
		_leftJustPressed = leftHeld && !_leftHeld;
		_leftHeld = leftHeld;
	}

	private static bool IsClickHeld(XRController3D controller)
	{
		if (!GodotObject.IsInstanceValid(controller) || !controller.GetHasTrackingData())
		{
			return false;
		}

		foreach (StringName button in ClickButtons)
		{
			if (controller.IsButtonPressed(button))
			{
				return true;
			}
		}

		return controller.GetFloat(TriggerValue) > TriggerThreshold;
	}

	public bool TryGetRay(out Vector3 origin, out Vector3 direction)
	{
		return TryGetRay(_rightAim, out origin, out direction);
	}

	public bool TryGetLeftRay(out Vector3 origin, out Vector3 direction)
	{
		return TryGetRay(_leftAim, out origin, out direction);
	}

	private static bool TryGetRay(XRController3D controller, out Vector3 origin, out Vector3 direction)
	{
		origin = Vector3.Zero;
		direction = Vector3.Forward;

		if (!GodotObject.IsInstanceValid(controller) || !controller.GetHasTrackingData())
		{
			return false;
		}

		origin = controller.GlobalPosition;
		direction = -controller.GlobalBasis.Z;
		return true;
	}

	public void SetLine(bool right, Vector3 target)
	{
		XRController3D aim = right ? _rightAim : _leftAim;
		SetLine(right, aim.GlobalPosition, target);
	}

	public void SetLine(bool right, Vector3 start, Vector3 target)
	{
		MeshInstance3D laser = right ? _rightLaser : _leftLaser;
		XRController3D aim = right ? _rightAim : _leftAim;

		Vector3 origin = aim.ToLocal(start);
		Vector3 local = aim.ToLocal(target) - origin;
		float length = local.Length();

		if (length < 0.01f)
		{
			laser.Visible = false;
			return;
		}

		Vector3 direction = local / length;
		Vector3 up = Mathf.Abs(direction.Dot(Vector3.Up)) > 0.99f ? Vector3.Right : Vector3.Up;
		Basis basis = Basis.LookingAt(direction, up) * Basis.FromEuler(new Vector3(-Mathf.Pi / 2f, 0f, 0f));

		laser.Transform = new Transform3D(basis.ScaledLocal(new Vector3(1f, length, 1f)), origin + local * 0.5f);
		laser.Visible = true;
	}

	public void HideLine(bool right)
	{
		(right ? _rightLaser : _leftLaser).Visible = false;
	}

	public void ShowReticle(Vector3 position, Basis surface, float distance)
	{
		Basis oriented = surface.Orthonormalized();
		float scale = ReticleAngularScale * distance;
		_reticle.GlobalTransform = new Transform3D(
			oriented.Scaled(Vector3.One * scale),
			position + oriented.Z * ReticlePadding);
		_reticle.Visible = true;
	}

	public void SetLineColor(Color color)
	{
		foreach (MeshInstance3D laser in new[] { _leftLaser, _rightLaser })
		{
			if (GodotObject.IsInstanceValid(laser) && laser.MaterialOverride is StandardMaterial3D material)
			{
				material.AlbedoColor = new Color(color.R, color.G, color.B, VrSettings.LineAlpha);
			}
		}
	}

	public void HideReticle()
	{
		_reticle.Visible = false;
	}

	public void ShowAimReticle(Vector3 position, Vector3 normal, float distance)
	{
		if (!GodotObject.IsInstanceValid(_aimReticle) || _aimReticle.Texture == null)
		{
			return;
		}

		Camera3D camera = GetViewport()?.GetCamera3D();
		Basis facing = GodotObject.IsInstanceValid(camera)
			? camera.GlobalBasis.Orthonormalized()
			: Basis.Identity;

		float scale = VrSettings.PickaxeReticleScale * Mathf.Max(distance, 0.1f);

		_aimReticle.GlobalTransform = new Transform3D(
			facing.Scaled(Vector3.One * scale),
			position + normal * VrSettings.PickaxeReticlePadding);
		_aimReticle.Visible = true;
	}

	public void HideAimReticle()
	{
		if (GodotObject.IsInstanceValid(_aimReticle))
		{
			_aimReticle.Visible = false;
		}
	}

	public void HidePointer()
	{
		HideLine(true);
		HideLine(false);
		HideReticle();
	}

	private void LogButton(string buttonName)
	{
		if (_seenButtons.Add(buttonName))
		{
			GD.Print($"[PratfallVR] controller button '{buttonName}'");
		}
	}
}
