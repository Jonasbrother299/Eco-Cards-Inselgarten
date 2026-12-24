using Godot;
using static Godot.Mathf;

// A small, non-playable bank just outside the island. Cosmetic animation never
// consumes the simulation's random stream or changes the board's colliders.
public partial class ForestVisitor : Node3D
{
	private Habitat _habitat;
	private MeshInstance3D _body;
	private MeshInstance3D _detail;
	private MeshInstance3D _accent;
	private Camera3D _portrait;
	private Camera3D _boardCamera;
	private CanvasLayer _hud;
	private CanvasLayer _caption;
	private Control _bar;
	private float _time;
	private float _angle;
	private float _zoom;
	private bool _drag;
	public bool Visiting => _caption?.Visible == true;

	public void Populate(Habitat habitat, BoardManager board, CanvasLayer hud)
	{
		_habitat = habitat;
		_hud = hud;
		Position = board.GlobalPosition + new Vector3(7.7f, 0, -4.06f) * board.HexSize;
		Rotation = new Vector3(0, Pi * .25f, 0);
		var paint = new StandardMaterial3D
		{
			VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, AlbedoColor = new("d1b4b1"),
			Roughness = .92f, CullMode = BaseMaterial3D.CullModeEnum.Disabled
		};
		using var islet = new Carving();
		VisitorModels.Islet(islet, habitat.Id);
		islet.Finish(this, "Ufer", paint);
		using var body = new Carving();
		using var detail = new Carving();
		using var accent = new Carving();
		switch (habitat.Id)
		{
			case Chapter.Fox:
				VisitorModels.Fox(body, detail, accent);
				_body = body.Finish(this, "Fuchs", paint);
				_body.Position = new(0, .39f, -.06f);
				_detail = detail.Finish(_body, "Kopf", paint);
				_detail.Position = new(-.46f, .52f, .287f);
				_accent = accent.Finish(this, "Schweif", paint);
				_accent.Position = _body.Position;
				break;
			case Chapter.Owl:
				VisitorModels.Owl(body, detail, accent);
				_body = body.Finish(this, "Waldkauz", paint);
				_body.Position = new(0, 1.04f, -.01f);
				_detail = detail.Finish(_body, "Kopf", paint);
				_detail.Position = new(0, 1.03f, .025f);
				_accent = accent.Finish(_detail, "Augen", paint);
				break;
			case Chapter.Butterfly:
				VisitorModels.Butterfly(body, detail, accent);
				_body = body.Finish(this, "Falter", paint);
				_detail = detail.Finish(_body, "Links", paint);
				_accent = accent.Finish(_body, "Rechts", paint);
				break;
		}
		_ = CreateTween().TweenProperty(this, "scale", Vector3.One, .75f)
			.From(Vector3.One * .05f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		SetProcessInput(false);
	}

	public override void _Process(double delta)
	{
		_time += (float)delta;
		float t = _time;
		switch (_habitat.Id)
		{
			case Chapter.Fox:
				float breath = Sin(1.86f * t);
				_body.Scale = new(1, .986f + .024f * breath, 1);
				_detail.Rotation = new(.13f - .022f * breath, .34f, -.11f);
				_accent.Rotation = new(0, .019f * Sin(1.2f * t), .013f * breath);
				break;
			case Chapter.Owl:
				_detail.Rotation = new(.04f * Sin(1.8f * t), .49f * Tanh(2.4f * Sin(.74f * t)),
					.095f * Sin(1.39f * t));
				float blink = Abs((t + 1.37f) % 4.8f - 2.4f);
				_accent.Scale = new(1, Clamp(blink * 10, .06f, 1), 1);
				break;
			case Chapter.Butterfly:
				_body.Position = new(.49f * Sin(1.22f * t), 1.28f + .126f * Sin(3.43f * t), .21f * Cos(t));
				_body.Rotation = new(.60f + .09f * Sin(2 * t), .62f * Sin(.88f * t), .17f * Cos(1.22f * t));
				float stroke = .36f + .52f * Sin(t * 18f);
				_detail.Rotation = new(0, 0, -stroke);
				_accent.Rotation = new(0, 0, stroke);
				break;
		}
	}

	public void Visit()
	{
		if (Visiting || GetTree().Paused)
			return;
		_boardCamera = GetViewport().GetCamera3D();
		if (_portrait == null)
			SetupPortrait();
		_hud.Visible = false;
		_caption.Show();
		_angle = 0;
		_zoom = 1;
		UpdateCamera();
		_portrait.MakeCurrent();
		ProcessMode = ProcessModeEnum.Always;
		SetProcessInput(true);
		GetTree().Paused = true;
	}

	public void ReturnToBoard()
	{
		if (!Visiting)
			return;
		_drag = false;
		SetProcessInput(false);
		_caption.Hide();
		_hud.Visible = true;
		_boardCamera.MakeCurrent();
		ProcessMode = ProcessModeEnum.Inherit;
		GetTree().Paused = false;
	}

	private void SetupPortrait()
	{
		_portrait = new Camera3D { Name = "Nahansicht", Fov = 33, Near = .1f };
		AddChild(_portrait);
		_caption = new CanvasLayer { Layer = 68, Name = "Beobachtung", Visible = false };
		AddChild(_caption);
		_bar = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
		_caption.AddChild(_bar);
		GetViewport().SizeChanged += Arrange;
		Arrange();
		var ribbon = ForestUI.Panel(_bar, 31, 26, 369, 107, new Color("102d2bf4"), 16, 2);
		ForestUI.Text(ribbon, _habitat.Animal, 21, 5, 335, 54, 35, ForestUI.Gold, true);
		ForestUI.Text(ribbon, _habitat.Title + "   ·   Lebensraum", 21, 55, 330, 39, 21, ForestUI.Mint);
		var back = ForestUI.Action(_bar, "BackToIsland", "Zur Insel   ·   V", 0, 0, 238, 70, 24, ReturnToBoard, true);
		back.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight, Control.LayoutPresetMode.KeepSize);
		back.Position = new(_bar.Size.X - 269, 26);
		var photo = ForestUI.Action(_bar, "Photo", "Foto   ·   P", 0, 0, 167, 70, 24, OpenPostcard);
		photo.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight, Control.LayoutPresetMode.KeepSize);
		photo.Position = new(_bar.Size.X - 456, 26);
		var tip = ForestUI.Panel(_bar, 0, 0, 468, 59, new Color("102d2be8"), 15, 1);
		tip.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom, Control.LayoutPresetMode.KeepSize);
		tip.Position = new(_bar.Size.X / 2 - 234, _bar.Size.Y - 86);
		ForestUI.Text(tip, "Ziehen zum Drehen   ·   Mausrad zum Zoomen", 10, 2, 448, 55, 19, ForestUI.Paper, center: true);
	}

	public override void _ExitTree()
	{
		if (_portrait != null)
			GetViewport().SizeChanged -= Arrange;
	}

	private void Arrange()
	{
		Vector2 size = GetViewport().GetVisibleRect().Size;
		float scale = ForestUI.GameScale(size);
		_bar.Scale = Vector2.One * scale;
		_bar.Size = size / scale;
	}

	private void UpdateCamera()
	{
		float y = _habitat.Id == Chapter.Owl ? 1.48f : _habitat.Id == Chapter.Butterfly ? 1.34f : .91f;
		float radius = (_habitat.Id == Chapter.Owl ? 5.02f : 4.14f) * _zoom;
		Vector3 target = Vector3.Up * y;
		var offset = new Vector3(Sin(_angle), _habitat.Id == Chapter.Butterfly ? .76f : .39f, Cos(_angle));
		_portrait.Position = target + offset.Normalized() * radius;
		_portrait.LookAt(ToGlobal(target));
	}

	private void OpenPostcard()
	{
		_drag = false;
		PostcardCamera.Open(this, _bar, portrait: true);
	}

	public override void _Input(InputEvent e)
	{
		if (!Visiting)
			return;
		switch (e)
		{
			case InputEventKey { Pressed: true, Echo: false, Keycode: Key.P }:
				OpenPostcard();
				break;
			case InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape or Key.V }:
				ReturnToBoard();
				break;
			case InputEventMouseButton { ButtonIndex: MouseButton.Left } mouse:
				_drag = mouse.Pressed && GetViewport().GuiGetHoveredControl() is not BaseButton;
				return;
			case InputEventMouseMotion motion when _drag:
				_angle -= motion.Relative.X * .007f;
				UpdateCamera();
				break;
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel:
				_zoom = Clamp(_zoom + (wheel.ButtonIndex == MouseButton.WheelUp ? -.09f : .09f), .59f, 1.36f);
				UpdateCamera();
				break;
			default:
				return;
		}
		GetViewport().SetInputAsHandled();
	}
}
