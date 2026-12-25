using System;
using System.Collections.Generic;
using System.Linq;

// Routes all start at the spring. A repeated prefix is one channel, an
// intersection a junction. The board and its solution share a single graph.
internal sealed class RillPuzzle
{
	private readonly record struct Drive(int A,int B,int Sign);
	private static Drive Gear(int a,int b) => new(a,b,-1);
	private static Drive Belt(int a,int b) => new(a,b,1);

	private sealed record Pattern(string Title, string Routes, string Start, params Drive[] Drives);

	private static readonly Pattern[] Patterns =
	{
		new("Quellstein", "0010", "02000"),
		new("Über den Hang", "0110050", "01521020"),
		new("Am Gabelbach", "00100 00500", "011520210"),
		new("Mühlengraben", "001050 005010 00101 00505", "02131505100"),
		new("Zwillingsräder", "0100550 01010 010545", "0120132010150", Gear(2,3)),
		new("Der Umweg", "000010 000050 000121 005450 00123", "0124520151205020520", Gear(3,4), Gear(9,10)),
		new("Frostblüten", "00105110 00501150 001220 005440 00101 00505",
			"015330320254031052000", Gear(3,4), Gear(9,10)),
		new("Der letzte Reif", "010011005 010055001 01001010 01005450 01005012 01123 0100551",
			"012450311021230251031210", Gear(2,3), Gear(5,15), Gear(10,19)),

		// Meisterstücke. Only the first wheel of each drive has a start
		// angle. The second follows the belt or the interlocking teeth.
		new("Zwei im Takt", "010050 01001 010545",
			"05500100130", Belt(2,3)),
		new("Tulpenwehr", "000010 000050 001050 00500 00121 00545",
			"005541000050521010", Belt(2,9), Belt(4,7)),
		new("Seerosenring", "01000050 05000010 0100210 0500450 0100541 0500125",
			"001115450110001501500", Belt(4,20), Belt(7,13), Gear(10,11)),
		new("Sonnenrad", "0100050 0101050 0105400 01021 010545 0101001 01000545 01000541",
			"021452101000110000400", Gear(2,15), Belt(3,11), Belt(5,9), Gear(13,14)),
		new("Weinlese", "0001110 0005550 00012300 00054300 0032300 0034300",
			"0150355030100040000300", Gear(1,16), Belt(2,3), Belt(4,12), Gear(8,9)),
		new("Spiegelteich", "0100001500 0100551001 01002100 01005400 010123 0100110 01005545",
			"025051401500121020505010400", Gear(2,3), Belt(4,11), Belt(6,7), Gear(9,15), Belt(16,17), Gear(12,25)),
		new("Kristallbogen", "00110055500 00550011100 001210 005450 001100105 005500501",
			"01310500115005501000340100410550", Gear(2,12), Belt(3,4), Gear(5,6), Belt(8,17), Belt(14,15), Gear(23,24)),
		new("Mitternachtsmühle", "01100055010 05500011050 011054000 055012000 0110200 0550400 01100010 05500050 011000504 055000104",
			"05020504505014025030410511005004020040", Belt(1,2), Gear(3,4), Belt(5,6), Gear(7,35), Belt(8,9), Belt(13,14), Gear(16,17), Gear(21,22), Belt(25,26), Gear(28,29))
	};

	internal static int Count => Patterns.Length;
	internal int Number { get; }
	internal const int PerPage = 8;
	internal GardenGift Prize => new(Number/2);
	internal Season Season => Prize.Season;
	internal string Title => Patterns[Number].Title;
	internal int Size => Cells.Length;
	internal int Moves { get; private set; }
	internal int Minimum { get; }
	internal int Wet { get; private set; }
	internal int Flowers { get; }
	internal int Bloom { get; private set; }
	internal int Leaks { get; private set; }
	internal bool Solved => Wet == Size && Leaks == 0;
	internal bool CanUndo => _back.Count > 0;
	internal (int Tile,int Step) Last => _back[^1];
	internal string State => new(_turns.Select(x => (char)('0'+x)).ToArray());

	internal readonly HexCoord[] Cells;
	internal readonly int[] Depth;
	internal readonly int[] From;
	internal readonly int[] Mate;
	private readonly int[] _turns, _answer, _direction;
	private readonly int[,] _next;
	private readonly Queue<int> _front = new();
	private readonly List<(int Tile, int Step)> _back = new();

	internal RillPuzzle(int number)
	{
		Number = number;
		var pattern = Patterns[number];
		var graph = new Dictionary<HexCoord,int> { [default] = 0 };
		foreach (string path in pattern.Routes.Split(' '))
		{
			HexCoord c = default;
			foreach (char edge in path)
			{
				int direction = edge-'0';
				var next = HexDirections.GetNeighbor(c,direction);
				graph[c] |= 1<<direction;
				graph[next] = graph.GetValueOrDefault(next) | 1<<Opposite(direction);
				c = next;
			}
		}

		Cells = graph.Keys.ToArray();
		_answer = Cells.Select(c => graph[c]).ToArray();
		Depth = new int[Size];
		From = new int[Size];
		_turns = new int[Size];
		_next = new int[Size,6];
		_direction = new int[Size];
		Mate = Enumerable.Repeat(-1,Size).ToArray();
		for (int i=0;i<Size;i++)
		{
			if (Bed(i)) Flowers++;
			for (int d=0;d<6;d++)
				_next[i,d] = Array.IndexOf(Cells,HexDirections.GetNeighbor(Cells[i],d));
		}
		foreach (var (a,b,sign) in pattern.Drives)
		{
			if (a>=b || Mate[a]>=0 || Mate[b]>=0 || Fixed(a) || Fixed(b))
				throw new InvalidOperationException("Ungültiges Räderpaar in "+Title);
			_direction[a] = _direction[b] = sign;
			Mate[a] = b;
			Mate[b] = a;
		}
		Reset();
		Minimum = Remaining();
	}

	internal bool BeltAt(int i) => _direction[i]>0;
	internal int PartnerStep(int i,int step) => _direction[i]*step;
	internal bool Bed(int i) => i>0 && (_answer[i] & (_answer[i]-1))==0;
	internal bool Fixed(int i) => i==0 || Bed(i);
	internal int Neighbor(int i,int direction) => _next[i,direction];
	internal static int Opposite(int direction) => (direction+3)%6;
	internal static int Rotate(int ports,int steps)
	{
		int shift = (steps%6+6)%6;
		return ((ports>>shift) | (ports<<(6-shift))) & 63;
	}
	internal int TurnAt(int i) => _turns[i];
	internal int Ports(int i) => Rotate(_answer[i],_turns[i]);
	internal bool Connected(int i,int d)
	{
		int j = _next[i,d];
		return j>=0 && (Ports(i) & (1<<d))!=0 && (Ports(j) & (1<<Opposite(d)))!=0;
	}

	// The shortest offset of a pair must align BOTH pieces. Straight
	// channels repeat every three turns. Y junctions may repeat every two.
	private int Offset(int i)
	{
		int mate = Mate[i];
		for (int n=0;n<6;n++)
		{
			int k = n%2==0 ? -n/2 : (n+1)/2;
			if (Rotate(_answer[i],_turns[i]+k)==_answer[i] &&
				(mate<0 || Rotate(_answer[mate],_turns[mate]+PartnerStep(i,k))==_answer[mate]))
				return k;
		}
		throw new InvalidOperationException("Gekoppelte Rinnen ohne gemeinsame Lösung.");
	}

	internal int Remaining()
	{
		int sum = 0;
		for (int i=0;i<Size;i++)
			if (!Fixed(i) && (Mate[i]<0 || Mate[i]>i)) sum+=Math.Abs(Offset(i));
		return sum;
	}

	internal (int Tile, int Step) Hint()
	{
		for (int i=0;i<Size;i++)
		{
			if (Fixed(i) || (Mate[i]>=0 && Mate[i]<i)) continue;
			int n = Offset(i);
			if (n!=0) return (i,Math.Sign(n));
		}
		return (-1,0);
	}

	internal void Reset()
	{
		// Encode one rotation per hex. For interlocked gears only the
		// first rotation matters. A belt follows in the same direction.
		string start = Patterns[Number].Start;
		if (start.Length!=Size) throw new InvalidOperationException(Title);
		for (int i=0;i<Size;i++)
		{
			int j = Mate[i];
			_turns[i] = Fixed(i) ? 0 : j>=0 && j<i ? (6+PartnerStep(i,_turns[j]))%6 : start[i]-'0';
		}
		Moves = 0;
		_back.Clear();
		Flow();
	}

	internal bool Restore(string state,int moves)
	{
		if (state?.Length!=Size || moves is <0 or >1_000_000) return false;
		for (int i=0;i<Size;i++)
		{
			int n = state[i]-'0';
			if (n<0 || n>=6 || (Fixed(i) && n!=0)) return false;
			if (Mate[i]>=0 && (n-PartnerStep(i,state[Mate[i]]-'0'))%6!=0) return false;
		}
		for (int i=0;i<Size;i++) _turns[i] = state[i]-'0';
		Moves = moves;
		_back.Clear();
		Flow();
		return true;
	}

	internal bool Turn(int i,int step)
	{
		if ((uint)i >= Size || Fixed(i) || Solved || (step!=1 && step!=-1)) return false;
		_back.Add((i,step));
		if (_back.Count>128) _back.RemoveAt(0);
		Moves++;
		Shift(i,step);
		return true;
	}

	internal bool Undo()
	{
		if (!CanUndo) return false;
		var (i,step) = _back[^1];
		_back.RemoveAt(_back.Count-1);
		Moves--;
		Shift(i,-step);
		return true;
	}

	private void Shift(int i,int step)
	{
		_turns[i] = (_turns[i]+6+step)%6;
		int mate = Mate[i];
		if (mate>=0) _turns[mate] = (_turns[mate]+6+PartnerStep(i,step))%6;
		Flow();
	}

	// Only branches connected to the spring carry water. Remember the
	// incoming edge and distance for the ripple animation, including loops.
	private void Flow()
	{
		Leaks = Wet = Bloom = 0;
		Array.Fill(Depth,-1);
		Array.Fill(From,-1);
		Depth[0] = 0;
		_front.Enqueue(0);
		while (_front.TryDequeue(out int i))
		{
			Wet++;
			if (Bed(i)) Bloom++;
			for (int d=0;d<6;d++)
			{
				if ((Ports(i) & (1<<d))==0) continue;
				if (!Connected(i,d)) { Leaks++; continue; }
				int j = _next[i,d];
				if (Depth[j]>=0) continue;
				Depth[j] = Depth[i]+1;
				From[j] = Opposite(d);
				_front.Enqueue(j);
			}
		}
	}
}
