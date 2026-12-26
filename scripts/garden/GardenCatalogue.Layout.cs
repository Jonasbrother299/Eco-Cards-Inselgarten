using Godot;
using static ForestUI;

internal partial class GardenCatalogue
{
	private LineEdit _search;
	private readonly Button[] _filters=new Button[9];
	private readonly Button[] _tiles=new Button[PageSize];
	private readonly TextureRect[] _pictures=new TextureRect[PageSize];
	private readonly Label[] _names=new Label[PageSize];
	private readonly Button[] _pins=new Button[GardenShortcuts.Count];
	private readonly TextureRect[] _quick=new TextureRect[GardenShortcuts.Count];
	private readonly Button[] _dyes=new Button[GardenPaint.Names.Length];
	private readonly TextureRect[] _inks=new TextureRect[GardenPaint.Names.Length];
	private Button _previous,_next,_choose,_turn,_box;
	private bool _windowBox;
	private Label _name,_category,_hint,_number,_found,_pinTip,_swatch,_blank;
	private GardenExhibit _exhibit;
	private static readonly Color Bark=new("3f3523"), Brown=new("705326");

	private static Button Press(Control parent,string id,string title,float x,float y,float width,
		float height,System.Action action,int size=20,bool lit=false)
	{
		var button=Action(parent,id,title,x,y,width,height,size,action,lit);
		button.FocusMode=FocusModeEnum.None;
		return button;
	}

	private static TextureRect Icon(Control parent,float x,float y,float width,float height) =>
		Add(parent,new TextureRect
		{
			ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize, StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,
			TextureFilter=TextureFilterEnum.LinearWithMipmaps, MouseFilter=MouseFilterEnum.Ignore
		},x,y,width,height);

	private void Build(GardenProps garden)
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		MouseFilter=MouseFilterEnum.Stop;
		var frame=Sheet(this,new(1460,876));
		ForestBackdrop.Attach(this,image:"res://assets/garden/Inselgarten.png");
		var book=Panel(frame,16,18,1428,840,Ink,24,2);
		Text(book,"Gartenkatalog",40,13,418,89,51,Paper).AddThemeFontOverride("font",Display);
		_search=Add(book,new LineEdit
		{
			Name="IndexSearch", PlaceholderText="Pflanze, Gebäude oder Material suchen",
			MaxLength=56, ClearButtonEnabled=true, SelectAllOnFocus=true
		},462,26,561,64);
		_search.AddThemeFontOverride("font",Bold);
		_search.AddThemeFontSizeOverride("font_size",22);
		var box=Box(Spruce,Edge,14,2);
		box.ContentMarginLeft=box.ContentMarginRight=14;
		_search.AddThemeStyleboxOverride("normal",box);
		_search.TextChanged+=_=>Search();
		_found=Text(book,"",1026,24,160,67,22,Mint,true,center:true);
		_found.Name="IndexFound";
		Press(book,"IndexBack","Zurück   ·   Esc",1195,26,191,64,()=>Finish(null),21);
		string[] labels={ "Alle","Pflanzen","Bauten","Wasser","Wege","Licht","Ränder","Färbbar","Im Garten" };
		int[] widths={100,167,151,154,124,112,148,151,165};
		int x=42;
		for (int i=0;i<widths.Length;i++)
		{
			var filter=(GardenFilter)i;
			_filters[i]=Press(book,"Index"+filter,labels[i],x,110,widths[i],54,()=>Filter(filter),22);
			x+=widths[i]+9;
		}
		for (int i=0;i<PageSize;i++)
		{
			int slot=i;
			var card=_tiles[i]=Press(book,"IndexTile"+i,"",42+(i%Columns)*171,187+(i/Columns)*143,161,133,
				()=>PickCard(slot));
			card.GuiInput+=e=>
			{
				if (e is InputEventMouseButton { Pressed:true, ButtonIndex:MouseButton.Left, DoubleClick:true })
				{
					PickCard(slot);
					Accept();
				}
			};
			_pictures[i]=Icon(card,12,5,137,91);
			_names[i]=Text(card,"",3,94,155,35,20,Paper,true,center:true);
		}
		_blank=Text(book,"Hier gibt es keine Treffer.\nÄndere die Suche oder wähle „Alle“.",44,325,841,137,27,Fog,true,true,true);
		_previous=Press(book,"IndexPrevious","Zurück",42,621,169,53,()=>MovePage(-1),21);
		_number=Text(book,"",221,621,488,53,22,Gold,true,center:true);
		_next=Press(book,"IndexNext","Weiter",718,621,169,53,()=>MovePage(1),21);

		Text(book,"Schnellplätze",42,691,212,41,23,Gold,true);
		_pinTip=Text(book,"",248,689,644,44,18,Fog,center:true);
		for (int i=0;i<_pins.Length;i++)
		{
			int place=i;
			var pin=_pins[i]=Press(book,"IndexPin"+(i+1),"",42+i*95,738,85,72,()=>PinClick(place));
			pin.GuiInput+=e=>
			{
				if (e is InputEventMouseButton { ButtonIndex:MouseButton.Right, Pressed:true }) Pin(place,default);
			};
			Text(pin,(i+1).ToString(),5,1,18,25,17,Gold,true,center:true);
			_quick[i]=Icon(pin,15,7,65,58);
		}

		var detail=Panel(book,915,187,471,623,new Color("fff0ca"),19,2);
		_name=Text(detail,"",15,7,441,58,35,Bark,true,center:true);
		_name.Name="IndexName";
		_category=Text(detail,"",13,60,445,33,20,Brown,true,center:true);
		_exhibit=Add(detail,new GardenExhibit { Name="Exhibit" },18,96,435,249);
		_exhibit.SetUp(garden);
		for (int i=0;i<_dyes.Length;i++)
		{
			int shade=i;
			var paint=_dyes[i]=Press(detail,"IndexDye"+i,"",22+i*62,357,55,54,()=>ChangeDye(shade));
			_inks[i]=Icon(paint,3,3,49,48);
			paint.TooltipText=GardenPaint.Names[i];
		}
		_swatch=Text(detail,"",16,414,439,38,19,Brown,true,center:true);
		_hint=Text(detail,"",25,451,421,85,19,Ink,wrap:true,center:true);
		_box=Press(detail,"IndexBox","",42,363,387,46,ShowBox,19);
		_turn=Press(detail,"IndexTurn","",20,546,145,59,Turn);
		_choose=Press(detail,"IndexSelect","Wählen   ·   Enter",175,546,276,59,Accept,23,true);
	}
}
