using Godot;
using static Godot.Mathf;

// A separate, on-demand viewport. Opening the book suspends the full island.
// A still page needs no 3D render until a piece, colour or angle changes.
internal partial class GardenExhibit : Control
{
	private SubViewport _window;
	private Camera3D _eye;
	private Node3D _object;
	private GardenProps _garden;
	private Aabb _bounds;
	private GardenPiece _shown;
	private bool _drag,_box;
	private float _aim, _yaw, _pitch, _zoom=1;

	internal void SetUp(GardenProps garden)
	{
		_garden=garden;
		MouseDefaultCursorShape=CursorShape.Drag;
		TooltipText="Ziehen zum Umsehen. Mausrad zum Zoomen. Doppelklick stellt den Blick zurück.";
		_window=new SubViewport
		{
			Name="Drehteller", Size=new(672,384), TransparentBg=true, OwnWorld3D=true,
			Msaa3D=Viewport.Msaa.Msaa2X, RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled
		};
		AddChild(_window);
		_window.AddChild(new WorldEnvironment
		{
			Environment=new Godot.Environment
			{
				AmbientLightSource=Godot.Environment.AmbientSource.Color,
				AmbientLightColor=new(.94f,.95f,1f), AmbientLightEnergy=.643f
			}
		});
		_window.AddChild(new DirectionalLight3D
		{
			RotationDegrees=new(-38,-31,0),LightColor=new(1f,.945f,.84f),LightEnergy=1.77f
		});
		_eye=new Camera3D { Projection=Camera3D.ProjectionType.Orthogonal, Near=.06f, Far=188 };
		_window.AddChild(_eye);
		_eye.MakeCurrent();
		var picture=new TextureRect
		{
			ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode=TextureRect.StretchModeEnum.Scale, Texture=_window.GetTexture(),
			MouseFilter=MouseFilterEnum.Ignore
		};
		AddChild(picture);
		picture.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		SetProcess(false);
	}

	public override void _Draw()
	{
		var centre=Size*.5f;
		float radius=Size.Y*.463f;
		DrawCircle(centre,radius,new Color("f5db9a7d"),antialiased:true);
		DrawArc(centre,radius,0,Tau,84,new Color("a0784444"),1.2f,true);
		DrawArc(centre,radius-6,0,Tau,84,new Color("fff7dbb2"),1.8f,true);
		for (int side=-1;side<=1;side+=2)
		{
			DrawLine(centre+Vector2.Right*(radius+17)*side,centre+Vector2.Right*(Size.X*.5f-22)*side,
				new Color("9b733b73"),1.2f,true);
			DrawCircle(centre+Vector2.Right*(radius+17)*side,3.8f,new Color("976f42a4"),antialiased:true);
		}
		DrawSetTransform(new(centre.X,Size.Y*.931f),0,new(1,.123f));
		for (int i=0;i<5;i++) DrawCircle(Vector2.Zero,95-i*11,new Color("6549260b"));
	}

	internal void Present(GardenPiece piece,bool box)
	{
		bool change=_object==null || piece.Tool!=_shown.Tool || piece.Second.Tool!=_shown.Second.Tool || piece.Drawbridge!=_shown.Drawbridge || piece.Rim!=_shown.Rim || _box!=box;
		_box=box;
		int turn=piece.Turn-_shown.Turn;
		_shown=piece;
		if (change)
		{
			Clear();
			_object=new Node3D();
			_window.AddChild(_object);
			if (piece.Plant!=PlantType.None)
			{
				var plant=_garden.DisplayPlant(piece.Plant);
				Trim(plant);
				_object.AddChild(plant);
			}
			else if (piece.Mixed)
			{
				AddModel(GardenSeed.Model(piece.Tool));
				AddModel(GardenSeed.Model(piece.Second.Tool),rotation:Pi);
			}
			else
			{
				string kind=box ? GardenBoxes.Model(piece.Rim) :
					piece.Drawbridge ? GardenSpan.Side.Model : piece.Rim==0 ? piece.Tool.ToString() : GardenEdging.Model(piece.Rim);
				AddModel(kind);
				if (piece.Tool is GardenTool.Fence or GardenTool.Hedge or GardenTool.Wall or GardenTool.Garland)
				{
					AddModel(kind,2.165f);
					AddModel(kind+"Link",0,Pi*.5f);
				}
				else if (piece.Tool==GardenTool.Stones) AddModel("Link");
			}
			_bounds=default;
			Measure(_object);
			if (_bounds.Size.LengthSquared()<.001f) _bounds=new(new(-.5f,0,-.5f),Vector3.One);
			StartAngle();
		}
		foreach (var node in _object.GetChildren())
			if (node is MeshInstance3D model && piece.Plant==PlantType.None)
				model.SetInstanceShaderParameter("preview_dye",GardenPaint.Ink(piece.Mixed && model.GetIndex()==1 ? piece.OtherHalf : piece));
		if (!change && turn!=0)
		{
			_aim=Wrap(_aim-turn*Pi/3,-Pi,Pi);
			if (_garden.Still) _yaw=_aim;
			else SetProcess(true);
		}
		Render();
	}

	// The four original plant scenes include collision helpers and falling
	// leaves. The catalogue only needs their visible geometry.
	private static void Trim(Node plant)
	{
		foreach (var child in plant.GetChildren())
		{
			if (child is CollisionObject3D or GpuParticles3D) child.Free();
			else Trim(child);
		}
	}

	private void AddModel(string kind,float x=0,float rotation=0)
	{
		_object.AddChild(new MeshInstance3D
		{
			Mesh=GD.Load<Mesh>(GardenProps.Asset(kind)), MaterialOverride=_garden.DisplayPaint(_shown),
			Position=new(x,0,0), Rotation=new(0,rotation,0)
		});
	}

	private void Measure(Node root)
	{
		if (root is GeometryInstance3D model && model.IsVisibleInTree())
		{
			var box=model.GlobalTransform*model.GetAabb();
			if (box.Size.LengthSquared()>.0001f) _bounds=_bounds==default ? box : _bounds.Merge(box);
		}
		foreach (var child in root.GetChildren()) Measure(child);
	}

	private void StartAngle()
	{
		_zoom=1;
		_pitch=_shown.Mixed?.58f:_box?.316f:_shown.Quay?.48f : _bounds.Size.Y<.742f?.742f:.321f;
		_aim=(_shown.Mixed?1.154f:_shown.Drawbridge?-2.07f:_shown.Quay?-.718f:.361f)-_shown.Turn*Pi/3;
		_yaw=_aim+(_garden.Still?0:.214f);
		SetProcess(!_garden.Still);
	}

	private void Render()
	{
		Vector3 ray=new(Sin(_yaw)*Cos(_pitch),Sin(_pitch),Cos(_yaw)*Cos(_pitch));
		var axes=Basis.LookingAt(-ray,Vector3.Up);
		var box=new Transform3D(axes.Transposed(),Vector3.Zero)*_bounds;
		_eye.Size=Max(.05f,Max(box.Size.X*.57143f,box.Size.Y)*1.087f*_zoom);
		_eye.Transform=new(axes,_bounds.GetCenter()+ray*Max(8,_bounds.Size.Length()));
		_window.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
	}

	public override void _GuiInput(InputEvent e)
	{
		if (_object==null) return;
		if (e is InputEventMouseButton click)
		{
			if (click.ButtonIndex==MouseButton.Left)
			{
				_drag=click.Pressed;
				if (click.DoubleClick) StartAngle();
			}
			if (click.Pressed && click.ButtonIndex==MouseButton.WheelUp) _zoom=Max(.446f,_zoom-.11f);
			if (click.Pressed && click.ButtonIndex==MouseButton.WheelDown) _zoom=Min(1.412f,_zoom+.11f);
		}
		else if (e is InputEventMouseMotion motion && _drag)
		{
			_aim=_yaw=Wrap(_yaw-motion.Relative.X*.014f,-Pi,Pi);
			_pitch=Clamp(_pitch+motion.Relative.Y*.01f,-.243f,1.42f);
		}
		else return;
		Render();
		AcceptEvent();
	}

	public override void _Process(double delta)
	{
		_yaw=LerpAngle(_yaw,_aim,1-Exp(-13.83f*(float)delta));
		if (Abs(AngleDifference(_yaw,_aim))<.002f)
		{
			_yaw=_aim;
			SetProcess(false);
		}
		Render();
	}

	internal void Clear()
	{
		SetProcess(false);
		_drag=false;
		_window.RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled;
		_object?.Free();
		_object=null;
	}
}
