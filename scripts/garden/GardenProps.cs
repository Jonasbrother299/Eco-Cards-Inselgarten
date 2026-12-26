using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

internal partial class GardenProps : Node3D
{
	internal const string Link = "Link";
	private const float Surface = .103f;
	private readonly List<Item> _items = new(96);
	private readonly List<Vector3> _lanterns = new();
	private readonly List<Vector3> _halos = new();
	private readonly Dictionary<(string Kind,bool Far,bool Shadow),DetailBatch> _groups = new();
	private Node3D _shadows;
	private float _shadeRadius;
	private readonly ShaderMaterial[,] _paint = new ShaderMaterial[(int)Coat.Edge+1,2];
	private readonly MeshInstance3D[] _preview = new MeshInstance3D[12];
	private readonly Dictionary<HexCoord,Animation> _motion = new();
	private BoardManager _board;
	private Camera3D _camera;
	private Vector3 _eye;
	private int _moorings, _crossings;
	private float _threshold;
	internal float Clock { get; private set; } = 1;
	private static readonly StringName DyeKey="preview_dye";
	private static readonly StringName TimeKey="garden_clock";
	internal bool Still { get; set; }
	private static readonly StringName SkyKey="garden_sky";
	private static readonly StringName FootKey="garden_foot", WakeKey="garden_wake";
	private GardenTouch _touch;
	private void Touch(GardenTouch next)
	{
		if (next==_touch) return;
		RenderingServer.GlobalShaderParameterSet(FootKey,next.Sole);
		if (next.Lag!=_touch.Lag) RenderingServer.GlobalShaderParameterSet(WakeKey,next.Wake);
		_touch=next;
	}
	private Vector2 _weather;
	public override void _ExitTree()
	{
		Touch(default);
		RenderingServer.GlobalShaderParameterSet(TimeKey,-1f);
		RenderingServer.GlobalShaderParameterSet(SkyKey,Vector2.Zero);
	}

	internal GardenWater Water { get; private set; }
	private enum Coat { Old, Leaf, Wood, Water, Crown, Court, Harbour, Village, Edge }
	private sealed class Item(string kind,Transform3D pose,Coat paint,Color data) : DetailBatch.Part(pose,data)
	{
		public readonly string Kind = kind;
		public readonly Vector3 Centre = kind.EndsWith("Link") ? pose.Origin+pose.Basis.Z*(kind=="WaterLink"?.5f:1.08253f) :
			paint==Coat.Harbour && kind!="Windtower" ? pose.Origin+pose.Basis.Z*(kind.StartsWith("Span",System.StringComparison.Ordinal)?5.46f:1.737f) : pose.Origin;
		public readonly Coat Paint = paint;
		// Keep tiny links and borders in the ordinary pass. A tall flower,
		// wheel or house can cast a simpler shadow long before its visible
		// mesh changes, without setting up a second visible surface.
		public readonly DetailBatch.Part Shadow=paint==Coat.Edge || kind=="DeckJoint" ||
			kind.EndsWith("Link",System.StringComparison.Ordinal) ? null : new(pose,data);
		public bool Far=true, Simple=true;

		public void Remove()
		{
			Detach();
			Shadow?.Detach();
		}
	}

	private readonly record struct Animation(GardenTool Tool,float Born,GardenDrive Drive,GardenHarvest Harvest=default,float Bloom=0);

	internal static string Asset(string kind,bool distant=false) =>
		$"res://assets/garden/{kind}{(distant ? "-Insel" : "")}.res";

	internal void Start(BoardManager board,Camera3D camera,HexCoord? landing)
	{
		_board = board;
		_landing=landing;
		_camera = camera;
		var detail = _board.GetTileView(default).GraphicsDetailLevel;
		_shadows=new Node3D { Name="Schatten" };
		AddChild(_shadows);
		_shadeRadius=detail==GraphicsDetail.Full ? 6.73f : detail==GraphicsDetail.Balanced ? 4.65f : 3.313f;
		_threshold = detail == GraphicsDetail.Full ? 17f : detail == GraphicsDetail.Balanced ? 14f : 11f;
		string[] shaders = { "garden","botany","joinery","waterworks","canopy","courtyard","harbour","village","edging" };
		var brush = GD.Load<Texture2D>("res://shaders/leaves/windnoise.tres");
		for (int group=0;group<shaders.Length;group++)
		{
			var shader = GD.Load<Shader>("res://shaders/"+shaders[group]+".gdshader");
			for (int lod=0;lod<2;lod++)
			{
				var material = new ShaderMaterial { Shader = shader };
				material.SetShaderParameter("brush",brush);
				material.SetShaderParameter("distant",lod==1);
				if (group==(int)Coat.Crown)
					material.SetShaderParameter("sprays",GD.Load<Texture2D>("res://assets/models/plants/birch/textures/leaves.png"));
				_paint[group,lod] = material;
			}
		}
		RenderingServer.GlobalShaderParameterSet(TimeKey,Clock);
		BuildLights(detail);
	}

	private static Transform3D Pose(HexTile tile,GardenPiece piece,int exits=0)
	{
		int turn=piece.Turn;
		if (piece.Tool==GardenTool.Boardwalk && exits!=0)
		{
			// The planks run across the path. At a junction prefer the two
			// opposite branches so an added side path never breaks a long deck.
			int through=exits & (exits>>3);
			turn=1+System.Numerics.BitOperations.TrailingZeroCount((uint)(through!=0?through:exits));
		}
		float angle=piece.Quay ? GardenShore.Angle(tile.Coord) : turn*Pi/3;
		return new(new Basis(Vector3.Up,angle),tile.Position+Vector3.Up*Surface);
	}

	private static Coat Family(GardenPiece piece) => piece.Tool<=GardenTool.Well ? Coat.Old :
		piece.Tool is GardenTool.Cherry or GardenTool.Apple or GardenTool.Willow or GardenTool.Maple
			? Coat.Crown : piece.Botanical ? Coat.Leaf : piece.Water ? Coat.Water :
			piece.Tool>=GardenTool.Plaza ? Coat.Village : piece.Tool>=GardenTool.Windtower ? Coat.Harbour : piece.Tool>=GardenTool.Cottage ? Coat.Court : Coat.Wood;

	internal Node3D DisplayPlant(PlantType kind)
	{
		var data=PlantDatabase.Get(kind);
		if (kind!=PlantType.Flower) return data.PlantScene.Instantiate<Node3D>();
		// Spinnenlilie.tscn is an empty MultiMesh until the stems are planted.
		var sample=new PlantInstance(data,false);
		while (!sample.IsMature) sample.GrowOneRound();
		return FlowerVisualBuilder.Create(sample,_board.FlowerModelScale,_board.MatureFlowerCount);
	}

	private ShaderMaterial[] _cataloguePaint;
	internal ShaderMaterial DisplayPaint(GardenPiece piece)
	{
		int id=(int)(piece.Rim!=0 ? Coat.Edge : Family(piece));
		_cataloguePaint??=new ShaderMaterial[_paint.GetLength(0)];
		if (_cataloguePaint[id]==null)
		{
			var sample=(ShaderMaterial)_paint[id,0].Duplicate();
			if (id!=(int)Coat.Old) sample.SetShaderParameter("gallery",true);
			_cataloguePaint[id]=sample;
		}
		return _cataloguePaint[id];
	}

	internal void Preview(HexTile tile,GardenPiece piece,GardenPattern pattern=GardenPattern.Single,
		GardenPlan plan=null,bool carry=false)
	{
		BoxPreview(tile,piece,pattern,plan,carry);
		EdgePreview(tile,piece,pattern,plan);
		int used=0;
		if (tile!=null && !tile.Coord.Equals(default) && piece.Tool>=GardenTool.Stones)
		{
			System.Span<(HexCoord At,GardenPiece Brush)> points = stackalloc (HexCoord,GardenPiece)[6];
			int n=GardenPlan.Copies(tile.Coord,piece,pattern,points);
			for (int i=0;i<n;i++)
			{
				var (at,look)=points[i];
				if (plan?.At(at) is { } existing && (existing with { Rim=0 })==(look with { Rim=0 })) continue;
				int exits=0;
				if (look.Tool==GardenTool.Boardwalk && plan!=null)
					for (int edge=0;edge<6;edge++)
						if (look.Paved(plan.At(HexDirections.GetNeighbor(at,edge)),edge)) exits |= 1<<edge;
				ShowGhost(used++,at,look,look.Model(at),n>2,exits);
				if (look.Mixed) ShowGhost(used++,at,look.OtherHalf,GardenSeed.Model(look.Second.Tool),n>2,0);
			}
		}
		for (int i=used;i<_preview.Length && _preview[i]!=null;i++) _preview[i].Hide();
	}

	private void ShowGhost(int used,HexCoord at,GardenPiece look,string model,bool far,int exits)
	{
		if (_preview[used]==null)
		{
			_preview[used] = new MeshInstance3D
			{
				Name = "Vorschau"+used, Transparency = .461f,
				CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
			};
			AddChild(_preview[used]);
		}
		var ghost=_preview[used];
		ghost.Mesh=GD.Load<Mesh>(Asset(model,far));
		ghost.MaterialOverride=_paint[(int)Family(look),far?1:0];
		ghost.Transform=Pose(_board.GetTileView(at),look,exits);
		ghost.SetInstanceShaderParameter(DyeKey,GardenPaint.Ink(look));
		ghost.Show();
	}

	internal void Sky(float night,float shower)
	{
		LanternLight(night);
		var current=new Vector2(night,shower);
		if (current==_weather) return;
		_weather=current;
		RenderingServer.GlobalShaderParameterSet(SkyKey,current);
	}

	internal void Display(GardenPlan before,GardenPlan plan,bool animate=true)
	{
		if (plan.SameBeds(before))
		{
			PlaceGlows();
			LightNearest(_eye);
			return;
		}
		var delta=GardenDelta.Compare(before,plan,Water);
		Water=delta.Water;
		if (delta.Shore) UpdateShore(plan);
		if (delta.Lamps) GatherLamps(plan);
		for (ulong dirty=delta.Fields;dirty!=0;dirty&=dirty-1)
		{
			int slot=System.Numerics.BitOperations.TrailingZeroCount(dirty);
			_writing=_views[slot]??=new BedView();
			var field=GardenPlan.Fields[slot];
			var piece=plan.AtIndex(slot);
			var old=before?.AtIndex(slot) ?? default;
			if (old.Tool<GardenTool.Stones && piece.Tool<GardenTool.Stones && old.Rim==0 && piece.Rim==0) continue;
			var tile=_board.GetTileView(field);
			int rim=0, previous=0;
			if (old.Rim!=0 || piece.Rim!=0)
			{
				rim=GardenEdging.Mask(plan,field,_landing);
				previous=before==null ? 0 : GardenEdging.Mask(before,field,_landing);
				Border(plan,tile,piece.Rim,rim,old.Rim==piece.Rim ? previous : 0,animate && before!=null);
			}
			int path=plan.Paving(field), water=GardenWater.Outlets(plan,field), banks=GardenWater.Banks(plan,field);
			int joints=piece.Terrace ? plan.DeckJoints(field) : 0;
			if (old.Tool!=piece.Tool || old.Second.Tool!=piece.Second.Tool || old.Turn!=piece.Turn || old.Rim!=piece.Rim || rim!=previous || (before?.Paving(field)??0)!=path ||
				(old.Terrace && before.DeckJoints(field)!=joints) ||
				(old.Water && before!=null && (GardenWater.Outlets(before,field)!=water ||
					GardenWater.Banks(before,field)!=banks)))
				Meadow(tile,piece,path,water,banks,rim,joints);
			if ((joints&3)!=0) JoinDeck(plan,tile,piece,joints);
			if (piece.Tool<GardenTool.Stones)
			{
				_motion.Remove(field);
				continue;
			}
			var pose=Pose(tile,piece,path);
			bool live=piece.Water ? Water.Flows(field) : Water.Irrigates(field);
			if (!_motion.TryGetValue(field,out var state) || state.Tool!=piece.Tool || old.Second.Tool!=piece.Second.Tool || old.Drawbridge!=piece.Drawbridge)
			{
				float born=before!=null && animate && !Still ? Clock : 0;
				state = new(piece.Tool,born,default);
			}
			if (piece.Water) state=state with
			{
				Drive=state.Drive.Supply(live,Clock,Water.Depth(field),animate && before!=null && !Still)
			};
			bool stall=piece.Tool==GardenTool.Market;
			var order=piece.Orders?Water.Delivery(field):default;
			if (stall || piece.Orders) state=state with
			{
				Harvest=state.Harvest.Supply(stall?Water.Stock(field):order.Contents,Clock,animate && before!=null && !Still)
			};
			if (GardenBoxes.Grows(piece))
			{
				if (old.Tool!=piece.Tool || old.Rim!=piece.Rim)
					state=state with { Bloom=before!=null && animate && !Still ? Clock : 0 };
				Boxes(piece,pose,state,live);
			}
			_motion[field]=state;
			// Water pieces already use all four channels. Two six-bit masks
			// and a three-bit tint share the integer portion of the last one.
			Color data=piece.Water ? state.Drive.Pack(state.Born,
				LocalMask(piece,water) | (LocalMask(piece,banks)<<6) | (piece.Tint<<12)) :
				stall || piece.Orders
					? new(state.Harvest.Began,state.Born,GardenPaint.Ink(piece)|(order.Hues<<9),state.Harvest.Packed)
					: new(live?1f:0f,state.Born,GardenPaint.Ink(piece),piece.Square?plan.SquareMask(field):0);
			_writing.Include(piece.Model(field),pose,Family(piece),data);
			if (piece.Mixed)
			{
				var other=piece.OtherHalf;
				data.B=GardenPaint.Ink(other);
				_writing.Include(GardenSeed.Model(other.Tool),Pose(tile,other),Coat.Leaf,data);
			}
		}
		// Resolve both ends before scheduling the crest on a stretch of water.
		for (ulong dirty=delta.Fields;dirty!=0;dirty&=dirty-1)
		{
			int slot=System.Numerics.BitOperations.TrailingZeroCount(dirty);
			_writing=_views[slot];
			var piece=plan.AtIndex(slot);
			if (piece.Water || piece.Path || piece.HasDoor || piece.Border || piece.Lamp)
			{
				var field=GardenPlan.Fields[slot];
				Connect(field,Pose(_board.GetTileView(field),piece),piece,plan,plan.Paving(field),GardenWater.Outlets(plan,field));
			}
			_writing.End();
		}
		_items.Clear();
		foreach (var view in _views) _items.AddRange(view.Parts);
		Refresh(ToLocal(_camera.GlobalPosition),true,delta.Lamps);
	}

	internal void View(Camera3D camera)
	{
		_camera = camera;
		if (Still || camera is not GardenWalk) Touch(default);
		for (int lod=0;lod<2;lod++)
			_paint[(int)Coat.Court,lod].SetShaderParameter("strolling",camera is GardenWalk);
		Refresh(ToLocal(camera.GlobalPosition),false,true);
	}

	public override void _Process(double delta)
	{
		if (GetViewport().Disable3D || !IsInstanceValid(_camera)) return;
		Vector3 worldEye=_camera.GlobalPosition;
		if (!Still)
		{
			bool walking=_camera is GardenWalk { Outing:false, Seated:false };
			if (walking || _touch.Strength>0)
				Touch(_touch.Step(walking ? new Vector2(worldEye.X,worldEye.Z) : null,(float)delta));
			Clock+=(float)delta;
			RenderingServer.GlobalShaderParameterSet(TimeKey,Clock);
		}
		if (_items.Count==0) return;
		if (Lit && _pools.Fading)
		{
			_pools.Step(Still?1:(float)delta);
			ProjectLights();
		}
		var eye = ToLocal(worldEye);
		if (_eye.DistanceSquaredTo(eye)>.09f) Refresh(eye,false);
	}

	private void Refresh(Vector3 eye,bool changed,bool cut=false)
	{
		if (cut || (Lit && _lanterns.Count>_lights.Length && eye!=_eye))
			LightNearest(eye,cut || eye.DistanceSquaredTo(_eye)>9);
		_eye = eye;
		// Separate the two thresholds. The original, animated mesh is
		// always used for the nearest shadows. The visible batch can cross
		// independently further out. A dead band prevents oscillation.
		bool upload=changed;
		foreach (var item in _items)
		{
			float d=eye.DistanceSquaredTo(item.Centre);
			float radius=(item.Paint==Coat.Edge ? _threshold*.48f : _threshold)+(item.Far?-.48f:.48f);
			bool far=d>radius*radius;
			if (item.Owner==null || item.Far!=far)
			{
				item.Far=far;
				Batch(item,far,false).Add(item);
				upload=true;
			}
			if (item.Shadow==null) continue;
			float cutoff=_shadeRadius+(item.Simple?-.339f:.339f);
			bool simple=d>cutoff*cutoff;
			if (item.Shadow.Owner!=null && item.Simple==simple) continue;
			item.Simple=simple;
			Batch(item,simple,true).Add(item.Shadow);
			upload=true;
		}
		if (upload)
			foreach (var group in _groups.Values) group.Submit();
	}

	private DetailBatch Batch(Item item,bool far,bool shadow)
	{
		var key=(item.Kind,far,shadow);
		if (_groups.TryGetValue(key,out var existing)) return existing;
		bool cast=item.Shadow==null && !(item.Paint==Coat.Edge && far);
		var model = new MultiMeshInstance3D
		{
			Name=item.Kind+(far?"Insel":""),MaterialOverride=_paint[(int)item.Paint,far?1:0],
			// Include the full vertical sweep of a rising lighthouse.
			ExtraCullMargin=item.Paint==Coat.Edge && item.Data.B>0 ? 3.64f : .52f,
			CastShadow=shadow ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly :
				cast ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
			Multimesh = new MultiMesh
			{
				TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseCustomData=true,
				Mesh=GD.Load<Mesh>(Asset(item.Kind,far))
			}
		};
		(shadow?_shadows:this).AddChild(model);
		return _groups[key]=new DetailBatch(new(model));
	}
}
