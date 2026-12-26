using Godot;
using System;
using System.Collections.Generic;

// Coordinates are offsets from a chosen pivot. A gap is transparent, even
// in replace mode. The captured group has no weather, origin or slot number.
internal sealed class GardenGroup
{
	private readonly Dictionary<HexCoord,GardenPiece> _members=new();
	internal int Count => _members.Count;
	internal int Radius { get; private set; }
	internal GardenPiece At(HexCoord offset) => _members.GetValueOrDefault(offset);
	internal GardenPiece At(HexCoord target,HexCoord cell) => At(new(cell.Q-target.Q,cell.R-target.R));
	internal static int Range(HexCoord p) => Math.Max(Math.Max(Math.Abs(p.Q),Math.Abs(p.R)),Math.Abs(p.Q+p.R));
	internal static int Distance(HexCoord a,HexCoord b) => Range(new(a.Q-b.Q,a.R-b.R));
	private void Add(HexCoord p,GardenPiece piece)
	{
		if (piece.Empty) return;
		_members.Add(p,piece);
		Radius=Math.Max(Radius,Range(p));
	}

	internal static GardenGroup Capture(GardenPlan from,HexCoord centre,int radius)
	{
		if (radius is <1 or >2) throw new ArgumentOutOfRangeException(nameof(radius));
		var captured=new GardenGroup();
		foreach (var cell in GardenPlan.Fields)
		{
			if (Distance(cell,centre)>radius) continue;
			captured.Add(new(cell.Q-centre.Q,cell.R-centre.R),from.At(cell));
		}
		return captured;
	}

	internal GardenGroup Rotate() => Transform(false);
	internal GardenGroup Mirror() => Transform(true);
	private GardenGroup Transform(bool mirror)
	{
		var next=new GardenGroup();
		foreach (var (p,member) in _members)
		{
			var moved=mirror ? new HexCoord(-p.Q,p.Q+p.R) : new HexCoord(p.Q+p.R,-p.Q);
			int orientation=mirror ? -member.Turn : member.Turn+1;
			next.Add(moved,(member with { Turn=orientation }).Normalized());
		}
		return next;
	}

	// Reuse the versioned piece codec and two-file recovery of GardenSlot.
	// The relative centre is stored one row beyond the largest possible
	// motif because (0,0) in an actual garden always belongs to the oak.
	private static readonly HexCoord CentreKey=new(0,3);
	private GardenPlan _packed;
	internal GardenPlan Pack()
	{
		if (_packed!=null) return _packed;
		var result=new GardenPlan();
		foreach (var (p,piece) in _members)
			result=result.Place(p.Equals(default)?CentreKey:p,piece,relative:true);
		return _packed=result;
	}

	internal static GardenGroup Open(GardenPlan packed)
	{
		if (packed==null || packed.Count==0 || packed.Count>19) return null;
		var group=new GardenGroup();
		foreach (var p in GardenPlan.Fields)
		{
			var piece=packed.At(p);
			if (piece.Empty) continue;
			if (p.Equals(CentreKey)) group.Add(default,piece);
			else if (Range(p)<=2) group.Add(p,piece);
			else return null;
		}
		return group;
	}

	internal readonly record struct Placement(GardenPlan Preview,int Changes,int Occupied,int Outside,bool Oak,bool Shore=false)
	{
		internal bool Fits => Outside==0 && !Oak && !Shore;
		internal bool CanSet => Fits && Changes>0;
	}

	internal Placement AtTarget(GardenPlan garden,HexCoord centre,bool replace)
	{
		var preview=garden;
		int changes=0, occupied=0, outside=0;
		bool oak=false, shore=false;
		foreach (var (p,piece) in _members)
		{
			var cell=new HexCoord(centre.Q+p.Q,centre.R+p.R);
			if (cell.Equals(default)) { oak=true; continue; }
			if (Range(cell)>GardenPlan.Radius) { outside++; continue; }
			if (!piece.Fits(cell)) { shore=true; continue; }
			var previous=garden.At(cell);
			if (previous==piece) continue;
			if (!previous.Empty)
			{
				occupied++;
				if (!replace) continue;
			}
			changes++;
			preview=preview.Place(cell,piece);
		}
		if (oak || outside>0 || shore) return new(garden,0,occupied,outside,oak,shore);
		return new(preview,changes,occupied,0,false);
	}
}
