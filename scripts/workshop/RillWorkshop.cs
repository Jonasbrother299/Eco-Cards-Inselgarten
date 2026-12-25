using Godot;
using System;
using static ForestUI;

// An independent, light canvas on top of the paused garden. Reuse the
// existing scene and camera when stepping back out through the mill door.
internal partial class RillWorkshop : Control
{
	private RillNotebook _book;
	private RillPuzzle Game => _book.Now;
	private Action<GardenGift?> _leave;
	private Control _table;
	private RillTile[] _tiles;
	private ShaderMaterial _wood;
	private Label _name, _status, _instruction, _progress, _record, _reward;
	private Panel _sign;
	private readonly Button[] _level = new Button[RillPuzzle.Count];
	private readonly MillSymbol[] _star = new MillSymbol[RillPuzzle.Count];
	private readonly MillSymbol[] _mark = new MillSymbol[4];
	private Button _intro, _master;
	private Button _undo, _hint, _next, _gift, _left, _right;
	private bool _disabled, _open;

	internal static void Enter(Node parent, Action<GardenGift?> leave, int? level = null)
	{
		var board = new RillWorkshop
		{
			Name = "Werkstatt",
			ProcessMode = ProcessModeEnum.Always,
			_leave = leave
		};
		parent.AddChild(board);
		board.Build(level);
	}

	private void Build(int? level)
	{
		_open = true;
		_disabled = GetViewport().Disable3D;
		GetViewport().Disable3D = true;
		GetTree().Paused = true;
		GetViewport().GuiReleaseFocus();
		_book = new RillNotebook();
		_wood = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/rill_plate.gdshader") };
		_wood.SetShaderParameter("patina",GD.Load<Texture2D>("res://shaders/leaves/windnoise.tres"));
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Stop;
		var background = new TextureRect
		{
			MouseFilter = MouseFilterEnum.Ignore,
			Texture = GD.Load<Texture2D>("res://assets/workshop/Werkbank.png"),
			TextureFilter = TextureFilterEnum.LinearWithMipmaps,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize
		};
		AddChild(background);
		background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		var page = new Control { Name = "Page", MouseFilter = MouseFilterEnum.Ignore };
		AddChild(page);
		var design = new Vector2(1500,900);
		Resized += () => Fit(page,Size,design);
		Fit(page,Size,design);

		_sign = Panel(page,245,40,579,85,Ink,24,2);
		_name = Text(_sign,"",87,4,472,77,39,Paper,true,center:true);
		for (int i=0;i<4;i++)
			_mark[i] = MillSymbol.Put(_sign,(MillSymbol.Mark)i,MillSymbol.Tone((Season)i),25,16,53);
		_table = Add(page,new Control { Name = "Kanäle", MouseFilter = MouseFilterEnum.Stop },69,139,934,630);
		_table.GuiInput += Surface;
		var bar = Panel(page,134,793,801,71,Ink,22,2);
		_left = KeyButton(bar,"Counter","Links   ·   Q",11,8,186,55,() => Turn(-1));
		Text(bar,"Rinne mit Pfeiltasten oder Maus wählen",203,6,395,59,19,Paper,true,center:true);
		_right = KeyButton(bar,"Clockwise","Rechts   ·   E",604,8,186,55,() => Turn(1));

		var side = Panel(page,1029,40,421,824,new Color("102d2bf9"),24,2);
		Text(side,"Mühlenwerkstatt",10,7,401,60,37,Paper,center:true).AddThemeFontOverride("font",Display);
		_intro = KeyButton(side,"RillPage1","Grundkurs",27,70,173,47,() => SelectPage(0));
		_master = KeyButton(side,"RillPage2","Meisterstücke",211,70,183,47,() => SelectPage(1));
		_intro.TooltipText = "Aufgaben 1 bis 8   ·   Bild auf";
		_master.TooltipText = "Aufgaben 9 bis 16   ·   Bild ab";
		for (int i=0;i<_level.Length;i++)
		{
			int id = i;
			var b = _level[i] = KeyButton(side,"Level"+(i+1),(i+1).ToString(),
				28+(i%4)*94,129+(i/4%2)*59,82,52,() => Level(id));
			b.TooltipText = _book.Title(i)+"   ·   "+(i%RillPuzzle.PerPage+1);
			_star[i] = MillSymbol.Put(b,MillSymbol.Mark.Star,Gold,56,4,21);
		}
		_status = Text(side,"",27,248,367,41,23,Gold,true);
		_progress = Text(side,"",27,292,367,38,21,Water,true);
		_instruction = Text(side,"",27,337,367,117,21,Paper,wrap:true);
		_instruction.Name = "RillTip";
		_record = Text(side,"",27,460,367,41,20,Mint,true);
		_undo = KeyButton(side,"UndoTurn","Zurück",27,515,115,59,Undo);
		_undo.TooltipText = "Letzte Drehung zurücknehmen   ·   Strg+Z";
		KeyButton(side,"ResetRills","Neu   R",153,515,110,59,Restart);
		_hint = KeyButton(side,"HintTurn","Tipp   H",274,515,120,59,Hint);
		_next = KeyButton(side,"Another","Weiter   ·   Enter",27,585,367,62,Continue,true);
		_gift = KeyButton(side,"Design","Vorlage ansehen   ·   T",27,658,367,62,Gift,true);
		_reward = Text(side,"",26,651,369,72,19,Mint,true,wrap:true,center:true);
		KeyButton(side,"LeaveMill","Werkstatt verlassen   ·   Esc",27,742,367,60,() => Leave(null));
		BuildSound();
		Level(level ?? _book.Index);
	}

	private Button KeyButton(Control parent, string id, string label, int x, int y, int w, int h,
		Action pressed, bool bright=false)
	{
		var b = Action(parent,id,label,x,y,w,h,21,pressed,bright);
		b.FocusMode = FocusModeEnum.None;
		return b;
	}

	private void Status()
	{
		int i = _book.Index;
		var season = Game.Season;
		_name.Text = Game.Title;
		for (int n=0;n<4;n++) _mark[n].Visible = n==(int)season;
		Style(_intro,21,Game.Prize.Page==0);
		Style(_master,21,Game.Prize.Page==1);
		for (int n=0;n<_level.Length;n++)
		{
			_level[n].Visible = n/RillPuzzle.PerPage==Game.Prize.Page;
			if (!_level[n].Visible) continue;
			Style(_level[n],24,n==i);
			_star[n].Visible = _book.Complete(n);
			_star[n].SelfModulate = n==i ? Ink : Colors.White;
		}
		_status.Text = Game.Solved ? (Game.Moves==Game.Minimum ? "Perfekt verbunden!" : "Alle Beete blühen!") :
			$"{MillYear.Name(season)}   ·   Aufgabe {i+1}/{RillPuzzle.Count}";
		_progress.Text = $"Wasser  {Game.Wet}/{Game.Size}     ·     Blüten  {Game.Bloom}/{Game.Flowers}";
		_instruction.Text = Game.Solved
			? "Das Wasser erreicht alle Beete. Keine einzige Rinne läuft mehr ins Leere."
			: i switch
			{
				0 => "Klicke auf die hell umrandete Rinne. Leite das Wasser vom Tropfen zur Knospe.",
				1 => "Verbinde jede Rinne mit der Quelle. Ein Rechtsklick dreht in die andere Richtung.",
				2 => "Versorge beide Beete. Auch alle Arme der Gabel müssen anschließen.",
				3 => "Hier kann das Wasser im Kreis fließen. Verbinde alle Rinnen ohne offene Enden.",
				4 => "Zahnräder greifen ineinander. Drehst du eins, läuft sein Partner rückwärts.",
				8 or 9 => "Der grüne Riemen dreht beide Räder in dieselbe Richtung. Achte auf die zwei grünen Laschen.",
				>=10 => "Grüne Riemen laufen gleichsinnig, Zahnräder gegeneinander. Wähle ein Rad, um das Paar zu sehen.",
				_ => "Verbinde alle Rinnen und Beete. Beachte die gekoppelte Drehung der Zahnräder."
			};
		_record.Text = !_book.Saved ? "Speichern fehlgeschlagen" :
			$"Züge {Game.Moves}   ·   Ziel {Game.Minimum}"+(_book.Best>0?$"   ·   Bestwert {_book.Best}":"");
		_undo.Disabled = !Game.CanUndo;
		_hint.Disabled = Game.Solved;
		_left.Disabled = _right.Disabled = Game.Solved;
		_next.Visible = Game.Solved;
		_next.Text = i==RillPuzzle.Count-1 ? "Zur ersten Rinne   ·   Enter" : "Nächste Aufgabe   ·   Enter";
		_gift.Visible = _book.Gift(Game.Prize);
		_gift.Text = GardenGifts.Title(Game.Prize)+" ansehen   ·   T";
		_reward.Visible = !_gift.Visible;
		int first = i/2*2;
		_reward.Text = $"Löse {first+1} und {first+2} für eine neue Gartenvorlage.";
		if (!_next.Visible) _reward.Position = new(26,607);
		else _reward.Position = new(26,651);
	}

	private void Gift()
	{
		if (_book.Gift(Game.Prize)) Leave(Game.Prize);
	}

	private void Leave(GardenGift? earned)
	{
		if (!_open) return;
		RestoreGarden();
		Hide();
		QueueFree();
		_leave(earned);
	}

	private void RestoreGarden()
	{
		if (!_open) return;
		_open = false;
		GetViewport().Disable3D = _disabled;
		GetTree().Paused = false;
	}

	public override void _ExitTree() => RestoreGarden();
}
