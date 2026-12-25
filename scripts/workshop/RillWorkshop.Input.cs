using Godot;
using static Godot.Mathf;

internal partial class RillWorkshop
{
	private int _cursor, _advice;
	private float _radius;

	private void SelectPage(int page)
	{
		if (page==Game.Prize.Page) return;
		int start = page*RillPuzzle.PerPage;
		for (int n=start;n<start+RillPuzzle.PerPage;n++)
		{
			if (_book.Complete(n)) continue;
			Level(n);
			return;
		}
		Level(start);
	}

	private void Level(int number)
	{
		if (_book.Index!=number) _book.Select(number);
		if (_tiles!=null)
		{
			foreach (var t in _tiles)
			{
				_table.RemoveChild(t);
				t.QueueFree();
			}
		}

		var extent = new Rect2(Vector2.Zero,Vector2.Zero);
		foreach (var c in Game.Cells) extent = extent.Expand(RillTile.Point(c));
		_radius = Min(125f, Min(_table.Size.X/(extent.Size.X+2.18f),_table.Size.Y/(extent.Size.Y+2.18f)));
		_tiles = new RillTile[Game.Size];
		Vector2 origin = _table.Size*.5f-extent.GetCenter()*_radius;
		for (int i=0;i<Game.Size;i++)
		{
			var plate = _tiles[i] = new RillTile { Size = Vector2.One*(_radius*2.34f) };
			plate.Position = origin+RillTile.Point(Game.Cells[i])*_radius-plate.Size*.5f;
			_table.AddChild(plate);
			plate.SetUp(Game,i,_radius,_wood);
		}
		_advice = 0;
		_cursor = 1;
		Status();
		FocusTile(_cursor);
	}

	private void FocusTile(int i)
	{
		if (i<0 || Game.Fixed(i)) return;
		_cursor = i;
		for (int n=0;n<_tiles.Length;n++)
		{
			bool selected = n==i && !Game.Solved;
			float amount = selected ? 1f : (n==Game.Mate[i] && !Game.Solved ? .65f : 0f);
			int hint = selected ? _advice : n==Game.Mate[i] ? Game.PartnerStep(i,_advice) : 0;
			_tiles[n].Mark(amount,hint);
		}
	}

	private void Browse(int i)
	{
		if (i<0 || _cursor==i || Game.Fixed(i)) return;
		if (_advice!=0) { _advice = 0; Status(); }
		FocusTile(i);
	}

	private void Hint()
	{
		var (target,direction) = Game.Hint();
		if (target<0) return;
		_advice = direction;
		FocusTile(target);
		_instruction.Text = direction<0
			? "Dreh die hell markierte Rinne einmal nach links. Drücke Q oder die rechte Maustaste."
			: "Dreh die hell markierte Rinne einmal nach rechts. Drücke E oder die linke Maustaste.";
	}

	private void Continue()
	{
		if (Game.Solved) Level((_book.Index+1)%RillPuzzle.Count);
	}

	private void Turn(int step)
	{
		if (!Game.Turn(_cursor,step)) return;
		Changed(step);
	}

	private void Changed(int step)
	{
		_advice = 0;
		_book.Save();
		int source = Game.Depth[_cursor];
		if (Game.Mate[_cursor]>=0 && Game.Depth[Game.Mate[_cursor]]>=0)
			source = Min(source,Game.Depth[Game.Mate[_cursor]]);
		for (int n=0;n<_tiles.Length;n++)
		{
			int turn = n==_cursor ? step : n==Game.Mate[_cursor] ? Game.PartnerStep(_cursor,step) : 0;
			_tiles[n].Refresh(Game,turn,Max(source,0));
		}
		Feedback(Game.Solved);
		Status();
		FocusTile(_cursor);
	}

	private void Undo()
	{
		if (!Game.CanUndo) return;
		var (tile,step) = Game.Last;
		if (!Game.Undo()) return;
		_cursor = tile;
		Changed(-step);
	}

	private void Restart()
	{
		Game.Reset();
		_book.Save();
		Level(_book.Index);
	}

	private int Pick(Vector2 at)
	{
		var d = (at-_tiles[0].Center)/_radius;
		float r = d.Y/1.5f;
		var coord = GardenPlan.Nearest(d.X/Sqrt(3f)-.5f*r,r);
		return System.Array.IndexOf(Game.Cells,coord);
	}

	private void Surface(InputEvent e)
	{
		if (e is InputEventMouseMotion move)
		{
			int i = Pick(move.Position);
			bool active = i>=0 && !Game.Fixed(i) && !Game.Solved;
			_table.MouseDefaultCursorShape = active ? CursorShape.PointingHand : CursorShape.Arrow;
			if (active) Browse(i);
		}
		if (e is not InputEventMouseButton { Pressed:true } mouse || Game.Solved ||
			mouse.ButtonIndex is not (MouseButton.Left or MouseButton.Right)) return;
		int index = Pick(mouse.Position);
		if (index<0 || Game.Fixed(index)) return;
		FocusTile(index);
		Turn(mouse.ButtonIndex==MouseButton.Left ? 1 : -1);
	}

	private void Navigate(Vector2 direction)
	{
		int best = _cursor;
		float score = float.PositiveInfinity;
		for (int n=0;n<Game.Size;n++)
		{
			if (n==_cursor || Game.Fixed(n)) continue;
			Vector2 d = _tiles[n].Center-_tiles[_cursor].Center;
			if (d.Dot(direction)<.25f*_radius) continue;
			float cost = d.Length()+Abs(d.Cross(direction))*1.37f;
			if (cost<score) { score=cost; best=n; }
		}
		Browse(best);
	}

	public override void _Input(InputEvent e)
	{
		if (!_open || e is not InputEventKey { Pressed:true } key) return;
		GetViewport().SetInputAsHandled();
		if (key.Echo) return;
		if (key.Keycode is >=Key.Key1 and <=Key.Key8)
		{
			Level(Game.Prize.Page*RillPuzzle.PerPage+(int)key.Keycode-(int)Key.Key1);
			return;
		}
		switch (key.Keycode)
		{
			case Key.Escape: Leave(null); break;
			case Key.Pageup: SelectPage(0); break;
			case Key.Pagedown: SelectPage(1); break;
			case Key.Q: Turn(-1); break;
			case Key.E: Turn(1); break;
			case Key.Enter or Key.KpEnter or Key.Space:
				if (Game.Solved) Continue();
				else Turn(1);
				break;
			case Key.Tab:
				int next = _cursor;
				do next=(next+Game.Size+(key.ShiftPressed ? -1 : 1))%Game.Size; while (Game.Fixed(next));
				Browse(next);
				break;
			case Key.Left: Navigate(Vector2.Left); break;
			case Key.Right: Navigate(Vector2.Right); break;
			case Key.Up: Navigate(Vector2.Up); break;
			case Key.Down: Navigate(Vector2.Down); break;
			case Key.R: Restart(); break;
			case Key.H: Hint(); break;
			case Key.T: Gift(); break;
			case Key.Z when key.CtrlPressed || key.MetaPressed:
			case Key.Backspace: Undo(); break;
		}
	}
}
