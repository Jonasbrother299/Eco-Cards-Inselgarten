using Godot;
using static ForestUI;

public partial class PlantInspectionController : CanvasLayer
{
	private const string OverlayShaderPath =
		"res://shaders/plant_inspection_overlay.gdshader";
	private const string InspectionIconPath = "res://assets/ui/inspection/";
	private const int PlantForegroundRenderLayer = 19;
	private static readonly string[] HexPointShaderParameters =
	{
		"hex_point_0",
		"hex_point_1",
		"hex_point_2",
		"hex_point_3",
		"hex_point_4",
		"hex_point_5"
	};

	[ExportGroup("Scene Paths")]
	[Export] public NodePath GameManagerPath = new NodePath("../GameManager");
	[Export] public NodePath CameraRigPath = new NodePath("../CameraRig");
	[Export] public NodePath GameUiPath = new NodePath("../UI/CanvasLayer");

	[ExportGroup("Presentation")]
	[Export(PropertyHint.Range, "0.0,0.85,0.01")]
	public float WorldDarkness = 0.50f;
	[Export(PropertyHint.Range, "0.85,1.15,0.005")]
	public float HexMaskRadiusScale = 1.0f;
	[Export(PropertyHint.Range, "-0.2,0.5,0.01")]
	public float HexMaskWorldHeight = 0.04f;
	[Export(PropertyHint.Range, "0.0,12.0,0.5")]
	public float HexEdgeFeatherPixels = 1.0f;
	[Export(PropertyHint.Range, "0.05,1.0,0.05")]
	public float FadeDuration = 0.30f;

	public bool IsActive { get; private set; }

	private GameManager _gameManager;
	private CameraRigController _cameraRig;
	private Camera3D _camera;
	private CanvasLayer _gameUi;
	private Control _root;
	private ColorRect _darkOverlay;
	private SubViewport _plantForegroundViewport;
	private Camera3D _plantForegroundCamera;
	private Control _sheet;
	private Label _name;
	private Label _location;
	private Label _explanation;
	private Label _consumption;
	private Label _production;
	private Label _growth;
	private ShaderMaterial _overlayMaterial;
	private HexTile _selectedTile;
	private PlantInstance _selectedPlant;
	private float _selectedHexRadius = 1.0f;
	private bool _gameUiWasVisible;
	private bool _isClosing;
	private Tween _transitionTween;

	public override void _Ready()
	{
		_gameManager = GetNodeOrNull<GameManager>(GameManagerPath);
		_cameraRig = GetNodeOrNull<CameraRigController>(CameraRigPath);
		_camera = _cameraRig?.Camera;
		_gameUi = GetNodeOrNull<CanvasLayer>(GameUiPath);
		BuildInterface();
		SetProcess(false);
		SetProcessInput(false);

		if (_gameManager == null)
		{
			GD.PrintErr(
				"PlantInspectionController: GameManager fehlt am erwarteten Pfad.");
			return;
		}

		if (_cameraRig == null || _camera == null)
		{
			GD.PrintErr(
				"PlantInspectionController: CameraRig oder Camera3D fehlt.");
			return;
		}

		ProcessPriority = _cameraRig.ProcessPriority + 1;

		_gameManager.TileInformationRequested += OpenInspection;
	}

	public override void _Process(double delta)
	{
		if (!IsActive)
			return;

		if (_selectedTile == null ||
			!IsInstanceValid(_selectedTile) ||
			_selectedTile.Data?.Plant == null ||
			!ReferenceEquals(_selectedTile.Data.Plant, _selectedPlant))
		{
			CloseInspection();
			return;
		}

		SyncPlantForegroundView();
		UpdateHexMask();
	}

	public override void _Input(InputEvent inputEvent)
	{
		if (!IsActive || _isClosing)
			return;

		bool closeWithEscape = inputEvent is InputEventKey keyEvent &&
			keyEvent.Keycode == Key.Escape &&
			keyEvent.Pressed &&
			!keyEvent.Echo;
		bool closeWithClick = inputEvent is InputEventMouseButton mouseButton &&
			(mouseButton.ButtonIndex == MouseButton.Left ||
				mouseButton.ButtonIndex == MouseButton.Right) &&
			mouseButton.Pressed;

		if (!closeWithEscape && !closeWithClick)
			return;

		CloseInspection();
		GetViewport().SetInputAsHandled();
	}

	public override void _ExitTree()
	{
		if (_gameManager != null)
			_gameManager.TileInformationRequested -= OpenInspection;

		_transitionTween?.Kill();
		ReleasePlantForeground();
	}

	public void CloseInspection()
	{
		if (!IsActive || _isClosing)
			return;

		_isClosing = true;
		_cameraRig?.EndInspectionFocus();
		_transitionTween?.Kill();
		_transitionTween = CreateTween();
		_transitionTween.SetParallel(true);

		if (_overlayMaterial != null)
		{
			_transitionTween.TweenProperty(
				_overlayMaterial,
				"shader_parameter/darkness",
				0.0f,
				FadeDuration);
		}

		_transitionTween.TweenProperty(
			_sheet,
			"modulate:a",
			0.0f,
			FadeDuration * 0.7f);
		_transitionTween.Chain().TweenCallback(Callable.From(FinishClose));
	}

	private void OpenInspection(HexTile tile)
	{
		if (IsActive ||
			tile == null ||
			!IsInstanceValid(tile) ||
			tile.Data?.Plant == null ||
			_cameraRig == null ||
			!_cameraRig.BeginInspectionFocus(tile))
		{
			return;
		}

		PlantInstance plant = tile.Data.Plant;
		if (!tile.EnablePlantInspectionRenderLayer(
			plant,
			PlantForegroundRenderLayer))
		{
			_cameraRig.EndInspectionFocus();
			return;
		}

		_selectedTile = tile;
		_selectedPlant = plant;
		_selectedHexRadius = ResolveHexWorldRadius(tile);

		RefreshInformation(plant);
		_gameUiWasVisible = _gameUi?.Visible ?? false;
		if (_gameUi != null)
			_gameUi.Visible = false;

		_gameManager.SetPlantInspectionInputLocked(true);
		IsActive = true;
		_isClosing = false;
		_root.Visible = true;
		_plantForegroundViewport.RenderTargetUpdateMode =
			SubViewport.UpdateMode.Always;
		_sheet.Modulate = new Color(1.0f, 1.0f, 1.0f, 0.0f);
		SetProcess(true);
		SetProcessInput(true);
		SyncPlantForegroundView();
		UpdateHexMask();

		_transitionTween?.Kill();
		_transitionTween = CreateTween();
		_transitionTween.SetParallel(true);

		if (_overlayMaterial != null)
		{
			_overlayMaterial.SetShaderParameter("darkness", 0.0f);
			_transitionTween.TweenProperty(
				_overlayMaterial,
				"shader_parameter/darkness",
				WorldDarkness,
				FadeDuration);
		}

		_transitionTween.TweenProperty(
			_sheet,
			"modulate:a",
			1.0f,
			FadeDuration * 0.8f);
	}

	private void FinishClose()
	{
		ReleasePlantForeground();
		_root.Visible = false;
		if (_gameUi != null)
			_gameUi.Visible = _gameUiWasVisible;

		_gameManager?.SetPlantInspectionInputLocked(false);
		_selectedTile = null;
		_selectedPlant = null;
		IsActive = false;
		_isClosing = false;
		SetProcess(false);
		SetProcessInput(false);
	}

	private void ReleasePlantForeground()
	{
		if (_selectedTile != null && IsInstanceValid(_selectedTile))
			_selectedTile.DisablePlantInspectionRenderLayer();

		if (_plantForegroundViewport != null)
		{
			_plantForegroundViewport.RenderTargetUpdateMode =
				SubViewport.UpdateMode.Disabled;
			_plantForegroundViewport.Size = new Vector2I(2, 2);
		}
	}

	private void SyncPlantForegroundView()
	{
		if (_plantForegroundViewport == null ||
			_plantForegroundCamera == null ||
			_camera == null)
		{
			return;
		}

		Viewport mainViewport = GetViewport();
		Vector2 visibleSize = mainViewport.GetVisibleRect().Size;
		Vector2I targetSize = new Vector2I(
			Mathf.Max(Mathf.RoundToInt(visibleSize.X), 2),
			Mathf.Max(Mathf.RoundToInt(visibleSize.Y), 2));

		if (_plantForegroundViewport.Size != targetSize)
			_plantForegroundViewport.Size = targetSize;

		if (_plantForegroundViewport.World3D != mainViewport.World3D)
			_plantForegroundViewport.World3D = mainViewport.World3D;

		_plantForegroundCamera.GlobalTransform = _camera.GlobalTransform;
		_plantForegroundCamera.Projection = _camera.Projection;
		_plantForegroundCamera.Fov = _camera.Fov;
		_plantForegroundCamera.Size = _camera.Size;
		_plantForegroundCamera.Near = _camera.Near;
		_plantForegroundCamera.Far = _camera.Far;
		_plantForegroundCamera.KeepAspect = _camera.KeepAspect;
		_plantForegroundCamera.FrustumOffset = _camera.FrustumOffset;
		_plantForegroundCamera.HOffset = _camera.HOffset;
		_plantForegroundCamera.VOffset = _camera.VOffset;
		_plantForegroundCamera.Environment = _camera.Environment;
		_plantForegroundCamera.Attributes = _camera.Attributes;
		_plantForegroundCamera.Compositor = _camera.Compositor;
	}

	private float ResolveHexWorldRadius(HexTile tile)
	{
		float boardHexSize = tile.GetParent() is BoardManager boardManager
			? boardManager.HexSize
			: 1.0f;

		return Mathf.Max(boardHexSize * HexMaskRadiusScale, 0.1f);
	}

	private void UpdateHexMask()
	{
		if (_overlayMaterial == null ||
			_camera == null ||
			_selectedTile == null ||
			!IsInstanceValid(_selectedTile))
			return;

		Vector2 viewportSize = GetViewport().GetVisibleRect().Size;
		if (viewportSize.X <= 0.0f || viewportSize.Y <= 0.0f)
			return;

		_overlayMaterial.SetShaderParameter("viewport_size", viewportSize);
		_overlayMaterial.SetShaderParameter(
			"edge_feather",
			Mathf.Max(HexEdgeFeatherPixels, 0.0f));

		for (int cornerIndex = 0; cornerIndex < 6; cornerIndex++)
		{
			float angle = cornerIndex * Mathf.Pi / 3.0f;
			Vector3 localCorner = new Vector3(
				Mathf.Cos(angle) * _selectedHexRadius,
				HexMaskWorldHeight,
				Mathf.Sin(angle) * _selectedHexRadius);
			Vector2 cornerPixels = _camera.UnprojectPosition(
				_selectedTile.ToGlobal(localCorner));
			Vector2 normalizedCorner = new Vector2(
				cornerPixels.X / viewportSize.X,
				cornerPixels.Y / viewportSize.Y);

			_overlayMaterial.SetShaderParameter(
				HexPointShaderParameters[cornerIndex],
				normalizedCorner);
		}
	}

	private void RefreshInformation(PlantInstance plant)
	{
		var definition = plant.Definition;
		int production = plant.GetWaterProduction();
		int consumption = plant.GetWaterConsumption();
		int bonus = 0;
		if (_selectedTile.GetParent() is BoardManager board)
		{
			var mode = GetNodeOrNull<TurnManager>("../TurnManager")?.WaterManagement ??
				WaterManagementMode.CurrentAllPlants;
			var balance = WaterBalanceCalculator.Calculate(board, null, mode);
			foreach (var result in balance.Plants)
			{
				if (!result.Coord.Equals(_selectedTile.Data.Coord))
					continue;
				bonus = result.AdjacentProductionBonus;
				production = result.Production + bonus;
				consumption = result.Consumption;
				break;
			}
		}

		string light = _selectedTile.Data.LightLevel switch
		{
			LightLevel.PartialShade => "Halbschatten",
			LightLevel.Shade => "Schatten",
			_ => "Sonne"
		};
		_name.Text = definition.DisplayName;
		_location.Text = light + (plant.WasCreatedBySpread ? "   ·   Wild gewachsen" : "   ·   Gepflanzt");
		_consumption.Text = consumption == 0 ? "Kein Verbrauch" : $"−{consumption} Wasser";
		_production.Text = production == 0 ? "Noch kein Ertrag" : $"+{production} Wasser";
		if (definition.WaterProduction == 0 && production == 0)
			_production.Text = "Kein Ertrag";
		_growth.Text = plant.RemainingGrowthRounds switch
		{
			0 => "Ausgewachsen",
			1 => "Noch 1 Tag",
			_ => $"Noch {plant.RemainingGrowthRounds} Tage"
		};
		_explanation.Text = bonus > 0
			? $"Ein reifer Pilz in der Nachbarschaft liefert bereits +{bonus} Wasser im Ertrag dieser Pflanze."
			: definition.Type switch
			{
				PlantType.Moss => $"Reifes Moos gewinnt täglich {definition.WaterProduction} Wasser. Ein reifer Pilz daneben erhöht den Ertrag.",
				PlantType.Flower => "Eine reife Blume hilft ihren Nachbarn, sich auf freie Felder auszubreiten.",
				PlantType.Birch => "Eine ausgewachsene Birke spendet Schatten. So entstehen neue Plätze für Moos und Pilze.",
				PlantType.Mushroom => "Ein reifer Pilz erhöht den Ertrag benachbarter reifer Pflanzen. Bäume sind ausgenommen.",
				_ => definition.Description
			};
	}

	private void Arrange() => Fit(_sheet, _root.Size, new(1500, 900));

	private Label Metric(Control parent, int x, string title, string icon, Color color)
	{
		var panel = Panel(parent, x, 20, 350, 105, Spruce, 16, 0);
		Add(panel, new TextureRect
		{
			Texture = GD.Load<Texture2D>(InspectionIconPath + icon + ".png"),
			MouseFilter = Control.MouseFilterEnum.Ignore,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
		}, 19, 17, 58, 71);
		Text(panel, title, 93, 10, 248, 36, 21, Fog);
		return Text(panel, "", 93, 44, 248, 48, 27, color, true);
	}

	private void BuildInterface()
	{
		_root = new Control
		{
			Name = "InspectionRoot",
			MouseFilter = Control.MouseFilterEnum.Stop,
			Visible = false
		};
		AddChild(_root);
		_root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

		_darkOverlay = new ColorRect
		{
			Name = "WorldDarkening",
			Color = Colors.White,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		_root.AddChild(_darkOverlay);
		_darkOverlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

		Shader overlayShader = GD.Load<Shader>(OverlayShaderPath);
		if (overlayShader != null)
		{
			_overlayMaterial = new ShaderMaterial
			{
				Shader = overlayShader
			};
			_darkOverlay.Material = _overlayMaterial;
		}
		else
		{
			GD.PrintErr(
				$"PlantInspectionController: Shader fehlt: {OverlayShaderPath}");
			_darkOverlay.Color = new Color(0.0f, 0.0f, 0.0f, WorldDarkness);
		}

		_plantForegroundViewport = new SubViewport
		{
			Name = "PlantForegroundViewport",
			Size = new Vector2I(2, 2),
			TransparentBg = true,
			GuiDisableInput = true,
			RenderTargetClearMode = SubViewport.ClearMode.Always,
			RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
			World3D = GetViewport().World3D
		};
		_root.AddChild(_plantForegroundViewport);

		_plantForegroundCamera = new Camera3D
		{
			Name = "PlantForegroundCamera",
			CullMask = 0u,
			Current = true
		};
		_plantForegroundCamera.SetCullMaskValue(
			PlantForegroundRenderLayer,
			true);
		_plantForegroundViewport.AddChild(_plantForegroundCamera);

		_overlayMaterial?.SetShaderParameter(
			"plant_foreground_mask",
			_plantForegroundViewport.GetTexture());

		_sheet = new Control { Name = "FieldNotes", MouseFilter = Control.MouseFilterEnum.Ignore };
		_root.AddChild(_sheet);
		_root.Resized += Arrange;
		Arrange();
		var header = Panel(_sheet, 30, 25, 502, 118, Ink, 22, 2);
		_name = Text(header, "", 24, 8, 456, 58, 40, Gold, true);
		_location = Text(header, "", 24, 66, 456, 39, 23, Mint);
		Action(_sheet, "Back", "Zur Insel   ·   Esc", 1212, 25, 258, 70, 24, CloseInspection, true);
		var footer = Panel(_sheet, 185, 680, 1130, 195, Ink, 24, 2);
		_consumption = Metric(footer, 20, "Verbrauch pro Tag", "water_consumption", Gold);
		_production = Metric(footer, 390, "Ertrag pro Tag", "water_production", Water);
		_growth = Metric(footer, 760, "Wachstum", "growth_active", Mint);
		_explanation = Text(footer, "", 24, 130, 1082, 61, 21, Paper, wrap: true, center: true);
	}
}
