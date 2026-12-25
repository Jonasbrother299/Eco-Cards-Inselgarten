using Godot;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using File = System.IO.File;

// Puzzle progress belongs to the player. It is not part of a shared garden,
// a postcard or a forest save. A retry never removes an earned design.
internal sealed class RillNotebook
{
	private sealed record Position(string State, int Turns, int Best);
	private sealed record Page(int Version, int Last, Position[] Puzzles);
	private readonly string _path;
	private bool _rotate;
	private readonly int[] _best = new int[RillPuzzle.Count];
	private readonly RillPuzzle[] _games = Enumerable.Range(0,RillPuzzle.Count)
		.Select(i => new RillPuzzle(i)).ToArray();

	internal int Index { get; private set; }
	internal RillPuzzle Now => _games[Index];
	internal int Best => _best[Index];
	internal bool Complete(int number) => _best[number]>0;
	internal bool Gift(Season season) => Complete(2*(int)season) && Complete(2*(int)season+1);
	internal bool Saved { get; private set; } = true;

	internal RillNotebook(string fileName = null)
	{
		_path = fileName ?? ProjectSettings.GlobalizePath("user://werkstatt.json");
		_rotate = Read(_path);
		if (!_rotate) Read(_path+".bak");
	}

	private bool Read(string file)
	{
		try
		{
			if (!File.Exists(file) || new FileInfo(file).Length>8192) return false;
			var page = JsonSerializer.Deserialize<Page>(File.ReadAllText(file));
			if (page==null || page.Version!=1 || page.Puzzles?.Length!=_games.Length ||
				(uint)page.Last>=_games.Length) return false;
			var restored = new RillPuzzle[_games.Length];
			for (int i=0;i<restored.Length;i++)
			{
				var game = restored[i] = new RillPuzzle(i);
				var p = page.Puzzles[i];
				if (p==null || !game.Restore(p.State,p.Turns) || p.Best is <0 or >1_000_000 ||
					(p.Best>0 && p.Best<game.Minimum) || (p.Turns==0 && p.State!=_games[i].State) ||
					p.Turns<Math.Abs(game.Minimum-game.Remaining()) ||
					(game.Solved && (p.Best==0 || p.Best>p.Turns))) return false;
			}
			Index = page.Last;
			for (int i=0;i<_games.Length;i++)
			{
				_games[i] = restored[i];
				_best[i] = page.Puzzles[i].Best;
			}
			return true;
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
		{
			GD.PushWarning($"Werkstatt nicht lesbar: {e.Message}");
			return false;
		}
	}

	internal void Select(int number)
	{
		Index = number;
		Save();
	}

	internal void Save()
	{
		if (Now.Solved && (Best==0 || Best>Now.Moves)) _best[Index] = Now.Moves;
		var page = new Page(1,Index,_games.Select((game,i) =>
			new Position(game.State,game.Moves,_best[i])).ToArray());
		try
		{
			string tmp = _path+".tmp";
			File.WriteAllText(tmp,JsonSerializer.Serialize(page));
			if (_rotate && File.Exists(_path))
				File.Replace(tmp,_path,_path+".bak");
			else
			{
				if (File.Exists(_path))
					File.Copy(_path,_path+".defekt-"+Guid.NewGuid().ToString("N"));
				File.Move(tmp,_path,true);
				File.Copy(_path,_path+".bak",true);
			}
			_rotate = Saved = true;
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			Saved = false;
			GD.PushWarning($"Werkstatt nicht gespeichert: {e.Message}");
		}
	}
}
