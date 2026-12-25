using Godot;
using System;
using static ForestUI;

// Shared by the chapter picker and the paused wildlife camera. Build this
// on demand and release all preview textures when returning to the game.
public partial class AlbumBook : Control
{
	private readonly ForestAlbum _album = new();
	private Control _grid;
	private Control _large;
	private Label _message;
	private TextureRect _print;
	private Label _title;
	private Label _note;
	private Button _close;
	private readonly Button[] _cards = new Button[ForestAlbum.Subjects.Length];
	private int _position;
	private Chapter _current;
	private bool _wasDisabled;
	private Action _closed;
	private Action<ForestVisit> _revisit;
	public bool ShowingPicture => _large?.Visible == true;

	internal static AlbumBook Open(Node parent, Chapter current, Action closed, Action<ForestVisit> revisit = null)
	{
		var page = new AlbumBook
		{
			Name = "Waldalbum", _current = current, _closed = closed, _revisit = revisit,
			ProcessMode = ProcessModeEnum.Always
		};
		parent.AddChild(page);
		return page;
	}

	public override void _Ready()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Stop;
		_wasDisabled = GetViewport().Disable3D;
		GetViewport().Disable3D = true;
		_album.Read();
		var sheet = Sheet(this,new(1480,900));
		_grid = Panel(sheet,32,28,1416,844,Ink,26,2);
		_grid.Name = "Collection";
		Text(_grid,"Waldalbum",38,13,436,86,58,Paper).AddThemeFontOverride("font",Display);
		string total = _album.Count == _cards.Length ? "Alle Motive entdeckt" : $"{_album.Count} von {_cards.Length} Motiven";
		Text(_grid,total,467,33,395,56,26,Mint,true);
		Action(_grid,"Folder","Bilderordner",913,30,224,59,22,Folder);
		_close = Action(_grid,"Back","Zurück   ·   Esc",1152,30,225,59,22,Leave,true);

		bool unlocked = false;
		for (int col=0; col<Habitat.Chapters.Length; col++)
		{
			var species = Habitat.Chapters[col];
			int left = 30 + 342 * col;
			var visit = _revisit == null ? null : ForestVisit.Read(species.Id);
			Control card;
			if (visit != null)
			{
				unlocked = true;
				var button = Action(_grid,$"Visit{species.Id}","",left,105,330,77,22,() =>
				{
					Leave();
					_revisit(visit);
				});
				button.AccessibilityName = $"{species.Animal} besuchen";
				button.TooltipText = $"{species.Title}   ·   Tag {visit.Day}\nDeine laufende Partie bleibt erhalten.";
				card = button;
				Text(card,visit.Lit ? "Besuchen  ·  mit Licht" : "Besuchen",103,39,221,31,17,Gold,true);
			}
			else card = Panel(_grid,left,105,330,77,Spruce,13,_current==species.Id?3:1);
			Animal(card,species.Id,8,7,84,63);
			int top = visit == null ? 19 : 3;
			Text(card,species.Animal,103,top,169,39,22,Paper,true);
			Text(card,$"{_album.CountFor(species.Id)}/3",265,top,57,39,21,Mint,true,center:true);
			for (int row=0; row<3; row++)
				Mount(3*col+row,left,194+194*row);
		}

		_message = Text(_grid,unlocked
				? "Wähle oben ein Tier für einen neuen Besuch. Deine laufende Partie bleibt erhalten."
				: _current==Chapter.Classic
				? "Besuche ein Tier mit V. Mit P und Enter nimmst du ein Foto auf. Wähle ein Bild zum Vergrößern."
				: "A wiederholt die Ankunft. Die Leertaste hält die Bewegung an. Mit P und Enter fotografierst du.",
			33,765,1350,62,23,Fog,center:true);
		_large = Panel(sheet,32,28,1416,844,Ink,26,2);
		_large.Name = "Picture";
		_title = Text(_large,"",40,18,810,72,37,Gold,true);
		Action(_large,"Previous","←",975,26,73,55,26,() => Turn(-1));
		Action(_large,"Next","→",1059,26,73,55,26,() => Turn(1));
		Action(_large,"Grid","Übersicht   ·   Esc",1146,26,228,55,21,Overview,true);
		_print = Photo(_large,null,44,102,1328,604);
		_note = Text(_large,"",78,716,1260,108,25,Paper,wrap:true,center:true);
		_large.Hide();
		_close.GrabFocus();
	}

	private void Mount(int index,int x,int y)
	{
		var subject = ForestAlbum.Subjects[index];
		var print = _album.Picture(subject,ForestAlbum.ThumbnailWidth);
		var item = Action(_grid,$"Plate{index+1}","",x,y,330,183,23,() => Inspect(index));
		_cards[index] = item;
		item.AccessibilityName = subject.Title;
		if (print != null)
		{
			Photo(item,print,8,7,314,129);
			Text(item,subject.Title,10,137,310,39,22,Paper,true,center:true);
			item.TooltipText = "Foto vergrößern";
			return;
		}
		item.Disabled = true;
		// The title and hint stay legible even with no photos or no save file.
		var number = Panel(item,18,18,44,39,Ink,10);
		Text(number,(index+1).ToString(),0,0,44,39,21,Gold,true,center:true);
		Text(item,subject.Title,75,13,244,49,22,Gold,true);
		Text(item,_album.Has(subject) ? "Das Bild lässt sich nicht öffnen. Du kannst es erneut fotografieren." : subject.Hint,
			20,60,290,111,21,Fog,wrap:true);
	}

	private static TextureRect Photo(Control parent, Texture2D texture,int x,int y,int w,int h) =>
		Add(parent,new TextureRect
		{
			Texture = texture, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			MouseFilter = MouseFilterEnum.Ignore
		},x,y,w,h);

	private void Inspect(int index)
	{
		if (_cards[index].Disabled) return;
		var subject = ForestAlbum.Subjects[index];
		var image = _album.Picture(subject,2304);
		if (image == null)
		{
			_message.Text = "Das Bild wurde verschoben oder konnte nicht geladen werden.";
			return;
		}
		_position = index;
		_title.Text = $"{new RunPlan(subject.Species).Habitat.Animal}   ·   {subject.Title}";
		_print.Texture = image;
		_note.Text = subject.Note;
		_grid.Hide();
		_large.Show();
		_large.GetNode<Button>("Grid").GrabFocus();
	}

	private void Turn(int direction)
	{
		for (int i=1;i<_cards.Length;i++)
		{
			int next = Mathf.PosMod(_position + direction*i,_cards.Length);
			if (_cards[next].Disabled) continue;
			Inspect(next);
			return;
		}
	}

	private void Folder()
	{
		if (DirAccess.MakeDirRecursiveAbsolute(ForestAlbum.Folder) != Error.Ok ||
			OS.ShellOpen(ForestAlbum.Folder) != Error.Ok)
			_message.Text = "Der Bilderordner konnte nicht geöffnet werden.";
	}

	private void Overview()
	{
		_print.Texture = null;
		_large.Hide();
		_grid.Show();
		_cards[_position].GrabFocus();
	}

	internal void Back()
	{
		if (ShowingPicture) Overview();
		else Leave();
	}

	public override void _ExitTree()
	{
		// Also restore the renderer on a programmatic scene change.
		GetViewport().Disable3D = _wasDisabled;
	}

	private void Leave()
	{
		GetViewport().Disable3D = _wasDisabled;
		Hide();
		_closed?.Invoke();
		QueueFree();
	}

	public override void _Input(InputEvent e)
	{
		if (!Visible || e is not InputEventKey { Pressed: true, Echo: false } key) return;
		switch (key.Keycode)
		{
			case Key.Escape: Back(); break;
			case Key.B: Leave(); break;
			case Key.Left when ShowingPicture: Turn(-1); break;
			case Key.Right when ShowingPicture: Turn(1); break;
			case >= Key.F1 and <= Key.F12: Inspect((int)key.Keycode - (int)Key.F1); break;
			case >= Key.Key1 and <= Key.Key9: Inspect((int)key.Keycode - (int)Key.Key1); break;
			default: return;
		}
		GetViewport().SetInputAsHandled();
	}
}
