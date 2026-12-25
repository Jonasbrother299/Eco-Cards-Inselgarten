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
	private bool _paths;
	private HashSet<HexCoord> _linked = new();
	private readonly MapShapes _shapes = new();
	private readonly Texture2D[] _art = new Texture2D[10];
	private readonly Vector2[] _triangle = new Vector2[3];
	private static readonly Color[] Beds = { new("a6c58d"),new("b8bf76"),new("dfac6c"),new("d6e5ea") };
	private static readonly Color Lagoon = new("24585c"), Wet = new("388485"), Slate = new("224343");

	private Vector2 Center => new(Size.X*.5f,Size.Y*.5f-25);
	private float Unit => Clamp(Min((Size.Y-314)/16.5f,(Size.X-798)/19.35f),1f,43f);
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
		foreach (var cell in GardenPlan.Fields)
		{
			Vector2 p = Point(cell);
			GardenPiece piece = _plan.At(cell);
			bool selected = cell.Equals(_active);
			var shade = ((cell.Q-cell.R+9)%3)*.035f;
			Color fill = skin.Lightened(shade);
			if (piece.Path) fill = _paths ? (_linked.Contains(cell)?Gold:new("bb9582")) : new("ded3ad");
			else if (_paths) fill=fill.Lerp(Slate,.50f);
			bool hovered = _hovered?.Equals(cell)==true;
			if (hovered) _shapes.Hex(p,r,Colors.White);
			if (selected) _shapes.Hex(p,r,Gold);
			_shapes.Hex(p,r*(selected ? .798f : hovered ? .84f : .942f),selected?Paper:fill);
			if (piece.Tool==GardenTool.Erase)
				_shapes.Dot(p,r*.064f,fill.Darkened(.22f));
			if (piece.Tool==GardenTool.Lantern && _plan.Evening)
				_shapes.Dot(p,r*.628f,new("ffe486"));
		}
		Connections();
		_shapes.Draw(GetCanvasItem());
		// Draw identical textures together so the canvas can batch them.
		for (int i=0;i<10;i++)
		{
			if (i==0)
			{
				Picture(Center,_art[0],r*1.62f,Colors.White);
				continue;
			}
			foreach (var cell in GardenPlan.Fields)
			{
				var piece = _plan.At(cell);
				if ((int)piece.Tool!=i) continue;
				bool hidden = _paths && !piece.Path && !cell.Equals(_active);
				if (_paths && piece.Tool==GardenTool.Stones && !cell.Equals(_active)) continue;
				Picture(Point(cell),_art[i],r*(piece.Rotates?1.33f:1.55f),new(1f,1f,1f,hidden?.36f:1));
			}
		}
		foreach (var cell in GardenPlan.Fields)
		{
			bool selected = cell.Equals(_active);
			var piece = selected && _brush.Rotates ? _brush : _plan.At(cell);
			if (!piece.Rotates || (_paths && !piece.Path && !selected)) continue;
			float angle = piece.Turn*Pi/3;
			Arrow(Point(cell),new(Sin(angle),Cos(angle)),selected);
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
			if (!_plan.At(cell).Path) continue;
			Vector2 point = Point(cell);
			Color color = _paths ? _linked.Contains(cell)?Spruce:new("85412d") : new("9e896d");
			int exits = _plan.Exits(cell);
			for (int i=0;i<3;i++)
				if ((exits&(1<<i))!=0)
					_shapes.Strip(point,Point(HexDirections.GetNeighbor(cell,i)),r*(_paths?.18f:.22f),color);
			if (_paths) _shapes.Dot(point,r*.22f,color);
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
