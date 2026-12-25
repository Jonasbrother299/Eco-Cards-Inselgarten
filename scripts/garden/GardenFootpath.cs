using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

// Work in the board's XZ plane, including when the island itself is turned.
// The bridge uses its real transform, not a second, guessed grid tile.
internal sealed class GardenFootpath
{
	internal readonly record struct Fixture(Vector2 Center,GardenTool Tool,Vector2 Forward)
	{
		public bool Blocks(Vector2 here)
		{
			Vector2 d = here-Center;
			if (d.LengthSquared()>1.42f) return false;
			float side = -d.Cross(Forward);
			float depth = d.Dot(Forward);
			return Tool switch
			{
				GardenTool.Birch => d.LengthSquared()<.46f*.46f,
				GardenTool.Bench => Abs(side)<1.02f && depth>-.58f && depth<.53f,
				GardenTool.Well => d.LengthSquared()<.957f*.957f,
				GardenTool.Arbor => Abs(Abs(side)-.766f)<.266f && Abs(depth)<.502f,
				GardenTool.Lantern => (side-.38f)*(side-.38f)+depth*depth<.386f*.386f,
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
			if (obj.Tool!=GardenTool.Birch && !obj.Rotates) continue;
			float turn = obj.Turn*Pi/3;
			_fixtures.Add(new(Point(cell),obj.Tool,new(Sin(turn),Cos(turn))));
		}
	}

	public Vector2 Point(HexCoord cell) => _origin + new Vector2(1.5f*cell.Q,Sqrt(3f)*(cell.R+cell.Q*.5f))*_size;

	private HexCoord Nearest(Vector2 p)
	{
		var d = (p-_origin)/_size;
		float q = d.X/1.5f;
		return GardenPlan.Nearest(q,d.Y/Sqrt(3f)-q*.5f);
	}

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
			if (item.Tool!=GardenTool.Bench) continue;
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
		if (!_plan.At(cell).Path) return Footing.Grass;
		var offset = here-Point(cell);
		if (offset.LengthSquared()<.196f) return Footing.Rock;
		int exits = _plan.Exits(cell);
		for (int i=0;i<6;i++)
		{
			if ((exits&(1<<i))==0) continue;
			var direction = (Point(HexDirections.GetNeighbor(cell,i))-Point(cell)).Normalized();
			if (offset.Dot(direction)>0 && Abs(offset.Cross(direction))<.364f) return Footing.Rock;
		}
		return Footing.Grass;
	}
}
