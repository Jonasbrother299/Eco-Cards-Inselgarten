using Godot;
using System;
using static ForestUI;

internal partial class GardenStudio
{
	private Control _palette, _shelf, _top;
	private Panel _tip;
	private Tween _dismiss;
	private bool _hints = true;
	private Button _undo, _redo, _rotate, _light, _wheel, _grid, _season;
	private readonly Button[] _tools = new Button[10];
	private readonly Label[] _names = new Label[10];
	private readonly Label[] _numbers = new Label[10];
	private readonly MillSymbol[] _marks = new MillSymbol[4];
	private Label _saved, _hint;
	private int _highlighted = -1;

	private Button Tool(Control parent, string name, string title,float x,float y,float width,
		float height, Action action,int size=21)
	{
		var button = Action(parent,name,title,x,y,width,height,size,action);
		button.FocusMode = Control.FocusModeEnum.None;
		return button;
	}

	private void BuildPalette()
	{
		_palette = new Control { Name = "Palette", MouseFilter = Control.MouseFilterEnum.Ignore };
		AddChild(_palette);
		_guide = new PlacementGuide { Name = "Fields", OnlySelection = true, HideMarkers = true };
		_palette.AddChild(_guide);
		_guide.Begin(_board,tile => !tile.Coord.Equals(default));
		_top = Add(_palette,new Control { MouseFilter = Control.MouseFilterEnum.Ignore },0,19,1440,91);
		var info = Tool(_top,"PlanToggle","",0,0,268,90,ToggleMap);
		info.TooltipText = "Gartenplan   ·   B   ·   Alle Felder auch unter Baumkronen gestalten.";
		Text(info,$"Garten {_slot.Number}",16,4,135,46,27,Paper,true);
		_viewHint = Text(info,"Plan  ·  B",150,4,104,46,21,Gold,true,center:true);
		_saved = Text(info,"",16,46,244,36,18,Mint,true);
		_season = Tool(_top,"Season","",285,5,205,72,NextSeason,21);
		for (int i=0;i<4;i++)
			_marks[i] = MillSymbol.Put(_season,(MillSymbol.Mark)i,MillSymbol.Tone((Season)i),10,15,42);
		_light = Tool(_top,"Light","",501,5,186,72,Light,20);
		_wheel = Tool(_top,"Wheel","",698,5,151,72,Wheel,20);
		_grid = Tool(_top,"Grid","Raster  ·  L",860,5,132,72,Grid);
		var walk = Tool(_top,"Walk","Gehen  ·  Tab",1003,5,151,72,Stroll,20);
		walk.TooltipText = "Spaziergang vom Steg aus. Tab über einem Feld startet direkt dort.";
		Tool(_top,"Photo","Foto  ·  P",1165,5,118,72,Photograph);
		_menuButton = Tool(_top,"Menu","Menü  ·  Esc",1294,5,146,72,Menu);
		_shelf = Panel(_palette,0,0,1440,196,new("0b2928f4"),19,2);
		Tabs();
		for (int n=0;n<10;n++)
		{
			int id = (n+1)%10;
			var tool = (GardenTool)id;
			var button = _tools[id] = Tool(_shelf,"Tool"+tool,"",13+n*121,63,113,121,() => PickSlot(id));
			button.TooltipText = GardenPiece.Name(tool)+"   ·   "+id;
			_numbers[id] = Text(button,id.ToString(),6,3,24,32,19,Gold,true,center:true);
			_names[id] = Text(button,GardenPiece.Name(tool),1,86,111,30,id==8?16:18,Paper,true,center:true);
			var picture = Art(tool);
			_pictures[id] = Add(button,new TextureRect
			{
				Texture = picture, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = Control.MouseFilterEnum.Ignore
			},21,6,81,81);
		}
		_undo = Tool(_shelf,"Undo","Zurück",1227,62,95,37,() => StepHistory(false),19);
		_redo = Tool(_shelf,"Redo","Vor",1331,62,95,37,() => StepHistory(true),19);
		_undo.TooltipText = "Rückgängig   ·   Strg+Z";
		_redo.TooltipText = "Wiederholen   ·   Strg+Y";
		_rotate = Tool(_shelf,"Rotate","R · 0°",1227,104,95,37,Turn,18);
		_rotate.TooltipText="Um 60° drehen   ·   R";
		BuildColours();
		_mixButton=Tool(_shelf,"MixSeeds","Mischbeet  ·  A",1227,146,199,38,MixSeeds,18);
		_mixButton.TooltipText="Zwei Pflanzensorten und Farben in einem Beet zusammenstellen.";
		_tip = Panel(_palette,0,0,847,48,new("102d2bf5"),13,1);
		_hint = Text(_tip,"",7,1,833,46,20,Paper,true,center:true);
		BuildMenu();
		BuildWalk();
	}

	private void Arrange()
	{
		var size = GetViewport().GetVisibleRect().Size;
		float scale = GameScale(size);
		_palette.Scale = Vector2.One*scale;
		_palette.Size = size / scale;
		Vector2 page = _palette.Size;
		_top.Position = new((page.X-1440)/2,19);
		_badge.Position=new(_top.Position.X,120);
		_swatches.Position = _shelf.Position = new((page.X-1440)/2,page.Y-209);
		_tip.Position = new((page.X-_tip.Size.X)/2,page.Y-268);
		ArrangeGroup();
		ArrangeRoute();
		ArrangeWalk();
		ArrangeFlight();
	}

	private void Grid()
	{
		if (OnMap)
		{
			_paths = !_paths;
			_water=false;
			Style(_waterButton,18);
			Style(_grid,21,_paths);
			UpdatePreview();
			return;
		}
		_guide.OnlySelection = !_guide.OnlySelection;
		_guide.QueueRedraw();
		Style(_grid,21,!_guide.OnlySelection);
	}

	private void Hint(string text)
	{
		_hint.Text = text;
		_dismiss?.Kill();
		_tip.Visible = _hints && !OnMap;
		if (!_tip.Visible) return;
		_tip.Modulate = Colors.White;
		_dismiss = CreateTween();
		_dismiss.TweenInterval(4);
		_dismiss.TweenProperty(_tip,"modulate:a",0f,.3);
		_dismiss.TweenCallback(Callable.From(_tip.Hide));
	}

	private void Hints()
	{
		_hints = !_hints;
		Hint(_hint.Text);
	}

	private void UpdatePalette()
	{
		int slot=SelectedSlot;
		bool toolChanged = _shownTab!=_tab || _highlighted!=slot;
		if (toolChanged)
		{
			ShowTab();
			Highlight();
		}
		_weatherButton.Text=WeatherName(Plan)+"  ·  T";
		for (int i=0;i<4;i++) _marks[i].Visible = i==(int)Plan.Season;
		_season.Text = $"       {MillYear.Name(Plan.Season)}  ·  J";
		_sky.Text = MillYear.Name(Plan.Season)+"   ·   J";
		_time.Text = Plan.Evening ? "Tageslicht  ·  F" : "Abendlicht  ·  F";
		_light.Text = Plan.Evening ? "Tageslicht  ·  F" : "Abendlicht  ·  F";
		_wheel.Text = Plan.Wheel ? "Rad an  ·  G" : "Rad aus  ·  G";
		_wheel.TooltipText = "Das Wasserrad ein- oder ausschalten";
		_undo.Disabled = !_history.CanUndo;
		_redo.Disabled = !_history.CanRedo;
		bool pier=Brush.Tool==GardenTool.Pier;
		_rotate.Disabled = _origin.HasValue || (!pier && !Brush.Rotates);
		_rotate.Text = pier ? (_longPier ? "R · Steg" : "R · Brücke") : Brush.Rotates ? $"R · {_rotation*60}°" : "Drehen R";
		_rotate.TooltipText=pier ? "Steg oder Klappbrücke bauen   ·   R" : "Um 60° drehen   ·   R";
		_rotate.AddThemeFontSizeOverride("font_size",pier?16:18);
		ShowColour();
		Style(_mixButton,18,Brush.Mixed);
		_mixButton.Text=Brush.Mixed ? "Mischung   ·   A" : "Mischbeet   ·   A";
		_mixButton.TooltipText=Brush.Mixed ? Brush.Title : "Zwei Sorten in einem Beet zusammenstellen.";
		if (toolChanged) Hint(Edging ? RimAdvice(_rim) : Advice(Brush));
		UpdatePreview();
	}
}
