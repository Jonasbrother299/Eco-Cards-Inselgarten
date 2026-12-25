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
			int sign = puzzle.BeltAt(i) ? 1 : -1;
			for (int j=0;j<(puzzle.Fixed(i)?1:6);j++)
			{
				if (mate>=0 && mate<i && (j-sign*rotations[mate])%6!=0) continue;
				int mask = RillPuzzle.Rotate(original[i],j);
				int paired = mate<0 ? 1 : RillPuzzle.Rotate(original[mate],sign*j);
				bool equivalent = false;
				for (int k=0;k<j && (mate<0 || mate>i);k++)
					if (mask==RillPuzzle.Rotate(original[i],k) &&
						(mate<0 || paired==RillPuzzle.Rotate(original[mate],sign*k))) equivalent = true;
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
			for (int i=0;i<RillPuzzle.Count;i++)
			{
				book.Select(i);
				int best = book.Now.Minimum;
				Check(!book.Complete(i) && !book.Gift(book.Now.Prize),"Neues Werkstück "+i);
				for (int m=0;m<best;m++)
				{
					var hint = book.Now.Hint();
					book.Now.Turn(hint.Tile,hint.Step);
					book.Save();
					var copy = new RillNotebook(path);
					Check(copy.Index==i && copy.Now.State==book.Now.State && copy.Now.Moves==m+1,
						"Zwischenstand im Notizbuch "+i);
				}
				Check(book.Best==best && book.Gift(book.Now.Prize)==(i%2==1),"Vorlage verdient "+i);
				book.Now.Reset();
				book.Save();
				book = new RillNotebook(path);
				Check(book.Best==best && !book.Now.Solved && book.Now.Moves==0, "Bestwert nach Neustart "+i);
			}
			System.IO.File.WriteAllText(path,"{}");
			var recovered = new RillNotebook(path);
			Check(recovered.Now.Solved && recovered.Index==15 && recovered.Gift(new GardenGift(7)),
				"Sicherung der Werkstatt");

			// A solved 1.2 notebook with a fresh attempt at the last puzzle.
			string legacy = """
				{"Version":1,"Last":7,"Puzzles":[{"State":"03000","Turns":1,"Best":1},
				{"State":"00000000","Turns":7,"Best":7},{"State":"002030000","Turns":7,"Best":7},
				{"State":"03202000200","Turns":9,"Best":9},{"State":"0000030000000","Turns":9,"Best":9},
				{"State":"0000000000000000000","Turns":15,"Best":15},
				{"State":"000420000240030000000","Turns":14,"Best":14},
				{"State":"012450311021230051041210","Turns":0,"Best":22}]}
				""";
			System.IO.File.WriteAllText(path,legacy);
			var old = new RillNotebook(path);
			Check(old.Index==7 && !old.Now.Solved && old.Best==22 &&
				Enumerable.Range(0,8).All(i => old.Complete(i) && !old.Complete(i+8)),
				"Altes Notizbuch mit vier Vorlagen und Neustart laden");
			Check(old.Gift(new GardenGift(3)) && !old.Gift(new GardenGift(7)) && System.IO.File.ReadAllText(path)==legacy,
				"Ansehen belässt den Werkstattstand in Version 1");
			old.Select(8);
			Check(System.IO.File.ReadAllText(path+".bak")==legacy && !old.Now.Solved && old.Now.Moves==0,
				"Neue Aufgaben starten leer, die alte Seite bleibt als Kopie");
			old = new RillNotebook(path);
			Check(old.Index==8 && old.Gift(new GardenGift(0)) && old.Gift(new GardenGift(3)) && !old.Gift(new GardenGift(4)),
				"Beide Werkstattseiten nach Neuladen");
			System.IO.File.WriteAllText(path,legacy.Replace("\"Last\":7","\"Last\":8"));
			Check(new RillNotebook(path).Index==7,"Bei falscher Seitenlänge aus der Sicherung laden");
		}
		finally
		{
			foreach (string ext in new[] {"",".tmp",".bak"}) System.IO.File.Delete(path+ext);
		}
	}

	private void CheckRills()
	{
		Check(RillPuzzle.Count==16, "Zwei Werkstattseiten mit je acht Aufgaben");
		var titles = new System.Collections.Generic.HashSet<string>();
		for (int number=0;number<RillPuzzle.Count;number++)
		{
			var board = new RillPuzzle(number);
			string name = board.Title;
			Check(titles.Add(name) && board.Season==(Season)(number%8/2),"Eigene Aufgabe in der richtigen Jahreszeit "+name);
			Check(board.Minimum<=36 && (number<8 || board.Minimum>=(number-8)*2+6),"Schritte der Werkstatt "+name);
			string start = board.State;
			Check(!board.Solved && board.Wet>0 && board.Flowers>0 && board.Minimum>0,"Rinnen "+name);
			Check(!board.Restore(null,0) && !board.Restore(start[..^1],0) &&
				!board.Restore("1"+start[1..],0) && !board.Restore(start,-1) && board.State==start,
				"Fremde Drehungen ablehnen in "+name);
			Check(Enumerable.Range(0,board.Size).Any(board.BeltAt)==(number>=8) &&
				board.Prize.Index==number/2, "Antriebsriemen und Vorlagen in "+name);
			for (int field=0;field<board.Size;field++)
			{
				if (board.Fixed(field)) { Check(!board.Turn(field,1),"Fester Stein "+name); continue; }
				int mate = board.Mate[field];
				Check(mate<0 || (board.Mate[mate]==field && !board.Fixed(mate) &&
					Enumerable.Range(0,6).Any(d => board.Neighbor(field,d)==mate)), "Gegenrad "+name);
				int sign = board.BeltAt(field) ? 1 : -1;
				if (mate>=0)
				{
					char[] wrong = start.ToCharArray();
					wrong[field]=(char)('0'+(wrong[field]-'0'+1)%6);
					Check(!board.Restore(new(wrong),2) && board.State==start &&
						board.BeltAt(mate)==board.BeltAt(field), "Kopplung in gespeicherten Drehungen "+name);
				}
				int before = mate<0 ? -1 : board.Ports(mate);
				board.Turn(field,1);
				Check(mate<0 || board.Ports(mate)==RillPuzzle.Rotate(before,sign), "Drehrichtung "+name);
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
