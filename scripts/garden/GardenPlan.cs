using System;
using System.Collections.Generic;
using System.Linq;

// The value in each cell is local to this immutable plan. On disk, retain
// exactly the old code when every piece can be expressed in that format.
internal sealed record GardenPlan
{
	public const int Radius = 4;
	internal const int LegacyLength = 69, ExtendedLength = 129, LayeredLength = 189, MixedLength = 249, MaxInput = MixedLength+3;
	private const string Legacy = "Garten1-", Extended = "Garten2-", Layered = "Garten3-", Village = "Garten4-", Mixed = "Garten5-";
	private const string Symbols = ".123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz-_";
	public static readonly IReadOnlyList<HexCoord> Fields = Coordinates();
	private const int Width=Radius*2+1;
	private static readonly byte[] Slots=CreateSlots();
	private static byte[] CreateSlots()
	{
		// 0 is the oak or a point outside the shore. Slots in a file
		// remain in the original axial order, independent of this lookup.
		byte[] table=new byte[Width*Width];
		for (int i=0;i<Fields.Count;i++)
		{
			var p=Fields[i];
			table[(p.Q+Radius)*Width+p.R+Radius]=(byte)(i+1);
		}
		return table;
	}

	internal static int IndexOf(HexCoord p)
	{
		int q=unchecked(p.Q+Radius),r=unchecked(p.R+Radius);
		return (uint)q>=Width || (uint)r>=Width ? -1 : Slots[q*Width+r]-1;
	}

	// Private representation only. Reserve seven bits for the tool and
	// three for the tint. A rim has six valid turns, so all ten rims fit
	// into the remaining six bits. Check turns before packing on import.
	private const int IdShift=9, PageBit=1<<6, LowBits=(1<<IdShift)-1;
	private static char Pack(int id,int angle,int tint,int rim) =>
		(char)((id<<IdShift) | ((rim*6+angle)<<3) | tint);

	private static readonly string Bare = new('\0',60);
	private string Beds { get; init; } = Bare;
	// Edits to the first planting share this string unchanged. A mixed
	// plan needs only one extra character per bed, even with two dyes.
	private string Seconds { get; init; } = Bare;
	public Season Season { get; init; }
	public GardenWeather Weather { get; init; }
	public bool Evening { get; init; }
	public bool Wheel { get; init; } = true;
	internal bool SameBeds(GardenPlan other) => other!=null && Beds==other.Beds && Seconds==other.Seconds;
	public int Count => Beds.Count(x => x != '\0');
	public string Code
	{
		get
		{
			bool mixed=Seconds!=Bare;
			bool compact=Weather==GardenWeather.Clear, layered=false, village=false;
			foreach (char value in Beds)
			{
				int id=value>>IdShift;
				if (id>=PageBit) { village=layered=true; break; }
				if ((value&LowBits)>=6*8) layered=true;
				if (id>9 || (value&7)!=0) compact=false;
			}
			layered|=mixed;
			compact&=!layered;
			Span<char> code = stackalloc char[mixed ? MixedLength : layered ? LayeredLength : compact ? LegacyLength : ExtendedLength];
			string prefix = mixed ? Mixed : village ? Village : layered ? Layered : compact ? Legacy : Extended;
			prefix.AsSpan().CopyTo(code);
			int i = prefix.Length;
			code[i++] = Symbols[(int)Season + (Evening?4:0) + (Wheel?8:0) + ((int)Weather<<4)];
			for (int field=0;field<Beds.Length;field++)
			{
				int value=Beds[field];
				int id=value>>IdShift;
				int marker=(value&LowBits)>>3;
				int angle=marker%6;
				if (compact) code[i++] = Symbols[id+10*angle];
				else
				{
					code[i++] = Symbols[id&63];
					code[i++] = Symbols[angle+((value&7)<<3)];
					// The first two columns never change. The third carries
					// the rim, the high tool bit and, for paired plantings,
					// the seventh bit of the companion's variety and tint.
					if (layered) code[i++] = Symbols[marker/6+((id>>6)<<4)+((Seconds[field]>>6)<<5)];
					if (mixed) code[i++] = Symbols[Seconds[field]&63];
				}
			}
			return new string(code);
		}
	}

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
		int i=IndexOf(coord);
		return i<0 ? default : AtIndex(i);
	}

	// A quay faces the bank automatically. Reserve orientation 1 of
	// the pier for its long form, without rotating it in groups or
	// changing any existing code. Invalid angles still fail validation.
	private static GardenPiece Decode(int n,int second)
	{
		var tool=(GardenTool)(n>>IdShift);
		int marker=(n&LowBits)>>3;
		int angle=marker%6;
		bool span=tool==GardenTool.Pier && angle==1;
		return new(tool,span ? 0 : angle,n&7,(GardenRim)(marker/6),span,GardenSeed.Read(second));
	}
	internal GardenPiece AtIndex(int i) => Decode(Beds[i],Seconds[i]);

	public int Exits(HexCoord coord) => PathMask(coord,false);
	internal int Paving(HexCoord coord) => PathMask(coord,true);

	private int PathMask(HexCoord coord,bool doors)
	{
		var here=At(coord);
		if (!here.Path)
		{
			if (!doors || !here.HasDoor) return 0;
			var inFront=At(HexDirections.GetNeighbor(coord,here.Front));
			return here.Paved(inFront,here.Front) ? 1<<here.Front : 0;
		}
		int mask=0;
		for (int edge=0;edge<6;edge++)
		{
			var next=At(HexDirections.GetNeighbor(coord,edge));
			if (doors ? here.Paved(next,edge) : here.Road(next,edge)) mask|=1<<edge;
		}
		return mask;
	}

	// Six bits suppress the light perimeter course where slabs meet.
	// Keep the compass at path ends and under arches. Across a wide
	// square leave two paving stones between matching motifs.
	internal int SquareMask(HexCoord at)
	{
		var piece=At(at);
		if (!piece.Square) return 0;
		int mask=0;
		for (int edge=0;edge<6;edge++)
			if (At(HexDirections.GetNeighbor(at,edge)).Square) mask|=1<<((edge-piece.Turn+6)%6);
		if (piece.Tool==GardenTool.Plaza && (mask&(mask-1))!=0 && (at.Q-at.R)%3!=0) mask|=64;
		return mask;
	}

	// A bit refers to the vertex between two consecutive edges. An open
	// footbridge has handrails and cannot form a triangular junction.
	internal int DeckJoints(HexCoord at)
	{
		if (!At(at).Terrace) return 0;
		int neighbors=0;
		for (int edge=0;edge<6;edge++)
			if (At(HexDirections.GetNeighbor(at,edge)).Terrace) neighbors|=1<<edge;
		return neighbors & ((neighbors>>1)|(neighbors<<5));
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

	// Rotate by one sixth of a turn around the oak in the same direction as
	// the furniture. Reflection also reflects the facing of doors and seats.
	internal static int Copies(HexCoord at,GardenPiece brush,GardenPattern pattern,
		Span<(HexCoord At,GardenPiece Brush)> points)
	{
		// If the original is blocked, do not place a surprise copy on
		// the opposite bank. Other stamps skip the permanent bridge.
		if (!brush.Fits(at)) return 0;
		points[0]=(at,brush.Normalized());
		if (pattern==GardenPattern.Mirror && at.Q!=0)
		{
			var copy=new HexCoord(-at.Q,at.Q+at.R);
			if (!brush.Fits(copy)) return 1;
			points[1]=(copy,(brush with { Turn=-brush.Turn }).Normalized());
			return 2;
		}
		int jump = pattern==GardenPattern.Triple ? 2 : pattern==GardenPattern.Wreath ? 1 : 6;
		int count=1;
		for (int i=1;i<6 && jump<6;i++)
		{
			at=new(at.Q+at.R,-at.Q);
			if (i%jump==0 && brush.Fits(at)) points[count++]=(at,(brush with { Turn=brush.Turn+i }).Normalized());
		}
		return count;
	}

	// Place() transfers a complete cell (move, group, file). Stamping
	// edits just one layer, even for rotations, empty centres and erasers.
	private GardenPlan Paint(HexCoord at,GardenPiece brush,bool rimOnly)
	{
		var old=At(at);
		return Place(at,rimOnly ? old with { Rim=brush.Rim } : brush with { Rim=old.Rim });
	}

	internal GardenPlan Stamp(HexCoord at,GardenPiece brush,GardenPattern pattern,bool rimOnly=false)
	{
		if (pattern==GardenPattern.Single) return Paint(at,brush,rimOnly);
		if (IndexOf(at)<0) return this;
		Span<(HexCoord At,GardenPiece Brush)> cells = stackalloc (HexCoord,GardenPiece)[6];
		int count=Copies(at,brush,pattern,cells);
		var plan=this;
		for (int n=0;n<count;n++) plan=plan.Paint(cells[n].At,cells[n].Brush,rimOnly);
		return plan;
	}

	public GardenPlan Stroke(HexCoord start,HexCoord end,GardenPiece brush,GardenPattern pattern=GardenPattern.Single,bool rimOnly=false)
	{
		if ((!start.Equals(default) && IndexOf(start)<0) ||
			(!end.Equals(default) && IndexOf(end)<0)) return this;
		int dq = end.Q-start.Q, dr = end.R-start.R;
		int steps = Math.Max(Math.Max(Math.Abs(dq),Math.Abs(dr)),Math.Abs(dq+dr));
		var plan = Stamp(start,brush,pattern,rimOnly);
		for (int i=1;i<=steps;i++)
			plan = plan.Stamp(Nearest(start.Q+(float)(i*dq)/steps,start.R+(float)(i*dr)/steps),brush,pattern,rimOnly);
		return plan;
	}

	internal GardenPlan Swap(HexCoord from,HexCoord to)
	{
		if (IndexOf(from)<0 || IndexOf(to)<0 || from.Equals(to) ||
			At(from).Empty || At(from)==At(to) || !At(from).Fits(to) || !At(to).Fits(from)) return this;
		return Place(to,At(from)).Place(from,At(to));
	}

	public GardenPlan Place(HexCoord coord, GardenPiece piece,bool relative=false)
	{
		int i=IndexOf(coord);
		if (i<0 || !Enum.IsDefined(piece.Tool) || (!relative && !piece.Fits(coord))) return this;
		piece=piece.Normalized();
		char symbol=Pack((int)piece.Tool,piece.Drawbridge ? 1 : piece.Turn,piece.Tint,(int)piece.Rim);
		char seed=piece.Second.Code;
		if (Beds[i]==symbol && Seconds[i]==seed) return this;
		return this with { Beds=Replace(Beds,i,symbol), Seconds=Replace(Seconds,i,seed) };
	}

	private static string Replace(string data,int i,char symbol)
	{
		if (data[i]==symbol) return data;
		return string.Create(data.Length,(data,i,symbol),static (span,state)=>
		{
			state.data.AsSpan().CopyTo(span);
			span[state.i]=state.symbol;
		});
	}

	public static GardenPlan Parse(string code,bool relative=false)
	{
		if (code==null || code.Length>MaxInput) return null;
		code=code.Trim();
		bool compact=code.Length==LegacyLength && code.StartsWith(Legacy,StringComparison.Ordinal);
		bool mixed=code.Length==MixedLength && code.StartsWith(Mixed,StringComparison.Ordinal);
		bool village=mixed || code.Length==LayeredLength && code.StartsWith(Village,StringComparison.Ordinal);
		bool layered=village || code.Length==LayeredLength && code.StartsWith(Layered,StringComparison.Ordinal);
		if (!compact && !layered && (code.Length!=ExtendedLength || !code.StartsWith(Extended,StringComparison.Ordinal))) return null;
		int offset=Legacy.Length;
		int sky=Symbols.IndexOf(code[offset++]);
		if (sky<0 || sky>(compact ? 15 : 47)) return null;
		Span<char> beds = stackalloc char[Fields.Count];
		Span<char> seconds = stackalloc char[mixed ? Fields.Count : 0];
		for (int i=0;i<beds.Length;i++)
		{
			int n=Symbols.IndexOf(code[offset++]);
			if (n<0) return null;
			int type=compact ? n%10 : n;
			int style=compact ? n/10 : Symbols.IndexOf(code[offset++]);
			int rim=layered ? Symbols.IndexOf(code[offset++]) : 0;
			int seed=0;
			if (mixed)
			{
				seed=Symbols.IndexOf(code[offset++]);
				if (seed<0) return null;
				if (rim>=32) { seed+=64; rim-=32; }
				if (seed>GardenSeed.MaxCode) return null;
				seconds[i]=(char)seed;
			}
			if (village && rim>=16)
			{
				rim-=16;
				type+=PageBit;
			}
			if (type>=GardenPiece.Count || style<0 || (style&7)>=6 || (uint)rim>=GardenEdging.Names.Length) return null;
			beds[i]=Pack(type,style&7,style>>3,rim);
			var piece=Decode(beds[i],seed);
			if (piece.Normalized()!=piece || (!relative && !piece.Fits(Fields[i]))) return null;
		}
		return new GardenPlan
		{
			Beds = new string(beds), Seconds = mixed ? new string(seconds) : Bare,
			Season = (Season)(sky%4), Evening = (sky&4)!=0,
			Wheel = (sky&8)!=0, Weather = (GardenWeather)(sky>>4)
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
