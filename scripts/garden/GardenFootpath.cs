using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

// Work in the board's XZ plane, including when the island itself is turned.
// The bridge uses its real transform, not a second, guessed grid tile.
internal sealed class GardenFootpath
{
	internal readonly record struct Fixture(Vector2 Center,GardenTool Tool,Vector2 Forward,bool Link=false)
	{
		public bool Blocks(Vector2 here)
		{
			Vector2 d = here-Center;
			if (d.LengthSquared()>1.88f) return false;
			float side = -d.Cross(Forward);
			float depth = d.Dot(Forward);
			if (Link)
			{
				float width=Tool switch { GardenTool.Fence=>.222f,GardenTool.Hedge=>.45f,_=>.671f };
				return Abs(side)<width && Abs(depth)<1.092f;
			}
			return Tool switch
			{
				GardenTool.Birch or GardenTool.Apple or GardenTool.Cherry or GardenTool.Maple or
					GardenTool.Willow => d.LengthSquared()<.46f*.46f,
				GardenTool.Fir => d.LengthSquared()<.65f*.65f,
				GardenTool.Currant or GardenTool.Hydrangea or GardenTool.Tomato => d.LengthSquared()<.57f*.57f,
				GardenTool.Hedge => d.LengthSquared()<.52f*.52f,
				GardenTool.Garland or GardenTool.Fence => d.LengthSquared()<.26f*.26f,
				GardenTool.Windmill => d.LengthSquared()<.44f*.44f,
				GardenTool.Firepit => d.LengthSquared()<.66f*.66f,
				GardenTool.Swing => Abs(side)<1.01f && Abs(depth)<.702f,
				GardenTool.Pavilion => Abs(Abs(side)-.679f)<.249f && Abs(Abs(depth)-.63f)<.249f,
				GardenTool.Greenhouse => Abs(side)<.942f && Abs(depth)<.897f,
				GardenTool.Footbridge => Abs(Abs(side)-.538f)<.196f && Abs(depth)<.87f,
				GardenTool.Pond or GardenTool.Lily or GardenTool.Reeds => d.LengthSquared()<.876f*.876f,
				GardenTool.Spout or GardenTool.Waterwheel or GardenTool.Jet or GardenTool.Spring =>
					d.LengthSquared()<.724f*.724f,
				GardenTool.Bench => Abs(side)<1.02f && depth>-.58f && depth<.53f,
				GardenTool.Well => d.LengthSquared()<.957f*.957f,
				GardenTool.Arbor => Abs(Abs(side)-.766f)<.266f && Abs(depth)<.502f,
				// Both the timber post and the swinging shade reach eye level.
				GardenTool.Lantern => (side-.38f)*(side-.38f)+depth*depth<.386f*.386f ||
					(side+.23f)*(side+.23f)+depth*depth<.482f*.482f,
				_ => false
			};
		}
	}

	private readonly Vector2 _bridge;
	private readonly Vector2 _origin;
	private readonly GardenPlan _plan;
	private readonly float _span, _size;
	private readonly List<Fixture> _fixtures = new();
	public Vector2 Forward { get; }
	private static Vector2 Flat(Vector3 p) => new(p.X,p.Z);
	public Vector2 Start => _bridge - Forward*Max(0,_span-.56f);

	public GardenFootpath(GardenPlan plan, float size, Vector2 center, Transform3D bridge, float span)
	{
		_size = size;
		_origin = center;
		_plan = plan;
		_bridge = Flat(bridge.Origin);
		_span = span;
		Forward = Flat(bridge.Basis.Z).Normalized();
		foreach (var cell in GardenPlan.Fields)
		{
			var obj = plan.At(cell);
			if (obj.Tool is <=GardenTool.Mushroom or GardenTool.Stones or GardenTool.Boardwalk or
				GardenTool.Channel or GardenTool.Pumpkin or GardenTool.Strawberry or
				>=GardenTool.Lavender and <=GardenTool.Daisy or GardenTool.Lupin or GardenTool.Fern) continue;
			float turn = obj.Turn*Pi/3;
			var o = Point(cell);
			_fixtures.Add(new(o,obj.Tool,new(Sin(turn),Cos(turn))));
			// Include the full width of the shared edge of two ponds.
			if (!obj.Pool && obj.Tool is not (GardenTool.Fence or GardenTool.Hedge)) continue;
			for (int edge=0;edge<3;edge++)
			{
				var other = HexDirections.GetNeighbor(cell,edge);
				if (obj.Pool ? !plan.At(other).Pool : plan.At(other).Tool!=obj.Tool) continue;
				var end = Point(other);
				_fixtures.Add(new(o.Lerp(end,.5f),obj.Tool,(end-o).Normalized(),true));
			}
		}
	}

	public Vector2 Point(HexCoord cell) => _origin + new Vector2(1.5f*cell.Q,Sqrt(3f)*(cell.R+cell.Q*.5f))*_size;

	private HexCoord Nearest(Vector2 p)
	{
		var d = (p-_origin)/_size;
		float q = d.X/1.5f;
		return GardenPlan.Nearest(q,d.Y/Sqrt(3f)-q*.5f);
	}

	// Try the front of the selected object first. Check the entire sight
	// line as well as the landing point: a physically legal spot immediately
	// behind a lamp shade is not a useful way to begin a walk.
	public bool Approach(Vector2 target,out Vector2 origin)
	{
		var piece = _plan.At(Nearest(target));
		Vector2 front = Vector2.Down.Rotated(-piece.Turn*Pi/3);
		bool bench = piece.Seat;
		float distance = bench ? 1.777f : 2.519f;
		for (int ring=0;ring<2;ring++)
		{
			for (int j=0;j<12;j++)
			{
				Vector2 v = front.Rotated(Pi/6*(j%2==0?1:-1)*((j+1)/2));
				Vector2 p = target+v*distance;
				if (!Safe(p) || !Sight(p,target)) continue;
				var seat = Bench(p);
				if (bench && (seat==null || seat.Value.Center.DistanceSquaredTo(target)>.01f)) continue;
				origin = p;
				return true;
			}
			distance *= .73f;
		}
		origin = Start;
		return false;
	}

	private bool Sight(Vector2 origin,Vector2 target)
	{
		var side = (target-origin).Normalized().Orthogonal()*.22f;
		for (int k=0;k<12;k++)
		{
			Vector2 p = origin.Lerp(target,k/12f);
			if (p.DistanceSquaredTo(_origin)<1.17f) return false;
			foreach (var item in _fixtures)
			{
				if (item.Center.DistanceSquaredTo(target)<.01f ||
					item.Center.DistanceSquaredTo(p)>2.25f) continue;
				if (item.Blocks(p) || item.Blocks(p+side) || item.Blocks(p-side)) return false;
			}
		}
		return true;
	}

	public bool AtMill(Vector2 p) => OnDeck(p,out var z) && z<=-_span+2.35f;

	public bool OnDeck(Vector2 p,out float z)
	{
		var delta = p-_bridge;
		z = delta.Dot(Forward);
		return _span>0 && z>=-_span+.12f && z<=_span+.62f && Abs(delta.Cross(Forward))<.754f;
	}

	private bool Island(Vector2 p)
	{
		var c = Nearest(p);
		return Max(Abs(c.Q),Max(Abs(c.R),Abs(c.Q+c.R)))<=GardenPlan.Radius;
	}

	public bool Safe(Vector2 p)
	{
		if (!OnDeck(p,out _) && (!Island(p) || !Island(p+Vector2.Right*.252f) ||
			!Island(p+Vector2.Left*.252f) || !Island(p+Vector2.Up*.252f) || !Island(p+Vector2.Down*.252f))) return false;
		if (p.DistanceSquaredTo(_origin)<1.012f) return false;
		foreach (var obstacle in _fixtures)
			if (obstacle.Blocks(p)) return false;
		return true;
	}

	public Vector2 Move(Vector2 here,Vector2 delta)
	{
		// Respect narrow obstacles even during a slow frame. Try the axes
		// separately so a trunk lets the walker slide past its edge.
		int steps = Max(1,CeilToInt(delta.Length()/.087f));
		var d = delta/steps;
		for (int i=0;i<steps;i++)
		{
			var next = here+d;
			if (Safe(next)) here=next;
			else if (Safe(new(next.X,here.Y))) here.X=next.X;
			else if (Safe(new(here.X,next.Y))) here.Y=next.Y;
		}
		return here;
	}

	public Fixture? Bench(Vector2 here)
	{
		float best = 2.084f*2.084f;
		Fixture? seat = null;
		foreach (var item in _fixtures)
		{
			if (item.Tool is not (GardenTool.Bench or GardenTool.Swing)) continue;
			float d = item.Center.DistanceSquaredTo(here);
			if (d>=best) continue;
			seat = item;
			best = d;
		}
		return seat;
	}

	public Footing Ground(Vector2 here)
	{
		if (OnDeck(here,out var z) && z<=_span) return Footing.Deck;
		var cell = Nearest(here);
		var piece = _plan.At(cell);
		if (!piece.Path) return Footing.Grass;
		var surface = piece.Timber ? Footing.Deck : Footing.Rock;
		var offset = here-Point(cell);
		if (offset.LengthSquared()<(piece.Timber ? .381f : .196f)) return surface;
		if (piece.Tool==GardenTool.Footbridge)
		{
			var v = offset.Rotated(piece.Turn*Pi/3);
			if (Abs(v.X)<.531f && Abs(v.Y)<.973f) return Footing.Deck;
		}
		int exits = _plan.Exits(cell);
		for (int i=0;i<6;i++)
		{
			if ((exits&(1<<i))==0) continue;
			var direction = (Point(HexDirections.GetNeighbor(cell,i))-Point(cell)).Normalized();
			if (offset.Dot(direction)<=0) continue;
			bool boards = piece.Timber || _plan.At(HexDirections.GetNeighbor(cell,i)).Timber;
			if (Abs(offset.Cross(direction))<(boards?.419f:.364f))
				return boards ? Footing.Deck : Footing.Rock;
		}
		return Footing.Grass;
	}
}
