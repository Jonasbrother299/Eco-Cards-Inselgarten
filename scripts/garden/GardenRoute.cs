using System;
using System.Collections.Generic;
using static GardenTool;

// Each stop is a promise to the player. A partial solution never reaches
// the garden. While planning, all edits live in this small immutable copy.
internal sealed class GardenRoute
{
	internal static readonly GardenTool[] Materials={Stones,Boardwalk,Channel,Fence,Wall,Hedge,Garland,Plaza};
	internal GardenPlan Plan { get; private set; }
	internal readonly List<HexCoord> Cells=new();
	internal int Bridges { get; private set; }
	internal int Gates { get; private set; }
	internal int Changes { get; private set; }
	internal bool Valid => Cells.Count>0;
	internal bool CanBuild => Valid && Changes>0;
	internal enum Problem { None, Invalid, Oak, Blocked, Door, Unreachable, Repeat }
	internal Problem Error { get; private set; }

	internal static GardenRoute Join(GardenPlan source,GardenPiece brush,bool crossings,params HexCoord[] marks)
	{
		GardenRoute Fail(Problem error) => new() {Plan=source,Error=error};
		if (marks==null || marks.Length<2 || Array.IndexOf(Materials,brush.Tool)<0)
			return Fail(Problem.Invalid);
		var route=new GardenRoute {Plan=source};
		brush=brush.Normalized();
		var problem=Stop(source,brush,marks[0],out var previous);
		if (problem!=Problem.None) return Fail(problem);
		for (int i=1;i<marks.Length;i++)
		{
			if (marks[i].Equals(marks[i-1])) return Fail(Problem.Repeat);
			problem=Stop(route.Plan,brush,marks[i],out var next);
			if (problem!=Problem.None) return Fail(problem);
			if (!route.Connect(previous,next,brush,crossings)) return Fail(Problem.Unreachable);
			previous=next;
		}
		foreach (var cell in GardenPlan.Fields)
		{
			var before=source.At(cell);
			var after=route.Plan.At(cell);
			if (after==before) continue;
			route.Changes++;
			if (before.Tool==after.Tool) continue;
			if (after.Tool==Footbridge) route.Bridges++;
			if (after.Tool==Gate) route.Gates++;
		}
		return route;
	}

	// The click on a house means its actual threshold. Old paths, harbours
	// and water features can be destinations. Never replace a building.
	internal static Problem Stop(GardenPlan plan,GardenPiece brush,HexCoord mark,out HexCoord at)
	{
		at=mark;
		if (GardenPlan.IndexOf(mark)<0) return mark.Equals(default)?Problem.Oak:Problem.Invalid;
		var piece=plan.At(mark);
		if (brush.Path && piece.HasDoor)
		{
			int face=piece.Front;
			at=HexDirections.GetNeighbor(mark,face);
			if (GardenPlan.IndexOf(at)<0 || !Surface(brush,plan.At(at)).Open((face+3)%6))
				return Problem.Door;
			return Problem.None;
		}
		return Surface(brush,piece).Tool==Erase ? Problem.Blocked : Problem.None;
	}

	private static GardenPiece Surface(GardenPiece brush,GardenPiece old)
	{
		if (old.Tool==Erase) return old.Rim==0 ? brush : brush with { Rim=old.Rim };
		bool reuse=brush.Tool switch
		{
			Stones or Boardwalk or Plaza=>old.Path,
			Channel=>old.Water,
			Fence or Wall=>old.Tool==brush.Tool || old.Tool==Gate,
			Garland=>old.Lamp,
			_=>old.Tool==brush.Tool
		};
		if (!reuse) return default;
		return old.Rim!=0 ? old : old with { Rim=brush.Rim };
	}

	private static bool Link(GardenPiece brush,GardenPiece a,GardenPiece b,int edge) => brush.Tool switch
	{
		Stones or Boardwalk or Plaza=>a.Road(b,edge),
		Channel=>GardenWater.Linked(a,b) && !a.Open(edge) && !b.Open((edge+3)%6),
		Garland=>a.Cord(b),
		_=>a.Railing(b,edge)
	};

	private GardenPiece Crossing(GardenPiece brush,HexCoord p,int edge)
	{
		var old=Plan.At(p);
		var rim=old.Rim==0 ? brush.Rim : old.Rim;
		int axis=edge%3;
		if (brush.Path)
		{
			if (old.Tool is not (Channel or Fence or Wall)) return default;
			if (old.Tool==Channel)
			{
				if ((GardenWater.Outlets(Plan,p)&(9<<axis))!=0) return default;
				return new(Footbridge,(axis+1)%3,brush.Tint,rim);
			}
			for (int i=0;i<6;i++)
			{
				var other=Plan.At(HexDirections.GetNeighbor(p,i));
				if (old.Railing(other,i) && (i%3==axis || other.Tool==Gate)) return default;
			}
			return new(Gate,(axis+1)%3,old.Tint,rim);
		}
		// A stream or a fence may only cross a complete, straight road.
		// Reuse its exact axis, so all old exits still lead somewhere.
		if (old.Tool is not (Stones or Boardwalk or Plaza) || brush.Tool is not (Channel or Fence or Wall))
			return default;
		int deck=Plan.Paving(p) switch {9=>0,18=>1,36=>2,_=>-1};
		if (deck<0 || axis==deck) return default;
		return brush.Tool==Channel
			? new(Footbridge,(deck+1)%3,old.Tint,rim)
			: new(Gate,(deck+1)%3,brush.Tint,rim);
	}

	// Keep arrival directions separate so a bend is slightly more
	// expensive than continuing straight. Jump over a crossing in one
	// step. This makes a turn or a dead end on a new bridge impossible.
	private bool Connect(HexCoord start,HexCoord end,GardenPiece brush,bool crossings)
	{
		int size=GardenPlan.Fields.Count;
		int first=6*size,last=GardenPlan.IndexOf(end);
		Span<GardenPiece> pieces=stackalloc GardenPiece[size];
		for (int i=0;i<size;i++) pieces[i]=Surface(brush,Plan.AtIndex(i));
		Span<int> costs=stackalloc int[first+1];
		Span<int> back=stackalloc int[first+1];
		Span<GardenPiece> over=stackalloc GardenPiece[first+1];
		costs.Fill(int.MaxValue);
		costs[first]=0;
		var queue=new PriorityQueue<int,int>(64);
		queue.Enqueue(first,0);
		int target=-1;
		while (queue.TryDequeue(out int key,out int cost))
		{
			if (costs[key]!=cost) continue;
			int at=key==first ? GardenPlan.IndexOf(start) : key/6;
			if (at==last) { target=key; break; }
			var here=GardenPlan.Fields[at];
			for (int edge=0;edge<6;edge++)
			{
				int angle=Math.Abs(key%6-edge);
				if (angle==3 && key!=first) continue;
				var next=HexDirections.GetNeighbor(here,edge);
				int slot=GardenPlan.IndexOf(next);
				if (slot<0) continue;
				int price=cost+(key==first || angle==0 ? 0 : 3);
				GardenPiece across=default;
				var from=pieces[at];
				if (pieces[slot].Tool==Erase)
				{
					if (!crossings) continue;
					across=Crossing(brush,next,edge);
					if (across.Tool==Erase || !Link(brush,from,across,edge)) continue;
					from=across;
					next=HexDirections.GetNeighbor(next,edge);
					slot=GardenPlan.IndexOf(next);
					if (slot<0 || pieces[slot].Tool==Erase) continue;
					price+=15;
				}
				if (!Link(brush,from,pieces[slot],edge)) continue;
				price+=Plan.AtIndex(slot).Tool==Erase ? 10 : 8;
				int id=slot*6+edge;
				if (price>=costs[id]) continue;
				costs[id]=price;
				back[id]=key;
				over[id]=across;
				queue.Enqueue(id,price);
			}
		}
		if (target<0) return false;
		int offset=Cells.Count;
		for (int key=target;key!=first;key=back[key])
		{
			var cell=GardenPlan.Fields[key/6];
			Cells.Add(cell);
			Plan=Plan.Place(cell,pieces[key/6]);
			if (over[key].Tool==Erase) continue;
			var crossing=HexDirections.GetNeighbor(cell,(key+3)%6);
			Cells.Add(crossing);
			Plan=Plan.Place(crossing,over[key]);
		}
		if (offset==0)
		{
			Cells.Add(start);
			Plan=Plan.Place(start,pieces[GardenPlan.IndexOf(start)]);
		}
		Cells.Reverse(offset,Cells.Count-offset);
		return true;
	}
}
