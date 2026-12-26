using Godot;
using System;
using static ForestUI;
using static Godot.Mathf;

internal partial class GardenMap
{
	private Panel _stock, _detail;
	private int _tab=-1, _roads;
	private Label _heading;
	private readonly Label[] _titles = new Label[10];
	private readonly TextureRect[] _thumbs = new TextureRect[10];
	private Label _free, _existing, _placing, _pathCount, _pathTip;
	private TextureRect _currentIcon, _brushIcon;
	private GardenPaint _art;
	private Button _set, _focus, _move;
	private HexCoord? _origin;
	private readonly int[] _numbers = new int[GardenPiece.Count];
	private readonly int[] _rims = new int[GardenEdging.Names.Length];
	private readonly Label[] _counts = new Label[10];

	internal void Build(HexCoord landing, GardenPaint art, Action place, Action focus, Action move, Action duplicate, Action planRoute)
	{
		_landing = landing;
		MouseFilter = MouseFilterEnum.Ignore;
		TextureFilter = TextureFilterEnum.LinearWithMipmaps;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_stock = Panel(this,0,0,324,547,Ink,22,2);
		_heading=Text(_stock,"",21,12,174,49,24,Paper,true);
		_free = Text(_stock,"",22,59,171,35,18,Mint);
		var routes=Action(_stock,"RouteMode","Planer · W",196,10,113,43,17,planRoute);
		routes.FocusMode=FocusModeEnum.None;
		routes.TooltipText="Wege, Bäche oder Zäune mit Start und Ziel anlegen. Über dem Bach entsteht eine Brücke.";
		var groups=Action(_stock,"GroupMode","Gruppe · D",196,58,113,43,17,duplicate);
		groups.FocusMode=FocusModeEnum.None;
		groups.TooltipText="Kopiere ein Beet mit einem oder zwei Ringen. Drehe, spiegle und bewahre es für weitere Gärten auf.";
		_art=art;
		for (int i=1;i<=GardenPiece.PerPage;i++)
		{
			int y=106+(i-1)*47;
			_thumbs[i]=Mini(_stock,22,y,43);
			_titles[i]=Text(_stock,"",79,y,178,42,20,Paper);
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
		_move = Action(_detail,"MoveBed","Versetzen · M",24,340,164,57,18,move);
		_move.TooltipText="Objekt versetzen oder zwei Felder tauschen. Alt + Ziehen funktioniert auch in 3D.";
		_focus = Action(_detail,"FocusBed","Nah",198,340,102,57,19,focus);
		_set.FocusMode = _move.FocusMode = _focus.FocusMode = FocusModeEnum.None;
		_focus.TooltipText = "In die 3D-Ansicht wechseln und dieses Feld heranholen.";
		_pathCount = Text(_detail,"",24,416,282,41,23,Gold,true);
		_pathCount.Name="MapInfo";
		_pathTip = Text(_detail,"",24,461,282,62,19,Paper,wrap:true);
		_pathTip.Name="MapTip";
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

	internal Vector2 LeftMargin => _stock.Position;
	internal Vector2 RightMargin => _detail.Position;

	private void Arrange()
	{
		float margin = Max(35,(Size.X-1500)*.5f+44);
		_stock.Position = new(margin,Center.Y-273);
		_detail.Position = new(Size.X-margin-324,Center.Y-273);
		QueueRedraw();
	}

	internal void Present(GardenPlan plan,HexCoord active,GardenPiece brush,int tab,GardenPattern pattern,
		bool paths,bool water,HexCoord? origin,GardenProject project)
	{
		bool changed=_groupSource!=null || _routeSource!=null || !plan.SameBeds(_plan);
		if (_groupSource!=null || _routeSource!=null)
		{
			_routeSource=null;
			_track=null;
			_routeMarks=null;
			_groupSource=null;
			_placingGroup=null;
			_stock.Show();
			_detail.Show();
		}
		_plan=plan;
		if (changed)
		{
			Array.Clear(_numbers);
			Array.Clear(_rims);
			_roads=0;
			foreach (var cell in GardenPlan.Fields)
			{
				var content=plan.At(cell);
				int type=(int)content.Tool;
				_numbers[type]++;
				if (content.Mixed && content.Tool!=content.Second.Tool) _numbers[(int)content.Second.Tool]++;
				_rims[(int)content.Rim]++;
				if (content.Path) _roads++;
			}
			_linked=plan.PathsFrom(_landing);
			_flow=new GardenWater(plan);
		}
		bool edging=tab==GardenEdging.Tab;
		if (_tab!=tab || changed)
		{
			int free=edging ? _rims[0] : _numbers[0];
			_free.Text=edging ? $"{60-free} mit Rand" : free switch
			{
				0=>"Alle Felder belegt", 1=>"Ein Feld frei", _=>$"{free} freie Felder"
			};
			_heading.Text=edging?"Beetränder":GardenPiece.Pages[tab];
			for (int i=1;i<=GardenPiece.PerPage;i++)
			{
				var tool=edging?GardenTool.Erase:GardenPiece.Slot(tab,i);
				_counts[i].Text=(edging?_rims[i]:_numbers[(int)tool]).ToString();
				if (_tab==tab) continue;
				var rim=edging ? (GardenRim)i : GardenRim.None;
				_titles[i].Text=edging?GardenEdging.Name(rim):tool==GardenTool.Pier?"Steg & Brücke":GardenPiece.Name(tool);
				_thumbs[i].Texture=_art.Tool(new(tool,0,0,rim));
			}
			_tab=tab;
		}
		_active=active;
		_brush=brush.Normalized();
		_pattern=pattern;
		_paths=paths;
		_water=water;
		_origin=origin;
		var piece=plan.At(active);
		bool oak=active.Equals(default);
		bool empty=!oak && piece.Empty;
		_currentIcon.Texture=empty ? null : _art.Picture(piece);
		_existing.Text=oak ? "Alte Eiche" : empty ? "Freie Wiese" : Describe(piece);
		_placing.Text=edging && origin==null ? GardenEdging.Name(brush.Rim) : Describe(_brush);
		_brushIcon.Texture=_art.Tool(brush);
		bool Matches(GardenPiece old,GardenPiece next) => origin!=null ? old==next :
			edging ? old.Rim==next.Rim : old==(next with { Rim=old.Rim });
		bool same=Matches(piece,_brush);
		int count=1;
		if (!oak && pattern!=GardenPattern.Single)
		{
			Span<(HexCoord At,GardenPiece Brush)> points=stackalloc (HexCoord,GardenPiece)[6];
			count=GardenPlan.Copies(active,brush,pattern,points);
			for (int n=1;n<count;n++)
				if (!Matches(plan.At(points[n].At),points[n].Brush)) same=false;
		}
		bool blocked=!_brush.Fits(active) || origin is { } from && !piece.Fits(from);
		_set.Disabled=oak || same || blocked;
		_set.Text=oak ? "Die Eiche bleibt" : blocked ? active.Equals(_landing) ? "Brücke freihalten" :
			_brush.Drawbridge ? "Kein Übergang" : "Nur am Ufer" : same ? "Schon gesetzt" :
			edging ? brush.Rim==0 ? "Rand weg   ·   Enter" : "Säumen   ·   Enter" :
			brush.Tool==GardenTool.Erase ? "Entfernen   ·   Enter" :
			count>1 ? $"{count} Felder   ·   Enter" : piece.Tool==GardenTool.Erase ? "Setzen   ·   Enter" :
			piece.Tool==brush.Tool && piece.Drawbridge!=brush.Drawbridge ? "Umbauen  ·  Enter" :
			piece.Tool==brush.Tool && piece.Tint!=brush.Tint ? "Färben  ·  Enter" :
			piece.Tool==brush.Tool ? "Ausrichten  ·  Enter" : "Ersetzen   ·   Enter";
		_move.Disabled=origin==null && (oak || empty);
		_move.Text=origin!=null?"Abbruch · Esc":"Versetzen · M";
		if (_brush.Quay || blocked)
		{
			if (origin!=null && !blocked && !oak && !same)
				_set.Text=empty?"Versetzen   ·   Enter":"Tauschen   ·   Enter";
			_pathCount.Text=_brush.Drawbridge ? "Zum Waldufer" : "Am Ufer";
			_pathTip.Text=_brush.Drawbridge ? "Türkis zeigt freie Übergänge. Mit R zurück zum Steg." :
				_brush.Tool==GardenTool.Pier ? "Türkis zeigt Bauplätze. R verlängert den Steg zur Brücke." :
				_brush.Quay ? "Türkis zeigt die Bauplätze. Die Mühlenbrücke bleibt frei." :
				"Beim Tausch muss der Steg am Wasser bleiben.";
		}
		else if (origin!=null)
		{
			if (!oak && !same) _set.Text=empty?"Versetzen   ·   Enter":"Tauschen   ·   Enter";
			if (active.Equals(origin.Value)) _set.Text="Ziel wählen";
			_pathCount.Text="Versetzen";
			_pathTip.Text="Freies Feld anklicken oder zwei Plätze tauschen.";
		}
		else if (_water && piece.Orders)
		{
			var order=_flow.Delivery(active);
			var (title,hint)=OrderInfo(piece.Tool,order);
			_pathCount.Text=title;
			_pathTip.Text=hint;
		}
		else if (_water && piece.Tool==GardenTool.Market)
		{
			int stock=_flow.Stock(active);
			_pathCount.Text=$"Ernte   ·   {System.Numerics.BitOperations.PopCount((uint)stock)}/3 Körbe";
			_pathTip.Text=stock==7 ? "Alle Körbe voll! Gold zeigt die Lieferanten." : "Es fehlt noch\n"+Missing[stock];
		}
		else if (_water)
		{
			_pathCount.Text=$"Wasser   ·   {_flow.Wet}/{_flow.Total}";
			_pathTip.Text=_flow.Wet==0 ? "Setze eine Quelle oder einen Brunnen an den Bach." :
				_flow.Wet<_flow.Total ? "Blau fließt. Den braunen Feldern fehlt der Zulauf." :
				$"{_flow.Running} in Betrieb\n{_flow.Watered} Beete bewässert";
		}
		else if (!_paths && GardenBoxes.Fits(piece.Tool) && (edging || GardenBoxes.Bloom(piece.Rim)))
		{
			var rim=edging ? brush.Rim : piece.Rim;
			_pathCount.Text=GardenBoxes.Bloom(rim) ? "Kasten   ·   "+GardenBoxes.Name(rim) : "Blumenkästen";
			_pathTip.Text=!GardenBoxes.Bloom(rim) ? "Mit Rand 1 bis 5 blüht auch das Gebäude." :
				piece.Tool switch
				{
					GardenTool.Townhouse=>"Zwei Blumenkästen am Balkongeländer.",
					GardenTool.Cafe=>"Zwei Kästen über der Markise.",
					GardenTool.Beacon=>"Vier Kästen an der Galerie über dem Fluss.",
					GardenTool.Windtower=>"Drei Kästen unter den runden Fenstern.",
					GardenTool.Market=>"Zwei Kästen an den Seiten des Marktstands.",
					GardenTool.Boathouse=>"Zwei Kästen außen an der Wand zum Fluss.",
					GardenTool.Greenhouse=>"Zwei Kästen am hinteren Fenster.",
					_=>"Zwei Kästen unter den Seitenfenstern."
				};
		}
		else if (!_paths && !edging && piece.Orders && project==null)
		{
			var order=_flow.Delivery(active);
			_pathCount.Text=OrderInfo(piece.Tool,order).Title;
			_pathTip.Text="K zeigt die Lieferanten und was hier noch fehlt.";
		}
		else if (edging && !_paths)
		{
			_pathCount.Text="Zweite Ebene   ·   U";
			_pathTip.Text="Gleiche Ränder verbinden sich. Die Mitte bleibt frei bebaubar.";
		}
		else if (!_paths && project!=null)
		{
			_pathCount.Text=project.Title+"   ·   N";
			int todo=Array.FindIndex(project.Steps,s=>!s.Done);
			_pathTip.Text=todo<0?"Alle drei Ziele sind erreicht. N öffnet das Album.":
				project.Steps[todo].Label+"   ·   "+project.Steps[todo].Number;
		}
		else
		{
			_pathCount.Text=$"Vom Steg aus   ·   {_linked.Count}/{_roads}";
			_pathTip.Text=!_paths ? "Rechtsklick wählt ein Feld. L zeigt die Wege zum Steg." :
				_linked.Count==0 ? "Setze einen Weg direkt an die Brücke." :
				"Goldene Wege führen bis zur Brücke. L zeigt alle Felder.";
		}
		QueueRedraw();
	}

	private static (string Title,string Hint) OrderInfo(GardenTool tool,GardenDelivery order)
	{
		int total=order.Amount;
		const string range="Bis zu drei Felder weit.";
		return tool switch
		{
			GardenTool.Windtower=>($"Mehl   ·   {total}/1", total==0?"Weizen am Wasser pflanzen.\n"+range:
				"Der Weizen ist gemahlen.\nGold zeigt die Felder."),
			GardenTool.Bakery=>($"Brot   ·   {total}/1", total==0?"Windmühle mit Mehl fehlt.\n"+range:
				"Die Windmühle liefert Mehl.\nBlau zeigt den Weizen."),
			GardenTool.Cafe=>($"Café   ·   {total}/3", total==3?"Kuchen · Limo · Minztee\nGold zeigt die Lieferanten.":
				"Es fehlt noch\n"+Ingredients[order.Contents]),
			GardenTool.Bistro=>($"Tisch   ·   {total}/3", total==0?"Ein Café mit Angebot fehlt.\n"+range:
				total==3?"Kuchen · Limo · Minztee\nGold zeigt das Café.":"Im Café fehlt noch\n"+Dishes[order.Contents]),
			GardenTool.Florist=>($"Sträuße   ·   {total}/3", total==3?"Drei Sorten frisch gebunden.\nGold zeigt die Beete.":
				"Verschiedene Blumen direkt am Wasser pflanzen."),
			_=>($"Wagen   ·   {total}/3",total==0?"Blumenladen mit Ware fehlt.\n"+range:
				total==3?"Der Blumenladen liefert.\nBlau zeigt die Beete.":"Im Blumenladen fehlen noch weitere Blumensorten.")
		};
	}

	// Indexed by the baked goods, lemonade and tea bits of a café order.
	private static readonly string[] Ingredients=
	{
		"Brot · Zitrone · Minze","Zitrone · Minze","Brot · Minze","Minze",
		"Brot · Zitrone","Zitrone","Brot"
	};

	private static readonly string[] Dishes=
	{
		"Kuchen · Limo · Minztee","Limo · Minztee","Kuchen · Minztee","Minztee",
		"Kuchen · Limo","Limo","Kuchen"
	};

	private static readonly string[] Missing=
	{
		"Obst · Gemüse · Kräuter","Gemüse · Kräuter","Obst · Kräuter","Kräuter",
		"Obst · Gemüse","Gemüse","Obst"
	};

	private static string Describe(GardenPiece p)
	{
		if (p.Tool==GardenTool.Erase && p.Rim!=0) return GardenEdging.Name(p.Rim);
		if (p.Mixed) return GardenPiece.Name(p.Tool)+"\n+ "+GardenPiece.Name(p.Second.Tool)+$"\n{p.Turn*60}°"+(p.Rim!=0?" · "+GardenEdging.Name(p.Rim):"");
		string name=p.Title;
		if (p.Rotates) name+=$"\n{p.Turn*60}°";
		if (p.Tint!=0) name+=(p.Rotates ? " · " : "\n")+GardenPaint.Names[p.Tint];
		if (p.Rim!=0) name+="\n+ "+GardenEdging.Name(p.Rim);
		return name;
	}
}
