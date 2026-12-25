using Godot;
using System.Collections.Generic;
using static ForestUI;
using static Godot.Mathf;

// The plan uses the same axial coordinates as the meadow. No depth picking,
// sprites for each tile or second undo history are needed.
internal partial class GardenMap : Control
{
	private GardenPlan _plan;
	private HexCoord _landing, _active;
	private HexCoord? _hovered;
	private GardenPiece _brush;
	private bool _paths, _water;
	private GardenWater _flow;
	private GardenPattern _pattern;
	private readonly List<HexCoord>[] _byTool = new List<HexCoord>[GardenPiece.Count];
	private HashSet<HexCoord> _linked = new();
	private readonly MapShapes _shapes = new();
	private readonly Texture2D[] _art = new Texture2D[GardenPiece.Count];
	private readonly Vector2[] _triangle = new Vector2[3];
	private static readonly Color[] Beds = { new("a6c58d"),new("b8bf76"),new("dfac6c"),new("d6e5ea") };
	private static readonly Color Lagoon = new("24585c"), Wet = new("388485"), Slate = new("224343");

	private Vector2 Center => new(Size.X*.5f,Size.Y*.5f-51);
	private float Unit => Clamp(Min((Size.Y-335)/16.5f,(Size.X-798)/19.35f),1f,43f);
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
		foreach (var cell in GardenPlan.Fields)
		{
			var step = Flat(cell)-Flat(at);
			float ahead = step.Dot(direction);
			float lateral = Abs(step.Cross(direction));
			if (ahead<.1f || lateral>ahead*1.1f) continue;
			float score = step.LengthSquared()+lateral+.01f*Flat(cell).LengthSquared();
			if (score<best) { best=score; chosen=cell; }
		}
		return chosen;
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
		_shapes.Hex(Center,r*.967f,new Color("edca76"));
		System.Span<(HexCoord At,GardenPiece Brush)> points=stackalloc (HexCoord,GardenPiece)[6];
		var at=_hovered??_active;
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
				else fill=_flow.Irrigates(cell) ? new("aadb81") : fill.Lerp(Slate,.55f);
			}
			bool hovered=_hovered?.Equals(cell)==true;
			if (_origin?.Equals(cell)==true && !selected)
			{
				fill=Mint;
				hovered=true;
			}
			for (int n=1;n<copies;n++)
				if (points[n].At.Equals(cell)) { hovered=true; fill=Gold; break; }
			if (hovered) _shapes.Hex(p,r,Colors.White);
			if (selected) _shapes.Hex(p,r,Gold);
			_shapes.Hex(p,r*(selected ? .798f : hovered ? .84f : .942f),selected?Paper:fill);
			if (piece.Tool==GardenTool.Erase)
				_shapes.Dot(p,r*.064f,fill.Darkened(.22f));
			if (piece.Glows && _plan.Evening && !_water)
				_shapes.Dot(p,r*.628f,new("ffe486"));
		}
		Connections();
		_shapes.Draw(GetCanvasItem());
		// Draw identical textures together so the canvas can batch them.
		Picture(Center,_art[0],r*1.62f,Colors.White);
		for (int i=1;i<_byTool.Length;i++)
		{
			if (_byTool[i] is not { Count:>0 } group) continue;
			foreach (var cell in group)
			{
				var piece=_plan.At(cell);
				bool selected=cell.Equals(_active);
				bool dim=(_paths && !piece.Path || _water && !piece.Water && !_flow.Irrigates(cell)) && !selected;
				if (_paths && piece.Tool==GardenTool.Stones && !selected) continue;
				Picture(Point(cell),_art[i],r*(piece.Rotates?1.38f:1.55f),new(1f,1f,1f,dim?.304f:1));
			}
		}
		foreach (var cell in GardenPlan.Fields)
		{
			bool selected=cell.Equals(_active);
			var piece=selected && _brush.Rotates ? _brush : _plan.At(cell);
			if (!selected && ((_paths && !piece.Path) || (_water && !piece.Water))) continue;
			if (piece.Rotates)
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
		if (_active.Equals(default)) DrawArc(Center,r*.76f,0,Tau,36,Ink,2.1f,true);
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
			if (!piece.Path && !piece.Water && !piece.Lamp && !piece.Border) continue;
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
						foreach (int sign in new[]{-1,1})
							_shapes.Strip(hub,hub-d.Rotated(.733f*sign)*r*.261f,r*.078f,Ink);
					}
				}
				if (piece.Road(other,i) && !_water) _shapes.Strip(point,end,r*.219f,road);
				else if (!_paths && !_water)
				{
					if (piece.Cord(other)) _shapes.Strip(point,end,r*.106f,Gold);
					if (piece.Railing(other))
						_shapes.Strip(point,end,r*.202f,piece.Tool==GardenTool.Fence ? new("b16c3b") : Spruce);
				}
			}
			if (_paths && piece.Path) _shapes.Dot(point,r*.22f,road);
		}
	}

	private void Arrow(Vector2 at,Vector2 facing,bool accent)
	{
		float r = Unit;
		var p = at+facing*r*.718f;
		_triangle[0] = p+facing*r*.15f;
		_triangle[1] = p+facing.Rotated(Pi*.69f)*r*.186f;
		_triangle[2] = p+facing.Rotated(-Pi*.69f)*r*.186f;
		DrawCircle(p,r*.203f,Ink,true,-1,true);
		DrawColoredPolygon(_triangle,accent?Gold:Paper);
	}

	private void Picture(Vector2 center,Texture2D texture,float side,Color tone)
	{
		float factor = side/Max(texture.GetWidth(),texture.GetHeight());
		var size = texture.GetSize()*factor;
		DrawTextureRect(texture,new(center-size*.5f,size),false,tone);
	}
}
