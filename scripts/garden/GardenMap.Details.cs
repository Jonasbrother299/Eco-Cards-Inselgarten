using Godot;
using System;
using static ForestUI;
using static Godot.Mathf;

internal partial class GardenMap
{
	private Panel _stock, _detail;
	private Label _free, _existing, _placing, _pathCount, _pathTip;
	private TextureRect _currentIcon, _brushIcon;
	private Texture2D _spade;
	private Button _set, _focus;
	private readonly int[] _numbers = new int[10];
	private readonly Label[] _counts = new Label[10];

	internal void Build(HexCoord landing, Func<GardenTool,Texture2D> art, Action place, Action focus)
	{
		_landing = landing;
		MouseFilter = MouseFilterEnum.Ignore;
		TextureFilter = TextureFilterEnum.LinearWithMipmaps;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_stock = Panel(this,0,0,324,547,Ink,22,2);
		Text(_stock,"Im Garten",25,12,269,51,32,Paper,true);
		_free = Text(_stock,"",26,60,270,35,21,Mint);
		_art[0] = Icon(PlantType.Oak);
		_spade = art(GardenTool.Erase);
		for (int i=1;i<10;i++)
		{
			GardenTool tool = (GardenTool)i;
			_art[i] = art(tool);
			int y=106+(i-1)*47;
			Mini(_stock,22,y,43).Texture = _art[i];
			Text(_stock,GardenPiece.Name(tool),79,y,178,42,21,Paper);
			_counts[i] = Text(_stock,"",256,y,43,42,23,Gold,true);
			_counts[i].HorizontalAlignment = HorizontalAlignment.Right;
		}

		_detail = Panel(this,0,0,324,547,Ink,22,2);
		Text(_detail,"Auf dem Feld",25,12,279,51,29,Paper,true);
		_currentIcon = Mini(_detail,25,66,61);
		_existing = Text(_detail,"",101,54,208,88,21,Mint,true,wrap:true);
		Text(_detail,"Werkzeug",25,141,279,42,24,Gold,true);
		_brushIcon = Mini(_detail,25,186,61);
		_placing = Text(_detail,"",101,175,208,86,21,Paper,true,wrap:true);
		_set = Action(_detail,"UseTool","",24,267,276,59,21,place,true);
		_focus = Action(_detail,"FocusBed","Ansehen   ·   Leertaste",24,340,276,57,20,focus);
		_set.FocusMode = _focus.FocusMode = FocusModeEnum.None;
		_focus.TooltipText = "In die 3D-Ansicht wechseln und dieses Feld heranholen.";
		_pathCount = Text(_detail,"",24,416,282,41,23,Gold,true);
		_pathTip = Text(_detail,"",24,461,282,62,19,Paper,wrap:true);
		Resized += Arrange;
		Arrange();
	}

	private static TextureRect Mini(Control parent,int x,int y,int size)
	{
		return Add(parent,new TextureRect
		{
			MouseFilter = MouseFilterEnum.Ignore,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
		},x,y,size,size);
	}

	private void Arrange()
	{
		float margin = Max(35,(Size.X-1500)*.5f+44);
		_stock.Position = new(margin,Center.Y-273);
		_detail.Position = new(Size.X-margin-324,Center.Y-273);
		QueueRedraw();
	}

	internal void Present(GardenPlan plan,HexCoord active,GardenPiece brush,bool paths)
	{
		if (_plan!=plan)
		{
			_plan = plan;
			System.Array.Clear(_numbers);
			foreach (var cell in GardenPlan.Fields) _numbers[(int)plan.At(cell).Tool]++;
			for (int i=1;i<_numbers.Length;i++) _counts[i].Text = _numbers[i].ToString();
			_free.Text = _numbers[0] switch { 0=>"Alle Felder belegt", 1=>"Noch ein freies Feld", _=>$"{_numbers[0]} freie Felder" };
			_linked = plan.PathsFrom(_landing);
			int roads = _numbers[(int)GardenTool.Stones]+_numbers[(int)GardenTool.Arbor];
			_pathCount.Text = $"Vom Steg aus   ·   {_linked.Count}/{roads}";
		}
		_active = active;
		_brush = brush;
		_paths = paths;
		var piece = plan.At(active);
		bool oak = active.Equals(default);
		bool empty = !oak && piece.Tool==GardenTool.Erase;
		_currentIcon.Texture = empty ? null : _art[(int)piece.Tool];
		_existing.Text = oak ? "Alte Eiche" : empty ? "Freie Wiese" : Describe(piece);
		_placing.Text = Describe(brush);
		_brushIcon.Texture = brush.Tool==GardenTool.Erase ? _spade : _art[(int)brush.Tool];
		_set.Disabled = oak || piece==brush;
		_set.Text = oak ? "Die Eiche bleibt" : brush.Tool==GardenTool.Erase ? "Entfernen   ·   Enter" :
			empty ? "Setzen   ·   Enter" : piece.Tool==brush.Tool && piece!=brush ? "Ausrichten  ·  Enter" : piece==brush ? "Schon gesetzt" : "Ersetzen   ·   Enter";
		_pathTip.Text = !_paths ? "Rechtsklick wählt ein Feld. L zeigt die Wege zum Steg." :
			_linked.Count==0 ? "Setze einen Wegstein direkt an die Brücke." :
			"Goldene Wege führen bis zur Brücke. L zeigt alle Felder.";
		QueueRedraw();
	}

	private static string Describe(GardenPiece p) =>
		p.Rotates ? $"{GardenPiece.Name(p.Tool)}\n{p.Turn*60}°" : GardenPiece.Name(p.Tool);
}
