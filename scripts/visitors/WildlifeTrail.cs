using Godot;
using static Godot.Mathf;

// Every coordinate in the encounter is measured from the centre of the
// existing footbridge. +Z leads towards the island. Gameplay stays on its
// original hexes and no decorative object participates in picking.
internal sealed class WildlifeTrail
{
	private readonly StylizedBridgeController _bridge;
	private readonly float _forestY;
	public readonly Node3D Frame = new() { Name = "Waldpfad" };
	public float Span { get; }
	public float Waterline { get; }
	public HexTileData LandingTile { get; }
	public bool Lit => _lights?.Visible == true;
	private BridgeLights _lights;
	public float Den => -Span - 4.23f;
	public float Glade => -Span - 1.86f;
	public float Landing => Span - .98f;
	public Vector3 Flower => new(.90f,Floor(Span)+.94f,Span-.227f);
	public Vector3 ForestFlower => new(.756f,Floor(Glade)+.69f,Glade);
	public Vector3 Roost => new(-.76f, _forestY + 2.34f, Den + .128f);
	public Vector3 Perch => new(-.906f,Floor(Span)+.926f,Span);

	public WildlifeTrail(BoardManager board, StylizedBridgeController bridge, Chapter chapter)
	{
		_bridge = bridge;
		_forestY = board.DecorativeGroundHeight + .105f;
		board.AddChild(Frame);
		if (_bridge is { Visible: true, HalfSpan: > 0 })
		{
			Span = bridge.HalfSpan;
			Frame.GlobalTransform = bridge.GlobalTransform * new Transform3D(
				new Basis(Vector3.Up,Pi),Vector3.Down * bridge.DeckElevation);
			// Derive the target field from the actual bridge. A change to its
			// angle or to the board radius must also move the map marker.
			var end = Frame.Transform * new Vector3(0,0,Span);
			float nearest = float.PositiveInfinity;
			foreach (var cell in board.BoardData.Tiles.Values)
			{
				Vector3 point = board.GetTileView(cell.Coord).Position;
				float d = point.DistanceSquaredTo(end);
				if (d >= nearest) continue;
				nearest = d;
				LandingTile = cell;
			}
			board.BoardData.Landing = LandingTile;
			BindRails();
		}
		else
		{
			// A custom board can omit the outer ring. Keep its observer on land.
			_bridge = null;
			Span = 0;
			Frame.Position = new((board.Balance.BoardRadius-1) * 1.5f * board.HexSize, .12f, 0);
			return;
		}
		var water = board.GetNodeOrNull<Node3D>("../StylizedWater");
		Waterline = water == null ? -.048f : Frame.ToLocal(water.GlobalPosition).Y;
		if (chapter == Chapter.Mill)
			return;
		Dress(board,chapter);
		TrailProps.Build(this,chapter);
	}

	public float Floor(float z) => _bridge?.PathHeight(z,_forestY) ?? 0;

	public float StepHeight(Vector3 p) => _bridge?.StepHeight(p.X,p.Z,_forestY) ?? 0;
	public void ShadeDeck(Transform3D fox, Vector2[] paws) =>
		_bridge?.ShadeDeck(fox.Origin, fox.Basis.Z, paws);

	public void Light(bool on)
	{
		if (on == Lit || _bridge == null) return;
		if (on && _lights == null)
		{
			_lights = new BridgeLights { Name = "Brückenlichter" };
			Frame.AddChild(_lights);
			_lights.Build(this,_bridge);
		}
		_lights.Visible = on;
	}

	public void Twilight(float amount) => _lights?.Twilight(amount);

	private void Dress(BoardManager board, Chapter chapter)
	{
		var bank = new Node3D { Name = "Waldrand", Position = new(0,_forestY,Den) };
		Frame.AddChild(bank);
		if (chapter == Chapter.Fox)
		{
			var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/forest_bark.gdshader") };
			material.SetShaderParameter("brush",GD.Load<Texture2D>("res://shaders/leaves/windnoise.tres"));
			bank.AddChild(new MeshInstance3D
			{
				Name = "Fuchsbau", Mesh = GD.Load<ArrayMesh>(WildlifeRig.Path("Wurzelbau",false)),
				MaterialOverride = material
			});
			GreenRoof(board,bank);
		}
		else if (chapter == Chapter.Owl)
		{
			// A full-size birch from the board grows behind the take-off
			// branch. Leave its planting collider and particle emitter off.
			var tree = GD.Load<PackedScene>("res://scenes/board/plants/Birch.tscn").Instantiate<Node3D>();
			foreach (var body in tree.FindChildren("*", "CollisionObject3D", true, false))
				body.Free();
			tree.GetNodeOrNull("FallingLeaves")?.Free();
			tree.Name = "Nistbirke";
			tree.Position = new(Roost.X - 1.59f, -.071f, -1.08f);
			tree.Scale *= .52f;
			bank.AddChild(tree);
		}

		// The same authored rocks, flowers and brush used by the board. Batch
		// their visible meshes without adding a second set of physics objects.
		Cluster(bank,"scenes/board/tiles/rocks/rock_1.tscn",
			(-1.91f,-.08f,1.44f,1.34f,.68f), (1.84f,-.13f,1.71f,1.12f,.62f),
			(-1.36f,-.04f,1.17f,.56f,.29f),(.92f,-.12f,1.14f,.54f,.34f),
			(-1.68f,-.11f,3.54f,.85f,.37f),(-1.34f,-.06f,3.95f,.48f,.19f),
			(1.63f,-.03f,3.53f,.78f,.36f),(1.54f,-.07f,4.12f,.61f,.28f),
			(1.054f,-.046f,3.28f,.22f,.13f),(-.83f,-.057f,2.77f,.185f,.134f));
		Cluster(bank,"scenes/board/plants/bush_common_2.tscn",
			(2.43f,-.07f,1.13f,1.12f,.82f),(-2.39f,0,.93f,1.19f,.86f),
			(-2.14f,0,3.05f,.82f,.72f),(2.17f,0,3.94f,1.12f,.72f),
			(-1.46f,0,.68f,.53f,.41f),(1.75f,.08f,.96f,.72f,.56f));
		Cluster(bank,"assets/models/stylized_nature/Flower_3_Group.gltf",
			(-.98f,.01f,1.2f,.25f,.245f), (-1.63f,-.04f,2.26f,.37f,.31f),
			(-1.35f,-.02f,3.32f,.29f,.19f), (.96f,.01f,2.14f,.22f,.17f),
			(1.37f,-.02f,2.61f,.41f,.275f), (1.92f,0,3.83f,.34f,.33f));
		if (chapter == Chapter.Fox)
			Cluster(bank,"assets/models/stylized_nature/Mushroom_Common.gltf",
				(-1.13f,0,1.98f,.89f,.92f),(-1.01f,0,2.25f,.54f,.51f),
				(1.213f,0,.87f,.82f,.72f),(1.19f,.017f,3.48f,.69f,.9f),
				(-1.84f,.07f,3.18f,.61f,.82f));
	}

	private static void GreenRoof(BoardManager board, Node3D bank)
	{
		// Follow the crest of the exposed roots. All 260 tufts share a draw.
		var tufts = new Transform3D[260];
		using var random = new RandomNumberGenerator { Seed = 5733 };
		for (int i=0; i<tufts.Length; i++)
		{
			float a = random.RandfRange(-1.26f,1.26f);
			float z = random.RandfRange(.043f,.502f);
			float s = Sin(a);
			var point = new Vector3(s*2.013f, .155f+2.408f*Pow(Cos(a),1.57f), z+.37f*s*s);
			var blade = new Basis(Vector3.Up,i*2.37f).Scaled(new(1.46f,random.RandfRange(1.17f,2.79f),1.46f));
			tufts[i] = new(blade.Rotated(Vector3.Back,-a*.66f),point);
		}
		board.AddMeadowCover(bank,tufts);
	}

	internal static void Cluster(Node3D parent, string path,
		params (float X, float Y, float Z, float Radius, float Height)[] placements)
	{
		var scene = GD.Load<PackedScene>("res://" + path).Instantiate<Node3D>();
		foreach (MeshInstance3D model in scene.FindChildren("*","MeshInstance3D",true,false))
		{
			var mesh = new MultiMesh
			{
				TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
				Mesh = BoardManager.CreateBatchMesh(model), InstanceCount = placements.Length
			};
			var source = model.Transform;
			for (var node = model.GetParent() as Node3D; node != null; node = node.GetParent() as Node3D)
				source = node.Transform * source;
			for (int i = 0; i < placements.Length; i++)
			{
				var (x,y,z,r,h) = placements[i];
				var basis = new Basis(Vector3.Up,i*2.39f).Scaled(new(r,h,r));
				mesh.SetInstanceTransform(i, new Transform3D(basis,new(x,y,z)) * source);
			}
			parent.AddChild(new MultiMeshInstance3D
			{
				Name = model.Name, Multimesh = mesh, MaterialOverride = model.MaterialOverride,
				CastShadow = model.CastShadow
			});
		}
		scene.Free();
	}

	private void BindRails()
	{
		if (!_bridge.ShowRailings)
			return;
		var cord = new Color("b88650");
		var oak = new Color("624430");
		var ivy = new Color("67853c");
		float edge = _bridge.BridgeWidth*.5f - _bridge.PostThickness*.55f;
		using var mesh = new Carving();
		for (int i = 0; i < _bridge.PostPairCount; i++)
		{
			float z = Lerp(-Span, Span, i/(float)(_bridge.PostPairCount-1));
			for (int s = -1; s <= 1; s+=2)
			{
				var head = new Vector3(s*edge,Floor(z)-_bridge.PlankThickness*.5f+_bridge.PostHeight,z);
				mesh.Stem(head-Vector3.Up*.14f,head+Vector3.Up*.092f,.105f,.084f,oak,8);
				Vector3[] knot = new Vector3[26];
				float[] radii = new float[knot.Length];
				Color[] twine = new Color[knot.Length-1];
				for (int j = 0; j < knot.Length; j++)
				{
					float t = j/25f;
					knot[j] = head + new Vector3(.098f*Sin(t*Tau*3),.05f-t*.122f,.098f*Cos(t*Tau*3));
					radii[j] = .019f;
					if (j < twine.Length) twine[j] = j%3 == 2 ? cord.Lightened(.11f) : cord;
				}
				mesh.Sweep(knot,radii,twine,5);
				if (i != 0 && i != _bridge.PostPairCount-1)
					continue;

				// Soft ivy trails outwards along the rail, never over the path.
				var last = head;
				for (int j=0; j<15; j++)
				{
					float t = j/14f;
					var p = head + new Vector3(s*(.087f+.046f*Sin(t*14)),-.063f-.55f*t+.087f*Sin(7*t),
						Sign(-z)*.74f*t);
					mesh.Stem(last,p,.013f,.011f,ivy,4);
					last = p;
					var end = p+new Vector3(s*.078f,-.118f,(j%2==0?.104f:-.106f));
					var mid = p.Lerp(end,.43f)+Vector3.Up*.037f;
					var width = (end-p).Cross(Vector3.Right*s).Normalized()*.064f;
					mesh.Face(p,mid+width,end,ivy,Vector3.Up);
					mesh.Face(p,mid-width,end,ivy.Lightened(.117f),Vector3.Up);
				}
			}
		}
		var trim = mesh.Finish(Frame,"Seile und Efeu",new StandardMaterial3D
		{
			VertexColorUseAsAlbedo=true, VertexColorIsSrgb=true, Roughness=.85f,
			AlbedoColor = new("bcbbb1"), CullMode=BaseMaterial3D.CullModeEnum.Disabled
		});
		trim.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
	}
}
