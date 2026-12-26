using Godot;
using System;
using System.Collections.Generic;
using static Godot.Mathf;

// Store the route and the time of the shot, never a free camera transform.
// Reconstruct the camera relative to the actual garden on import.
internal readonly record struct FlightView(int Shot,HexCoord Selection,float Progress,float Zoom,int Rate,bool Year=false)
{
	internal bool InRange => Shot is >=GardenFlight.Island and <=GardenFlight.Focus &&
		Selection.Q is >=-4 and <=4 && Selection.R is >=-4 and <=4 && Abs(Selection.Q+Selection.R)<=4 &&
		Progress is >=0 and <=1 && Zoom is >=-19 and <=17 && Rate is >=0 and <4;
}

// Work entirely in the island's local frame. Both routes follow connected
// cells. A road may cross a stream, but the two graphs stay independent.
internal sealed class GardenFlight
{
	internal const int Island=0, Trail=1, Stream=2, Focus=3;
	internal readonly record struct Pose(Vector3 Eye,Vector3 Target,float Fov);
	private readonly record struct Obstacle(Vector2 Centre,float Radius,float Height);
	private readonly List<Obstacle> _cover=new();
	private readonly List<HexCoord>[] _routes={new(),new(),new(),new()};
	private readonly Pose[][] _keys=new Pose[4][];
	private readonly float[] _seconds=new float[4];
	private readonly float _size, _focusHeight;
	private readonly bool _crossing;
	private readonly Vector2 _centre;
	private readonly Vector2 _landing;

	internal GardenFlight(GardenPlan plan,float size,HexCoord landing,HexCoord chosen)
	{
		_size=size;
		_landing=Point(landing);
		var subject=plan.At(chosen);
		_centre=Subject(chosen,subject);
		_crossing=subject.Drawbridge;
		_focusHeight=chosen.Equals(default) ? 2.12f : subject.Tool==GardenTool.Beacon ? 2.19f : Height(subject.Tool) switch
		{
			>3f => 1.65f,
			>1.8f => 1.13f,
			_ => subject.Water ? .39f : .65f
		};
		_cover.Add(new(Vector2.Zero,2.52f,5.84f));
		foreach (var cell in GardenPlan.Fields)
		{
			var obj=plan.At(cell);
			float tall=Height(obj.Tool);
			if (tall<=1.5f) continue;
			float radius=tall>3 ? 1.46f : obj.Tool==GardenTool.Lantern ? .67f : 1.09f;
			_cover.Add(new(Subject(cell,obj),radius,tall));
		}
		if (_landing.LengthSquared()>.1f)
			_cover.Add(new(_landing.Normalized()*15.76f,3.55f,7.23f));
		if (plan.At(landing).Path) FindRoute(plan,new[]{landing},Trail);
		var sources=new List<HexCoord>();
		foreach (var cell in GardenPlan.Fields)
			if (plan.At(cell).Source) sources.Add(cell);
		FindRoute(plan,sources,Stream);
		_seconds[Island]=48f;
		_seconds[Focus]=26f;
		_seconds[Trail]=Max(22,(_routes[Trail].Count-1)*4.81f);
		_seconds[Stream]=Max(22,(_routes[Stream].Count-1)*4.81f);
	}

	internal bool Has(int shot) => shot is Island or Focus ||
		(shot is Trail or Stream && _routes[shot].Count>1);
	internal IReadOnlyList<HexCoord> Track(int shot) => _routes[shot];
	internal float Duration(int shot) => _seconds[shot];

	private static float Height(GardenTool tool) => tool switch
	{
		GardenTool.Willow or GardenTool.Birch or GardenTool.Fir => 4.65f,
		GardenTool.Cherry or GardenTool.Apple or GardenTool.Maple => 4.08f,
		GardenTool.Magnolia => 3.64f,
		GardenTool.Lemon => 2.58f,
		GardenTool.Foxglove => 1.87f,
		GardenTool.Wheat => 1.47f,
		GardenTool.Clocktower => 5.26f,
		GardenTool.Townhouse => 3.93f,
		GardenTool.Bakery => 3.44f,
		GardenTool.Cafe => 3.88f,
		GardenTool.Florist or GardenTool.Arcade => 3.21f,
		GardenTool.FlowerCart => 2.45f,
		GardenTool.Bistro => 1.42f,
		GardenTool.Beacon => 4.65f,
		GardenTool.Windtower => 3.98f,
		GardenTool.Boathouse => 2.93f,
		GardenTool.Iris => 1.69f,
		GardenTool.Cottage => 3.32f,
		GardenTool.Pergola or GardenTool.Pavilion or GardenTool.Windmill or GardenTool.Arbor => 2.94f,
		GardenTool.Parasol or GardenTool.Market or GardenTool.Greenhouse or GardenTool.Swing or GardenTool.Garland => 2.54f,
		GardenTool.Well or GardenTool.Lantern or GardenTool.Waterwheel => 2.19f,
		GardenTool.Gate or GardenTool.Vine or GardenTool.Sunflower => 1.76f,
		_ => 1f
	};

	private Vector2 Point(HexCoord p) => new Vector2(1.5f*p.Q,Sqrt(3f)*(p.R+.5f*p.Q))*_size;
	private Vector2 Subject(HexCoord p,GardenPiece item) => item.Quay ?
		Point(p)+GardenShore.Forward(p)*(item.Drawbridge ? GardenSpan.At(p).Mid : GardenShore.Distance(item.Tool)) : Point(p);

	private static Vector3 Above(Vector2 xy,float y) => new(xy.X,y,xy.Y);

	// Breadth first from the pier or all springs together. In a cycle the
	// first predecessor wins. Retracing it can never cross an unwatered gap.
	private void FindRoute(GardenPlan plan,IEnumerable<HexCoord> starts,int shot)
	{
		var from=new Dictionary<HexCoord,HexCoord>();
		var queue=new Queue<HexCoord>();
		foreach (var p in starts) { from.Add(p,p); queue.Enqueue(p); }
		if (queue.Count==0) return;
		var last=queue.Peek();
		while (queue.TryDequeue(out var here))
		{
			last=here;
			int exits=shot==Stream ? GardenWater.Outlets(plan,here) : plan.Exits(here);
			for (int edge=0;edge<6;edge++)
			{
				if ((exits&(1<<edge))==0) continue;
				var next=HexDirections.GetNeighbor(here,edge);
				if (from.TryAdd(next,here)) queue.Enqueue(next);
			}
		}
		var route=_routes[shot];
		route.Add(last);
		while (!from[last].Equals(last)) { last=from[last]; route.Add(last); }
		route.Reverse();
	}

	// Choose one side for the entire track. Looking across each bend from
	// a steady direction avoids a 60-degree pan on every change of heading.
	private float Angle(List<HexCoord> route)
	{
		float result=0, lowest=float.MaxValue;
		for (int j=0;j<16;j++)
		{
			float angle=Pi*.25f+j*Tau/16;
			var direction=Vector2.FromAngle(angle);
			float cost=0;
			foreach (var cell in route)
			{
				var target=Point(cell);
				foreach (var tree in _cover)
				{
					var delta=tree.Centre-target;
					float along=delta.Dot(direction);
					if (along<=.2f || along>6.35f) continue;
					float overlap=tree.Radius+.39f-Abs(delta.Cross(direction));
					cost+=Max(0,overlap)*Max(0,tree.Height+.38f-along*.712f);
				}
			}
			if (cost<lowest) { lowest=cost; result=angle; }
		}
		return result;
	}

	private Vector2 Follow(List<HexCoord> path,float phase)
	{
		float t=(.5f-.5f*Cos(phase))*(path.Count-1);
		int a=Min(FloorToInt(t),path.Count-2);
		return Point(path[a]).CubicInterpolate(Point(path[a+1]),Point(path[Max(0,a-1)]),
			Point(path[Min(a+2,path.Count-1)]),t-a);
	}

	private Pose Key(int shot,float phase,float angle)
	{
		float turn=Pi*.25f+phase;
		Vector2 centre;
		float radius, rise, height, fov;
		if (shot==Island)
		{
			centre=Vector2.Zero;
			radius=14.85f+.71f*Sin(2*phase);
			rise=8.24f+1.49f*Cos(2*phase-.67f);
			height=1.27f;
			fov=56f+1.75f*Sin(phase);
		}
		else if (shot==Focus)
		{
			centre=_centre;
			radius=3.12f+1.09f*_focusHeight;
			rise=2.27f+.82f*_focusHeight+.34f*Cos(2*phase);
			height=_focusHeight;
			fov=48f;
			if (_crossing)
			{
				radius=6.04f;
				rise=5.873f+.731f*Cos(2*phase);
				height=.87f;
				fov=58;
			}
		}
		else
		{
			centre=Follow(_routes[shot],phase);
			turn=angle+.41f*Sin(phase);
			radius=4.83f+.29f*Cos(phase);
			rise=3.87f+.6f*Sin(phase);
			height=shot==Stream?.36f:.59f;
			fov=54f;
		}
		var eye=centre+Vector2.FromAngle(turn)*radius;
		foreach (var obstacle in _cover)
		{
			float d=obstacle.Centre.DistanceTo(eye);
			if (d>obstacle.Radius+1.4f) continue;
			float margin=1-SmoothStep(obstacle.Radius,obstacle.Radius+1.4f,d);
			rise=Max(rise,(obstacle.Height+.44f)*margin);
		}
		return new(Above(eye,rise),Above(centre,height),fov);
	}

	// Sample a closed loop once. Anticipate crowns instead of pushing the
	// lens out of them in one frame. A forward and reverse pass around two
	// laps bounds the climb across the time slider's wrap point as well.
	private Pose[] Prepare(int shot)
	{
		float angle=shot is Trail or Stream ? Angle(_routes[shot]) : 0;
		int n=CeilToInt(Duration(shot)*7);
		float limit=Duration(shot)*1.19f/n;
		var keys=new Pose[n];
		for (int i=0;i<n;i++) keys[i]=Key(shot,Tau*i/n,angle);
		float y=0;
		for (int t=0;t<4*n;t++)
		{
			int i=t<2*n ? t%n : n-1-t%n;
			var p=keys[i];
			var location=p.Eye;
			location.Y=y=Max(location.Y,y-limit);
			keys[i]=p with { Eye=location };
		}
		return keys;
	}

	// Interpolation works from normalized playhead time instead of accumulated
	// transforms. Scrubbing to the same point gives the same photograph.
	internal Pose Frame(int shot,float progress)
	{
		if (!Has(shot)) shot=Island;
		var frames=_keys[shot]??=Prepare(shot);
		int n=frames.Length;
		float t=PosMod(progress,1f)*n;
		int a=Min(FloorToInt(t),n-1);
		float u=t-a;
		var key=frames[a];
		var next=frames[(a+1)%n];
		var prev=frames[(a-1+n)%n];
		var last=frames[(a+2)%n];
		return new(
			key.Eye.CubicInterpolate(next.Eye,prev.Eye,last.Eye,u),
			key.Target.CubicInterpolate(next.Target,prev.Target,last.Target,u),
			Lerp(key.Fov,next.Fov,u));
	}
}
