using Godot;
using System;
using System.Linq;

public partial class WoodlandTests
{
	// Enumerate all locally possible orientations; verify full connectivity
	// independently of the authored answer. Count symmetric rotations once.
	private static int IrrigationSolutions(RillPuzzle puzzle)
	{
		var choices = Enumerable.Repeat(-1,puzzle.Size).ToArray();
		int[] rotations = new int[puzzle.Size];
		int[] original = Enumerable.Range(0,puzzle.Size).Select(puzzle.Ports).ToArray();
		int total = 0;
		void Place(int i)
		{
			if (total>1) return;
			if (i>=puzzle.Size)
			{
				string encoded = new(rotations.Select(r => (char)('0'+r)).ToArray());
				var test = new RillPuzzle(puzzle.Number);
				if (!test.Restore(encoded,0)) throw new Exception("Drehung ungültig");
				if (test.Solved) total++;
				return;
			}
			int mate = puzzle.Mate[i];
			for (int j=0;j<(puzzle.Fixed(i)?1:6);j++)
			{
				if (mate>=0 && mate<i && (j+rotations[mate])%6!=0) continue;
				int mask = RillPuzzle.Rotate(original[i],j);
				int paired = mate<0 ? 1 : RillPuzzle.Rotate(original[mate],-j);
				bool equivalent = false;
				for (int k=0;k<j && (mate<0 || mate>i);k++)
					if (mask==RillPuzzle.Rotate(original[i],k) &&
						(mate<0 || paired==RillPuzzle.Rotate(original[mate],-k))) equivalent = true;
				if (equivalent) continue;
				bool valid = true;
				for (int d=0;d<6;d++)
				{
					int next = puzzle.Neighbor(i,d);
					if (next>=i) continue;
					bool port = (mask & 1<<d)!=0;
					bool back = next>=0 && (choices[next] & 1<<RillPuzzle.Opposite(d))!=0;
					if (port!=back) { valid = false; break; }
				}
				if (!valid) continue;
				choices[i] = mask;
				rotations[i] = j;
				Place(i+1);
			}
		}
		Place(0);
		return total;
	}

	private void CheckRillSaves()
	{
		string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".json");
		try
		{
			var book = new RillNotebook(path);
			for (int i=0;i<8;i++)
			{
				book.Select(i);
				int best = book.Now.Minimum;
				Check(!book.Complete(i) && !book.Gift(book.Now.Season),"Neues Werkstück "+i);
				for (int m=0;m<best;m++)
				{
					var hint = book.Now.Hint();
					book.Now.Turn(hint.Tile,hint.Step);
					book.Save();
					var copy = new RillNotebook(path);
					Check(copy.Index==i && copy.Now.State==book.Now.State && copy.Now.Moves==m+1,
						"Zwischenstand im Notizbuch "+i);
				}
				Check(book.Best==best && book.Gift(book.Now.Season)==(i%2==1),"Vorlage verdient "+i);
				book.Now.Reset();
				book.Save();
				book = new RillNotebook(path);
				Check(book.Best==best && !book.Now.Solved && book.Now.Moves==0, "Bestwert nach Neustart "+i);
			}
			System.IO.File.WriteAllText(path,"{}");
			var recovered = new RillNotebook(path);
			Check(recovered.Now.Solved && recovered.Index==7 && recovered.Gift(Season.Winter),
				"Sicherung der Werkstatt");
		}
		finally
		{
			foreach (string ext in new[] {"",".tmp",".bak"}) System.IO.File.Delete(path+ext);
		}
	}

	private void CheckRills()
	{
		for (int number=0;number<RillPuzzle.Count;number++)
		{
			var board = new RillPuzzle(number);
			string name = board.Title;
			string start = board.State;
			Check(!board.Solved && board.Wet>0 && board.Flowers>0 && board.Minimum>0,"Rinnen "+name);
			Check(!board.Restore(null,0) && !board.Restore(start[..^1],0) &&
				!board.Restore("1"+start[1..],0) && !board.Restore(start,-1) && board.State==start,
				"Fremde Drehungen ablehnen in "+name);
			for (int field=0;field<board.Size;field++)
			{
				if (board.Fixed(field)) { Check(!board.Turn(field,1),"Fester Stein "+name); continue; }
				int mate = board.Mate[field];
				Check(mate<0 || (board.Mate[mate]==field && !board.Fixed(mate) &&
					Enumerable.Range(0,6).Any(d => board.Neighbor(field,d)==mate)), "Gegenrad "+name);
				int before = mate<0 ? -1 : board.Ports(mate);
				board.Turn(field,1);
				Check(mate<0 || board.Ports(mate)==RillPuzzle.Rotate(before,-1), "Gegenlauf "+name);
				var again = new RillPuzzle(number);
				Check(again.Restore(board.State,1) && again.Wet==board.Wet && again.Leaks==board.Leaks &&
					again.Moves==1 && !again.CanUndo,"Position laden "+name);
				Check(board.Undo() && board.Moves==0 && board.State==start,"Rücknahme "+name);
			}

			for (int m=0;m<board.Minimum;m++)
			{
				var (tile,step) = board.Hint();
				Check(board.Turn(tile,step) && board.Remaining()==board.Minimum-m-1,"Hinweis "+name);
			}
			Check(board.Solved && board.Bloom==board.Flowers && board.Wet==board.Size &&
				board.Hint().Tile==-1 && !board.Turn(1,1),"Alle Blüten "+name);
			int solutions = IrrigationSolutions(board);
			GD.Print($"TEST {name} · Felder {board.Size}, Beete {board.Flowers}, kürzester Weg {board.Minimum}, Lösungen {solutions}");
			Check(solutions==1,"Eindeutige Rinnen "+name);
			board.Reset();
			Check(!board.CanUndo && !board.Solved && board.State==start,"Neu aufbauen "+name);
		}
		CheckRillSaves();
	}
}
