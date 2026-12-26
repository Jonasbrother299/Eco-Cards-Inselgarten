using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

// Work in the board's XZ plane, including when the island itself is turned.
// The bridge uses its real transform, not a second, guessed grid tile.
internal sealed class GardenFootpath
{
	// The same anchors are used when baking the pavilion and pergola.
	// Keep the posts between the six spokes, including diagonal paths.
	internal const float PostX=.541f, PostZ=.769f;
	internal readonly record struct Fixture(Vector2 Center,GardenTool Tool,Vector2 Forward,bool Link=false,float HalfLength=1.092f, float Crossing=0)
	{
		public bool Blocks(Vector2 here)
		{
			Vector2 d = here-Center;
			if (d.LengthSquared()>1.88f) return false;
			float side = -d.Cross(Forward);
			float depth = d.Dot(Forward);
			if (Link)
			{
				float width=Tool switch { GardenTool.Fence=>.222f,GardenTool.Wall=>.321f,GardenTool.Hedge=>.45f,_=>.671f };
				return Abs(side)<width && Abs(depth)<HalfLength;
			}
			return Tool switch
			{
				GardenTool.Birch or GardenTool.Apple or GardenTool.Cherry or GardenTool.Maple or
					GardenTool.Willow or GardenTool.Magnolia => d.LengthSquared()<.46f*.46f,
				GardenTool.Fir or GardenTool.Lemon => d.LengthSquared()<.65f*.65f,
				GardenTool.Currant or GardenTool.Hydrangea or GardenTool.Tomato => d.LengthSquared()<.57f*.57f,
				GardenTool.Hedge => d.LengthSquared()<.52f*.52f,
				GardenTool.Garland or GardenTool.Fence => d.LengthSquared()<.26f*.26f,
				GardenTool.Windmill => d.LengthSquared()<.44f*.44f,
				GardenTool.Arcade => Abs(Abs(side)-.821f)<.296f && Abs(depth)<.559f,
				GardenTool.Townhouse or GardenTool.Cafe or GardenTool.Bakery or GardenTool.Florist =>
					Abs(side)<1.001f && Abs(depth)<.941f,
				GardenTool.Clocktower => Abs(side)<.851f && Abs(depth)<.837f,
				GardenTool.FlowerCart => Abs(side)<1.056f && Abs(depth)<.773f,
				GardenTool.Bistro => Abs(side)<.815f && Abs(depth)<1.029f,
				GardenTool.Windtower => d.LengthSquared()<.925f*.925f ||
					Abs(side)<1.296f && depth>.63f && depth<1.097f,
				GardenTool.Beacon => d.LengthSquared()<.805f*.805f,
				GardenTool.Seabench => Abs(side)<.796f && depth>-.524f && depth<.453f,
				GardenTool.Firepit => d.LengthSquared()<.66f*.66f,
				GardenTool.Swing => Abs(side)<1.01f && Abs(depth)<.702f,
				GardenTool.Cottage => Abs(side)<1.017f && Abs(depth)<.919f,
				GardenTool.Market => Abs(side)<1.032f && Abs(depth)<.77f,
				GardenTool.Wall => d.LengthSquared()<.453f*.453f,
				GardenTool.Vine => Abs(side)<1.02f && Abs(depth)<.44f,
				GardenTool.Raised => Abs(side)<.95f && Abs(depth)<.798f,
				GardenTool.Rose => d.LengthSquared()<.673f*.673f,
				GardenTool.Parasol => d.LengthSquared()<.873f*.873f,
				GardenTool.Gate => Abs(Abs(side)-.775f)<.278f && Abs(depth)<.813f,
				GardenTool.Pavilion or GardenTool.Pergola => new Vector2(Abs(side)-PostX,Abs(depth)-PostZ)
					.LengthSquared()<.259f*.259f,
				GardenTool.Greenhouse => Abs(side)<.942f && Abs(depth)<.897f,
				GardenTool.Footbridge => Abs(Abs(side)-.538f)<.196f && Abs(depth)<.87f,
				GardenTool.Pond or GardenTool.Lily or GardenTool.Reeds or
					GardenTool.Iris or GardenTool.Lotus or GardenTool.Marigold => d.LengthSquared()<.876f*.876f,
				GardenTool.Spout or GardenTool.Waterwheel or GardenTool.Jet or GardenTool.Spring =>
					d.LengthSquared()<.724f*.724f,
				GardenTool.Bench => Abs(side)<1.02f && depth>-.58f && depth<.53f,
				GardenTool.Well => d.LengthSquared()<.957f*.957f,
				GardenTool.Arbor => new Vector2(Abs(side)-.766f,Max(Abs(depth)-.23f,0f))
					.LengthSquared()<.158f*.158f,
				// Both the timber post and the swinging shade reach eye level.
				GardenTool.Lantern => (side-.38f)*(side-.38f)+depth*depth<.386f*.386f ||
					(side+.23f)*(side+.23f)+depth*depth<.482f*.482f,
				_ => false
			};
		}
	}

	private static readonly Vector2[] Corners={
		Vector2.Right,Vector2.FromAngle(-Pi/3),Vector2.FromAngle(-2*Pi/3),
		Vector2.Left,Vector2.FromAngle(2*Pi/3),Vector2.FromAngle(Pi/3)
	};
	internal static Vector2 Corner(int edge,float size) => Corners[edge]*size;

	internal static bool OnJoint(Vector2 point,float size,int mask,float radius)
	{
		for (int i=0;i<6;i++)
			if ((mask & (1<<i))!=0 && point.DistanceSquaredTo(Corner(i,size))<radius*radius) return true;
		return false;
	}

	private readonly Dictionary<HexCoord,int> _joints=new();
	private readonly Vector2 _bridge;
	private readonly Vector2 _origin;
	private readonly GardenPlan _plan;
	private readonly float _span, _size;
	private readonly List<Fixture> _fixtures = new();
	private readonly List<Fixture> _docks=new();
	private readonly List<Vector2> _crossings=new();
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
			if (obj.Terrace && plan.DeckJoints(cell) is >0 and var joints) _joints[cell]=joints;
			if (obj.Tool is <=GardenTool.Mushroom or GardenTool.Stones or GardenTool.Boardwalk or GardenTool.Plaza or
				GardenTool.Channel or GardenTool.Pumpkin or GardenTool.Strawberry or
				>=GardenTool.Lavender and <=GardenTool.Daisy or GardenTool.Lupin or GardenTool.Fern or
				>=GardenTool.Daffodil and <=GardenTool.Peony or >=GardenTool.Wheat and <=GardenTool.Mint) continue;
			float turn = obj.Turn*Pi/3;
			var o = Point(cell);
			if (obj.Quay)
			{
				var dock=Landing(cell,obj);
				_docks.Add(dock);
				if (dock.Crossing>0)
				{
					_crossings.Add(_origin+dock.Forward*GardenVoyage.Radius);
					_fixtures.Add(dock with { Tool=GardenTool.Seabench, Center=o+dock.Forward*dock.Crossing, Forward=-dock.Forward });
				}
				else if (obj.Tool is GardenTool.Seabench or GardenTool.Beacon)
					_fixtures.Add(dock with { Center=o+dock.Forward*GardenShore.Distance(obj.Tool) });
				continue;
			}
			_fixtures.Add(new(o,obj.Tool,new(Sin(turn),Cos(turn))));
			// Include the full width of the shared edge of two ponds.
			if (!obj.Pool && !obj.Border) continue;
			for (int edge=0;edge<3;edge++)
			{
				var other = HexDirections.GetNeighbor(cell,edge);
				var adjacent=plan.At(other);
				if (obj.Pool ? !adjacent.Pool : !obj.Railing(adjacent,edge)) continue;
				var start=o+obj.Socket(edge);
				var end=Point(other)+adjacent.Socket(edge+3);
				var fence=obj.Tool==GardenTool.Gate ? adjacent.Tool : obj.Tool;
				_fixtures.Add(new(start.Lerp(end,.5f),fence,(end-start).Normalized(),true,start.DistanceTo(end)*.5f+.01f));
			}
		}
	}

	public Vector2 Point(HexCoord cell) => _origin + new Vector2(1.5f*cell.Q,Sqrt(3f)*(cell.R+cell.Q*.5f))*_size;

	internal GardenPiece Piece(HexCoord p) => _plan.At(p);

	internal HexCoord Nearest(Vector2 p)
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
		var cell=Nearest(target);
		var piece = _plan.At(cell);
		if (piece.Quay)
		{
			origin=target+GardenShore.Forward(cell)*.544f;
			return Safe(origin);
		}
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

	private Fixture Landing(HexCoord p,GardenPiece piece) =>
		new(Point(p),piece.Tool,GardenShore.Forward(p),Crossing:piece.Drawbridge?GardenSpan.At(p).Seat:0);

	internal Fixture? Wharf(HexCoord p)
	{
		if (!GardenShore.Free(p) || !_plan.At(p).Quay) return null;
		return Landing(p,_plan.At(p));
	}

	// A slip has a narrow gangway to the left of the boat. Test in local
	// metres, with a small inset for the rope, posts and roof supports.
	internal Fixture? Dock(Vector2 p)
	{
		foreach (var item in _docks)
		{
			var delta=p-item.Center;
			float z=delta.Dot(item.Forward);
			if (z<0) continue;
			float x=delta.Cross(item.Forward);
			if (item.Crossing>0)
			{
				if (z<item.Crossing && Abs(x)<(z<2.64f?.346f:.421f)) return item;
				continue;
			}
			if (z>3.491f) continue;
			if (item.Tool is GardenTool.Skiff or GardenTool.Boathouse)
			{
				if (z<=1.2f ? x>-(z>.933f?.566f:.351f) && x<.341f :
					x>-.63f && x<-.236f) return item;
			}
			else
			{
				float end=item.Tool==GardenTool.Pier?3.175f:item.Tool==GardenTool.Seabench?3.026f:3.475f;
				if (z<end && Abs(x)<(z<1.613f?.351f:.654f)) return item;
			}
		}
		return null;
	}

	// Look over a raised leaf even if the user orbits around the boat.
	// Depend only on position, so scrubbing or restoring a photo gives
	// exactly the same view. Close pairs hold the camera up between them.
	internal float Lift(Vector2 boat)
	{
		float nearest=6.436f*6.436f;
		foreach (var centre in _crossings)
			nearest=Min(nearest,centre.DistanceSquaredTo(boat));
		return nearest>=6.436f*6.436f ? 0f : 1f-SmoothStep(2.162f,6.436f,Sqrt(nearest));
	}

	private bool Island(Vector2 p)
	{
		var c = Nearest(p);
		return Max(Abs(c.Q),Max(Abs(c.R),Abs(c.Q+c.R)))<=GardenPlan.Radius;
	}

	public bool Safe(Vector2 p)
	{
		if (!OnDeck(p,out _) && (!Island(p) || !Island(p+Vector2.Right*.252f) ||
			!Island(p+Vector2.Left*.252f) || !Island(p+Vector2.Up*.252f) || !Island(p+Vector2.Down*.252f)) &&
			!Dock(p).HasValue) return false;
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
			else if (Dock(here) is { Crossing:>0 } span)
			{
				// Slide along these rails in bridge coordinates. A world
				// axis would push the walker sideways at a diagonal seat.
				Vector2 tangent=span.Forward.Orthogonal();
				float side=(here-span.Center).Dot(tangent);
				float advance=d.Dot(span.Forward);
				var along=here+span.Forward*advance;
				if (advance<0 && (along-span.Center).Dot(span.Forward)<2.64f)
					along+=tangent*(Clamp(side,-.345f,.345f)-side);
				if (Safe(along)) here=along;
				var cross=here+tangent*d.Dot(tangent);
				if (Safe(cross)) here=cross;
			}
			else if (Safe(new(next.X,here.Y))) here.X=next.X;
			else if (Safe(new(here.X,next.Y))) here.Y=next.Y;
		}
		return here;
	}

	// Evaluate once on a clock strike. A row of towers shares one
	// sound source and the nearest bell determines its volume.
	internal float BellLevel(Vector2 here)
	{
		float distance=8.21f;
		foreach (var item in _fixtures)
			if (item.Tool==GardenTool.Clocktower) distance=Min(distance,item.Center.DistanceTo(here));
		return 1-SmoothStep(1.353f,8.21f,distance);
	}

	public Fixture? Bench(Vector2 here)
	{
		float best = 2.084f*2.084f;
		Fixture? seat = null;
		foreach (var item in _fixtures)
		{
			if (item.Tool is not (GardenTool.Bench or GardenTool.Swing or GardenTool.Parasol or GardenTool.Bistro or GardenTool.Seabench)) continue;
			float d = item.Center.DistanceSquaredTo(here);
			if (d>=best) continue;
			seat = item;
			best = d;
		}
		return seat;
	}

	public Footing Ground(Vector2 here) => Ground(here,Dock(here).HasValue);
	internal Footing Ground(Vector2 here,bool dock)
	{
		if (OnDeck(here,out var z) && z<=_span || dock) return Footing.Deck;
		var cell = Nearest(here);
		var piece = _plan.At(cell);
		if (piece.Square) return Footing.Rock;
		if (!piece.Path && !piece.HasDoor) return Footing.Grass;
		var surface = piece.Timber ? Footing.Deck : Footing.Rock;
		var offset = here-Point(cell);
		if (piece.Path && offset.LengthSquared()<(piece.Timber ? .381f : .196f)) return surface;
		if (piece.Tool==GardenTool.Footbridge)
		{
			var v = offset.Rotated(piece.Turn*Pi/3);
			if (Abs(v.X)<.531f && Abs(v.Y)<.973f) return Footing.Deck;
		}
		if (_joints.TryGetValue(cell,out int mask) && OnJoint(offset,_size,mask,.414f)) return Footing.Deck;
		int exits = _plan.Paving(cell);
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
