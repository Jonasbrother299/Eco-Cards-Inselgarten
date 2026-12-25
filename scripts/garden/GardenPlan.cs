using System;
using System.Collections.Generic;
using System.Linq;

// The values are part of the interchange format. The central oak has no
// writable cell, even in a design pasted by another player.
internal enum GardenTool { Erase, Moss, Flower, Mushroom, Birch, Stones, Lantern, Bench, Arbor, Well }

internal readonly record struct GardenPiece(GardenTool Tool, int Turn)
{
	public PlantType Plant => Tool switch
	{
		GardenTool.Moss => PlantType.Moss,
		GardenTool.Flower => PlantType.Flower,
		GardenTool.Mushroom => PlantType.Mushroom,
		GardenTool.Birch => PlantType.Birch,
		_ => PlantType.None
	};

	public static string Name(GardenTool tool) => tool switch
	{
		GardenTool.Moss => "Moos",
		GardenTool.Flower => "Blume",
		GardenTool.Mushroom => "Pilz",
		GardenTool.Birch => "Birke",
		GardenTool.Stones => "Steinweg",
		GardenTool.Lantern => "Laterne",
		GardenTool.Bench => "Bank",
		GardenTool.Arbor => "Rosenbogen",
		GardenTool.Well => "Brunnen",
		_ => "Entfernen"
	};

	public bool Path => Tool is GardenTool.Stones or GardenTool.Arbor;
	public bool Rotates => Tool is GardenTool.Bench or GardenTool.Lantern or GardenTool.Arbor or GardenTool.Well;
}

// One symbol per bed in stable axial order. Codes contain no paths,
// names or executable content. Loading a new design is a single undo step.
internal sealed record GardenPlan
{
	public const int Radius = 4;
	private const string Prefix = "Garten1-";
	private const string Symbols = ".123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
	public static readonly IReadOnlyList<HexCoord> Fields = Coordinates();
	private static readonly Dictionary<HexCoord,int> Index = Fields
		.Select((field,i) => (field,i)).ToDictionary(x => x.field,x => x.i);

	private string Beds { get; init; } = new('.',60);
	public Season Season { get; init; }
	public bool Evening { get; init; }
	public bool Wheel { get; init; } = true;
	public int Count => Beds.Count(x => x != '.');
	public string Code => Prefix + Symbols[(int)Season + (Evening?4:0) + (Wheel?8:0)] + Beds;

	private static List<HexCoord> Coordinates()
	{
		List<HexCoord> coords = new(60);
		for (int q=-Radius;q<=Radius;q++)
		for (int r=-Radius;r<=Radius;r++)
			if ((q != 0 || r != 0) && Math.Abs(q+r)<=Radius) coords.Add(new(q,r));
		return coords;
	}

	public GardenPiece At(HexCoord coord)
	{
		if (!Index.TryGetValue(coord,out int i)) return default;
		int n = Symbols.IndexOf(Beds[i]);
		return new((GardenTool)(n%10),n/10);
	}

	public int Exits(HexCoord coord)
	{
		if (!At(coord).Path) return 0;
		int mask = 0;
		for (int edge=0;edge<6;edge++)
			if (At(HexDirections.GetNeighbor(coord,edge)).Path) mask |= 1<<edge;
		return mask;
	}

	// The map reports paved connections only. Grass stays walkable even
	// when there is no continuous stone path to the bridge.
	internal HashSet<HexCoord> PathsFrom(HexCoord start)
	{
		var reached = new HashSet<HexCoord>();
		if (!At(start).Path) return reached;
		var queue = new Queue<HexCoord>();
		reached.Add(start);
		queue.Enqueue(start);
		while (queue.TryDequeue(out var tile))
		{
			int exits = Exits(tile);
			for (int edge=0;edge<6;edge++)
			{
				if ((exits&(1<<edge))==0) continue;
				var next = HexDirections.GetNeighbor(tile,edge);
				if (reached.Add(next)) queue.Enqueue(next);
			}
		}
		return reached;
	}

	// Interpolate in cube coordinates. Fast strokes still cover every crossed
	// bed, even if consecutive mouse events skip several steps.
	public static HexCoord Nearest(float q,float r)
	{
		float s = -q-r;
		int x = (int)MathF.Round(q), z = (int)MathF.Round(r), y = (int)MathF.Round(s);
		float dx = Math.Abs(x-q), dz = Math.Abs(z-r), dy = Math.Abs(y-s);
		if (dx>dz && dx>dy) x=-y-z;
		else if (dz>dy) z=-y-x;
		return new(x,z);
	}

	public GardenPlan Stroke(HexCoord start,HexCoord end,GardenPiece brush)
	{
		if ((!start.Equals(default) && !Index.ContainsKey(start)) ||
			(!end.Equals(default) && !Index.ContainsKey(end))) return this;
		int dq = end.Q-start.Q, dr = end.R-start.R;
		int steps = Math.Max(Math.Max(Math.Abs(dq),Math.Abs(dr)),Math.Abs(dq+dr));
		var plan = Place(start,brush);
		for (int i=1;i<=steps;i++)
			plan = plan.Place(Nearest(start.Q+(float)(i*dq)/steps,start.R+(float)(i*dr)/steps),brush);
		return plan;
	}

	public GardenPlan Place(HexCoord coord, GardenPiece piece)
	{
		if (!Index.TryGetValue(coord,out int i) || !Enum.IsDefined(piece.Tool)) return this;
		int turn = piece.Rotates ? ((piece.Turn%6)+6)%6 : 0;
		char symbol = Symbols[(int)piece.Tool+10*turn];
		if (Beds[i] == symbol) return this;
		var result = Beds.ToCharArray();
		result[i] = symbol;
		return this with { Beds = new(result) };
	}

	public static GardenPlan Parse(string code)
	{
		if (code == null || code.Length > 120) return null;
		code = code.Trim();
		if (!code.StartsWith(Prefix,StringComparison.Ordinal) || code.Length != Prefix.Length + 1 + Fields.Count)
			return null;
		int sky = Symbols.IndexOf(code[Prefix.Length]);
		if (sky is <0 or >15) return null;
		string beds = code[(Prefix.Length+1)..];
		foreach (char c in beds)
		{
			int n = Symbols.IndexOf(c);
			if (n is <0 or >=60 || (n>=10 && !new GardenPiece((GardenTool)(n%10),0).Rotates))
				return null;
		}
		return new GardenPlan
		{
			Beds = beds, Season = (Season)(sky%4), Evening = (sky&4)!=0, Wheel = (sky&8)!=0
		};
	}
}

internal sealed class GardenHistory(GardenPlan initial)
{
	private const int Limit = 100;
	private readonly List<GardenPlan> _steps = new() { initial };
	private int _position;
	public GardenPlan Now => _steps[_position];
	public bool CanUndo => _position>0;
	public bool CanRedo => _position+1<_steps.Count;

	public bool Change(GardenPlan plan)
	{
		if (plan == null || plan == Now) return false;
		if (CanRedo) _steps.RemoveRange(_position+1,_steps.Count-_position-1);
		_steps.Add(plan);
		if (_position == Limit) _steps.RemoveAt(0);
		else _position++;
		return true;
	}

	public void Undo() { if (CanUndo) _position--; }
	public void Redo() { if (CanRedo) _position++; }
}
