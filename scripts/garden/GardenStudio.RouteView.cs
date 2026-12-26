using Godot;
using static ForestUI;

internal partial class GardenStudio
{
	private Control _routes;
	private Panel _routeHead,_routeLeft,_routeRight,_routeFoot;
	private Label _routeStep,_routeCount,_routeInfo,_routeSummary,_routeSaved;
	private Button _routeExtend,_routeRestart,_routeRemove,_routeBuild,_routeUndo,_routeRedo,_crossings,_routeDye;
	private readonly Button[] _materials=new Button[GardenRoute.Materials.Length];
	private readonly Label[] _routeLabels=new Label[GardenRoute.Materials.Length];
	private readonly Label[] _routeKeys=new Label[GardenRoute.Materials.Length];
	private readonly Button[] _borders=new Button[GardenEdging.Names.Length];
	private readonly Label[] _borderNames=new Label[GardenEdging.Names.Length];
	private readonly TextureRect[] _materialImages=new TextureRect[GardenRoute.Materials.Length];

	private static TextureRect RouteIcon(Control parent,int x,int y,int side) => Add(parent,new TextureRect
	{
		TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps,
		StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,
		ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,MouseFilter=Control.MouseFilterEnum.Ignore
	},x,y,side,side);

	private void BuildRoutes()
	{
		_routes=new Control { Name="GardenRoutes",MouseFilter=Control.MouseFilterEnum.Ignore };
		_palette.AddChild(_routes);
		_routes.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		_routeHead=Panel(_routes,0,0,1440,91,Ink,22,2);
		Text(_routeHead,"Wegeplaner",23,4,270,52,36,Paper).AddThemeFontOverride("font",Display);
		_routeSaved=Text(_routeHead,"",26,52,264,31,17,Mint,true);
		_routeStep=Text(_routeHead,"",295,4,662,81,21,Gold,true,wrap:true,center:true);
		_routeStep.Name="RouteStep";
		_routeUndo=Tool(_routeHead,"RouteUndo","Zurück",969,16,112,59,()=>RouteHistory(false),19);
		_routeRedo=Tool(_routeHead,"RouteRedo","Vor",1093,16,81,59,()=>RouteHistory(true),19);
		Tool(_routeHead,"RouteBack","Zum Plan · Esc",1190,16,228,59,EndRoute,21);
		_routeUndo.TooltipText="Strg+Z   ·   Den letzten Bau rückgängig machen";
		_routeRedo.TooltipText="Strg+Y   ·   Den letzten Bau wiederholen";

		_routeLeft=Panel(_routes,0,0,324,547,Ink,22,2);
		Text(_routeLeft,"Material",23,9,278,52,30,Paper,true);
		for (int i=0;i<_materials.Length;i++)
		{
			int id=i;
			var tool=GardenRoute.Materials[i];
			var item=_materials[i]=Tool(_routeLeft,"RouteMaterial"+(i+1),"",22,63+51*i,280,45,
				()=>RouteMaterial(id));
			_routeKeys[i]=Text(item,(i+1).ToString(),5,0,43,45,19,Gold,true,center:true);
			_materialImages[i]=RouteIcon(item,46,1,43);
			_routeLabels[i]=Text(item,GardenPiece.Name(tool),101,0,172,45,21,Paper,true);
		}
		_routeDye=Tool(_routeLeft,"RouteDye","",22,475,280,53,RouteColour,19);
		_routeDye.TooltipText="C   ·   Andere Farbe für neu gebaute Teile wählen";

		_routeRight=Panel(_routes,0,0,324,547,Ink,22,2);
		_routeSummary=Text(_routeRight,"",22,10,282,52,27,Paper,true);
		_routeSummary.Name="RouteTitle";
		_routeCount=Text(_routeRight,"",23,60,278,35,19,Mint,true);
		_routeCount.Name="RouteCount";
		_routeInfo=Text(_routeRight,"",23,100,278,106,19,Paper,wrap:true);
		_routeInfo.Name="RouteInfo";
		_crossings=Tool(_routeRight,"RouteCrossings","",22,224,280,53,RouteCross,19);
		_crossings.TooltipText="Leertaste   ·   An Kreuzungen Brücken und Tore erlauben oder nur auf freien Feldern bauen.";
		_routeExtend=Tool(_routeRight,"RouteExtend","Verlängern",22,291,151,53,ExtendRoute,19);
		_routeExtend.TooltipText="X   ·   Das Ziel als Wegpunkt behalten und ein neues Ziel wählen.";
		_routeRestart=Tool(_routeRight,"RouteReset","Neu",185,291,117,53,ResetRoute,19);
		_routeRestart.TooltipText="Entf   ·   Alle Markierungen auf dem Plan entfernen";
		_routeRemove=Tool(_routeRight,"RouteRemove","Letzten Punkt lösen",22,355,280,50,RemoveStop,19);
		_routeRemove.TooltipText="Rücktaste oder Rechtsklick   ·   Nur den letzten Punkt entfernen";
		_routeBuild=Tool(_routeRight,"RouteBuild","Bauen   ·   Enter",22,422,280,61,BuildRoute);
		Style(_routeBuild,21,true);
		Tool(_routeRight,"RouteWorld","3D ansehen · B",22,493,280,41,()=>{ EndRoute(); ToggleMap(); },18);

		_routeFoot=Panel(_routes,0,0,1440,196,new("0b2928fc"),19,2);
		Text(_routeFoot,"Beetränder    ·    Q / E",24,7,376,45,24,Paper,true);
		Text(_routeFoot,"Freie Ränder entlang der Strecke schmücken. Vorhandene Ränder bleiben erhalten.",
			406,7,1009,45,20,Mint);
		for (int n=0;n<_borders.Length;n++)
		{
			int id=n;
			var rim=(GardenRim)id;
			var item=_borders[id]=Tool(_routeFoot,"RouteRim"+id,"",19+141*id,58,132,120,()=>RouteBorder(id));
			if (n==0) Text(item,"0",13,9,106,65,41,Fog,true,center:true).Name="RouteZero";
			else RouteIcon(item,25,4,82).Texture=_art.Picture(new(GardenTool.Erase,0,0,rim));
			_borderNames[id]=Text(item,id==0?"Ohne":GardenEdging.Name(rim),1,81,130,33,18,Paper,true,center:true);
		}
	}

	private void ArrangeRoute()
	{
		if (_routes==null) return;
		_routeHead.Position=_top.Position;
		_routeLeft.Position=_map.LeftMargin;
		_routeRight.Position=_map.RightMargin;
		_routeFoot.Position=_shelf.Position;
	}

	private void UpdateRouteTools()
	{
		for (int i=0;i<_materials.Length;i++)
		{
			bool selected=i==_routeMaterial;
			Style(_materials[i],20,selected);
			_routeKeys[i].AddThemeColorOverride("font_color",selected?Ink:Gold);
			_routeLabels[i].AddThemeColorOverride("font_color",selected?Ink:Paper);
			_materialImages[i].Texture=_art.Picture(new(GardenRoute.Materials[i],0,_routeTints[i]));
		}
		for (int i=0;i<_borders.Length;i++)
		{
			bool selected=i==_routeBorder;
			Style(_borders[i],18,selected);
			_borderNames[i].AddThemeColorOverride("font_color",selected?Ink:Paper);
		}
		_borders[0].GetNode<Label>("RouteZero").AddThemeColorOverride("font_color",_routeBorder==0?Ink:Fog);
		var brush=RouteBrush;
		_routeDye.Disabled=!brush.Paintable;
		_routeDye.Text=brush.Paintable?GardenPaint.Names[brush.Tint]+"   ·   Farbe C":"Naturfarbe";
		_crossings.Disabled=brush.Tool is GardenTool.Hedge or GardenTool.Garland;
		_crossings.Text=_crossings.Disabled?"Ohne Umbau":_cross?"Brücken & Tore   ·   an":"Brücken & Tore   ·   aus";
		Style(_crossings,19,_cross);
	}
}
