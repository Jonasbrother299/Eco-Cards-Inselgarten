using Godot;
using System.Collections.Generic;
using static ForestUI;
using static Godot.Mathf;

// The plan uses the same axial coordinates as the meadow. No depth picking,
// sprites for each tile or second undo history are needed.
internal partial class GardenMap : Control
{
	private GardenPlan _plan;
	private GardenPlan _groupSource;
	private GardenGroup _placingGroup;
	private int _area;
	private bool _fits;
	private HexCoord _landing, _active;
	private HexCoord? _hovered;
	private GardenPiece _brush;
	private bool _paths, _water;
	private GardenWater _flow;
	private GardenPattern _pattern;
	private HashSet<HexCoord> _linked = new();
	private readonly MapShapes _shapes = new();
	private static readonly Color[] Beds = { new("a6c58d"),new("b8bf76"),new("dfac6c"),new("d6e5ea") };
	private static readonly Color Lagoon = new("24585c"), Wet = new("388485"), Slate = new("224343");

	private Vector2 Center => new(Size.X*.5f,Size.Y*.5f-51);
	private float Unit => Clamp(Min((Size.Y-335)/17.04f,(Size.X-798)/19.35f),1f,43f);
	private static Vector2 Flat(HexCoord p) => new(1.5f*p.Q,Sqrt(3f)*(p.R+.5f*p.Q));
	private Vector2 Point(HexCoord p) => Center+Flat(p)*Unit;

	public Vector2 FieldCenter(int q,int r) => GetGlobalTransformWithCanvas()*Point(new(q,r));

	internal HexCoord? Hit(Vector2 pointer)
	{
		var p = (GetGlobalTransformWithCanvas().AffineInverse()*pointer-Center)/Unit;
		float q = p.X/1.5f;
		var tile = GardenPlan.Nearest(q,p.Y/Sqrt(3)-q*.5f);
		return Max(Abs(tile.Q),Max(Abs(tile.R),Abs(tile.Q+tile.R)))<=GardenPlan.Radius ? tile : null;
	}

	internal void Hover(HexCoord? tile)
	{
		if (_hovered.Equals(tile)) return;
		_hovered = tile;
		QueueRedraw();
	}

	internal HexCoord Navigate(HexCoord at,Vector2 direction)
	{
		if (direction==Vector2.Zero) return at;
		// In the flat-topped grid the left and right neighbours come in
		// pairs. Resolve a tie towards the centre to avoid diagonal drift.
		float best = float.MaxValue;
		HexCoord chosen = at;
		// The oak can be a pivot for a wreath with an empty centre.
		int first=_groupSource!=null?-1:0;
		for (int i=first;i<GardenPlan.Fields.Count;i++)
		{
			var cell=i<0?default:GardenPlan.Fields[i];
			var step = Flat(cell)-Flat(at);
			float ahead = step.Dot(direction);
			float lateral = Abs(step.Cross(direction));
			if (ahead<.1f || lateral>ahead*1.1f) continue;
			float score = step.LengthSquared()+lateral+.01f*Flat(cell).LengthSquared();
			if (score<best) { best=score; chosen=cell; }
		}
		return chosen;
	}

	internal void ShowGroup(GardenPlan garden,HexCoord centre,int radius,GardenGroup group,GardenGroup.Placement preview)
	{
		_stock.Hide();
		_detail.Hide();
		_active=centre;
		_area=radius;
		_groupSource=garden;
		_placingGroup=group;
		_fits=preview.Fits;
		_plan=preview.Preview??garden;
		_brush=default;
		_pattern=GardenPattern.Single;
		_paths=_water=false;
		_origin=null;
		QueueRedraw();
	}

	private Color? MarkGroup(HexCoord cell)
	{
		if (_groupSource==null) return null;
		if (_placingGroup==null)
			return GardenGroup.Distance(cell,_active)<=_area ? new Color("ffe3a2") : null;
		var stamp=_placingGroup.At(_active,cell);
		if (stamp.Empty) return null;
		if (!_fits) return Danger;
		var current=_groupSource.At(cell);
		if (current==stamp) return Paper;
		if (current.Empty) return Water;
		return _plan.At(cell)==current ? Gold : new Color("ffa772");
	}

	public override void _Draw()
	{
		if (_plan==null) return;
		DrawRect(new(Vector2.Zero,Size),new Color("081e22b7"));
		float r = Unit;
		var skin = Beds[(int)_plan.Season];
		if (_plan.Evening) skin = skin.Lerp(new("4f656f"),.29f);
		// Contours follow the outline of all sixty beds, including the bays
		// between hexes. The bridge points to the actual landing on this island.
		Coast(1.55f,Lagoon);
		Coast(1.42f,Wet);
		Coast(1.34f,Lagoon);
		Coast(1.21f,new("91c9b9"));
		Coast(1.16f,new("987056"));
		Coast(1.03f,Slate);
		Bridge();
		foreach (var cell in GardenPlan.Fields)
		{
			var quay=_plan.At(cell);
			if (!quay.Quay) continue;
			Vector2 p=Point(cell), d=GardenShore.Forward(cell);
			// The two vertical points face the toolbars. Keep their bank
			// caps inside the paper at all supported aspect ratios.
			float reach=quay.Drawbridge ? (cell.Q==0?1.448f:1.866f) : 1.332f;
			Vector2 end=p+d*r*reach;
			_shapes.Strip(p,end,r*.433f,Ink);
			_shapes.Strip(p,end,r*.299f,new("d99a58"));
			if (quay.Drawbridge)
			{
				var mid=p+d*r*(reach-.387f);
				var side=d.Orthogonal()*r*.223f;
				_shapes.Strip(mid-side,mid+side,r*.146f,Slate);
				_shapes.Hex(end,r*.314f,Ink);
				_shapes.Hex(end,r*.244f,new("b9d490"));
			}
			else _shapes.Strip(end-d.Orthogonal()*r*.304f,end+d.Orthogonal()*r*.304f,r*.218f,Gold);
		}
		_shapes.Hex(Center,r*.967f,MarkGroup(default)??new Color("edca76"));
		System.Span<(HexCoord At,GardenPiece Brush)> points=stackalloc (HexCoord,GardenPiece)[6];
		var at=_hovered??_active;
		var shop=_water?_plan.At(_active):default;
		bool market=shop.Tool==GardenTool.Market;
		var order=shop.Orders?_flow.Delivery(_active):default;
		ulong tradingArea=(shop.Orders || market)?GardenReach.Near[GardenPlan.IndexOf(_active)]:0;
		int copies=at.Equals(default) ? 0 : GardenPlan.Copies(at,_brush,_pattern,points);
		foreach (var cell in GardenPlan.Fields)
		{
			Vector2 p = Point(cell);
			GardenPiece piece = _plan.At(cell);
			bool selected = cell.Equals(_active);
			var shade = ((cell.Q-cell.R+9)%3)*.035f;
			Color fill = skin.Lightened(shade);
			if (piece.Path) fill = _paths ? (_linked.Contains(cell)?Gold:new("bb9582")) : new("ded3ad");
			else if (_paths) fill=fill.Lerp(Slate,.50f);
			if (_water)
			{
				if (piece.Water)
					fill=_flow.Flows(cell) ? piece.Source ? new("89e9f2") : new("3996b2") : new("b77953");
				else
				{
					ulong bit=GardenReach.At(cell);
					if ((order.Direct&bit)!=0 || market && _flow.Supply(_plan,_active,cell)!=0) fill=Gold;
					else if ((order.Sources&bit)!=0) fill=new("94cefe");
					else
					{
						fill=_flow.Irrigates(cell) ? new("aadb81") : fill.Lerp(Slate,.55f);
						if (tradingArea!=0 && (tradingArea&bit)==0) fill=fill.Lerp(Ink,.41f);
					}
				}
			}
			bool shore=_brush.Quay && _brush.Fits(cell);
			if (_brush.Quay) fill=shore ? fill.Lerp(Water,.74f) : fill.Lerp(Slate,.568f);
			bool hovered=_hovered?.Equals(cell)==true;
			if (_origin?.Equals(cell)==true && !selected)
			{
				fill=Mint;
				hovered=true;
			}
			for (int n=1;n<copies;n++)
				if (points[n].At.Equals(cell)) { hovered=true; fill=Gold; break; }
			var ring=MarkGroup(cell)??MarkRoute(cell);
			if (ring is { } tone)
			{
				_shapes.Hex(p,r,tone);
				fill=fill.Lerp(tone,.53f);
			}
			else if (_groupSource!=null || _track?.Valid==true) fill=fill.Lerp(Slate,.436f);
			if (hovered) _shapes.Hex(p,r,Colors.White);
			if (selected) _shapes.Hex(p,r,_brush.Fits(cell)?Gold:Danger);
			_shapes.Hex(p,r*(selected ? .798f : hovered || ring.HasValue ? .827f : .942f),selected?Paper:fill);
			if (piece.Rim!=0)
				DrawRim(_shapes,p,r,piece.Rim,GardenEdging.Mask(_plan,cell,_landing));
			if (piece.Empty)
				_shapes.Dot(p,r*.064f,fill.Darkened(.22f));
			if (piece.Glows && _plan.Evening && !_water)
				_shapes.Dot(p,r*.628f,new("ffe486"));
		}
		Connections();
		DrawRoute();
		_shapes.Draw(GetCanvasItem());
		// All marker images, including painted variants, share the same atlas.
		Picture(Center,default,r*1.62f,Colors.White);
		foreach (var cell in GardenPlan.Fields)
		{
			var piece=_plan.At(cell);
			if (piece.Empty) continue;
			bool selected=cell.Equals(_active);
			if (_paths && piece.Tool==GardenTool.Stones && !selected) continue;
			bool dim=(_paths && !piece.Path || _water && !piece.Water && !_flow.Irrigates(cell) &&
				(order.Sources&GardenReach.At(cell))==0) && !selected;
			Picture(Point(cell),piece,r*(piece.Rim!=0?1.211f:piece.Rotates?1.38f:1.55f),new(1f,1f,1f,dim?.304f:1));
		}
		foreach (var cell in GardenPlan.Fields)
		{
			bool selected=cell.Equals(_active);
			var piece=selected && _brush.Rotates ? _brush : _plan.At(cell);
			if (!selected && ((_paths && !piece.Path) || (_water && !piece.Water))) continue;
			if (piece.Quay || selected && _brush.Quay && _brush.Fits(cell))
				Arrow(Point(cell),GardenShore.Forward(cell),selected);
			else if (piece.Rotates)
			{
				float angle=piece.Turn*Pi/3;
				Arrow(Point(cell),new(Sin(angle),Cos(angle)),selected);
			}
			if (_water && !_flow.Flows(cell) && _plan.At(cell).Water)
			{
				var warning=Point(cell)+new Vector2(.42f,-.41f)*r;
				DrawCircle(warning,.314f*r,new Color("732d1e"));
				DrawString(Bold,warning+new Vector2(-.149f,.181f)*r,"!",fontSize:RoundToInt(r*.561f),modulate:Paper);
			}
		}
		_shapes.Draw(GetCanvasItem());
		if (_routeSource!=null) DrawStops();
		else if (_groupSource!=null)
			DrawArc(Point(_active),r*.761f,0,Tau,36,Ink,2.4f,true);
		else if (_active.Equals(default)) DrawArc(Center,r*.76f,0,Tau,36,Ink,2.1f,true);
	}

	private static readonly Color[] Edges={
		Colors.Transparent,new("fff7cc"),new("61cbff"),new("ca8df3"),new("e6c167"),
		new("f486a4"),new("c6cec5"),new("df9552"),new("ad683a"),new("fff282")
	};

	internal static Color RimTone(GardenRim rim) => Edges[(int)rim];

	internal static void DrawRim(MapShapes canvas,Vector2 at,float r,GardenRim rim,int mask)
	{
		for (int edge=0;edge<6;edge++)
		{
			if ((mask&(1<<edge))==0) continue;
			float a=Pi/6-edge*Pi/3;
			var normal=Vector2.FromAngle(a);
			var centre=at+normal*(.71f*r);
			var half=normal.Orthogonal()*(.421f*r);
			canvas.Strip(centre-half,centre+half,Max(1.48f,r*.151f),Ink);
			canvas.Strip(centre-half,centre+half,Max(.92f,r*.091f),RimTone(rim));
		}
	}

	private void Coast(float size,Color tone)
	{
		foreach (var c in GardenPlan.Fields)
			if (Abs(c.Q)==4 || Abs(c.R)==4 || Abs(c.Q+c.R)==4 || size<1.04f)
				_shapes.Hex(Point(c),Unit*size,tone);
	}

	private void Bridge()
	{
		Vector2 start = Point(_landing);
		if (_landing.Equals(default)) return;
		float r = Unit;
		Vector2 dir = (start-Center).Normalized(), cross=dir.Orthogonal();
		Vector2 end = start+dir*r*2.65f;
		_shapes.Strip(start,end,r*.81f,Ink);
		for (int i=0;i<7;i++)
		{
			Vector2 middle = start+dir*r*(.98f+.216f*i);
			_shapes.Strip(middle-cross*r*.37f,middle+cross*r*.37f,r*.184f,new("d99a58"));
		}
		_shapes.Dot(end,r*.675f,Ink);
		_shapes.Dot(end,r*.542f,Gold);
		_shapes.Dot(end,r*.424f,Spruce);
		for (int i=0;i<4;i++)
		{
			Vector2 v = Vector2.FromAngle(i*Pi/4+(_plan.Wheel?.39f:0))*r*.62f;
			_shapes.Strip(end-v,end+v,.07f*r,Gold);
		}
		_shapes.Dot(end,.14f*r,Gold);
	}

	private void Connections()
	{
		float r = Unit;
		foreach (var cell in GardenPlan.Fields)
		{
			var piece=_plan.At(cell);
			if (!piece.Path && !piece.HasDoor && !piece.Water && !piece.Lamp && !piece.Border) continue;
			var point=Point(cell);
			var road=_paths ? _linked.Contains(cell)?Spruce:new("85412d") : new("9e896d");
			for (int i=0;i<3;i++)
			{
				var to=HexDirections.GetNeighbor(cell,i);
				var other=_plan.At(to);
				if (other.Tool==GardenTool.Erase) continue;
				var end=Point(to);
				if (GardenWater.Linked(piece,other) && !_paths)
				{
					bool fed=_flow.Flows(cell);
					_shapes.Strip(point,end,r*(_water?.382f:.29f),fed ? Lagoon : new("694330"));
					float w=piece.Pool && other.Pool ? .95f : _water?.247f:.18f;
					_shapes.Strip(point,end,r*w,fed ? Water : new("dfaf72"));
					if (_water && fed && _flow.Depth(cell)!=_flow.Depth(to))
					{
						var d=(end-point).Normalized()*(_flow.Depth(cell)<_flow.Depth(to)?1:-1);
						var hub=point.Lerp(end,.5f)+d*r*.092f;
						for (int sign=-1;sign<=1;sign+=2)
							_shapes.Strip(hub,hub-d.Rotated(.733f*sign)*r*.261f,r*.078f,Ink);
					}
				}
				if (piece.Paved(other,i) && !_water) _shapes.Strip(point,end,r*.219f,road);
				else if (!_paths && !_water)
				{
					if (piece.Cord(other)) _shapes.Strip(point,end,r*.106f,Gold);
					if (piece.Railing(other,i))
						_shapes.Strip(point,end,r*.202f,piece.Tool==GardenTool.Wall || other.Tool==GardenTool.Wall ? new("818376") :
							piece.Tool==GardenTool.Hedge ? Spruce : new("b16c3b"));
				}
			}
			if (_paths && piece.Path) _shapes.Dot(point,r*.22f,road);
		}
	}

	private void Arrow(Vector2 at,Vector2 facing,bool accent)
	{
		float r = Unit;
		var p = at+facing*r*.718f;
		_shapes.Dot(p,r*.203f,Ink);
		_shapes.Triangle(p+facing*r*.15f,p+facing.Rotated(Pi*.69f)*r*.186f,
			p+facing.Rotated(-Pi*.69f)*r*.186f,accent?Gold:Paper);
	}

	private void Picture(Vector2 center,GardenPiece piece,float side,Color tone)
	{
		if (piece.Mixed)
		{
			var shift=new Vector2(.258f,.065f)*side;
			Picture(center-shift,piece.OtherHalf,side*.742f,tone);
			Picture(center+shift,piece with { Second=default },side*.742f,tone);
			return;
		}
		var size=Vector2.One*side;
		DrawTextureRectRegion(_art.Sheet,new(center-size*.5f,size),GardenPaint.Region(GardenPaint.Index(piece)),tone);
	}
}
