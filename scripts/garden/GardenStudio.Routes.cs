using Godot;
using System;
using System.Collections.Generic;
using static ForestUI;
using Problem=GardenRoute.Problem;

internal partial class GardenStudio
{
	private bool Routing => _routes?.Visible==true;
	private int _routeMaterial,_routeBorder;
	private readonly int[] _routeTints=new int[GardenRoute.Materials.Length];
	private bool _cross=true,_extending;
	private readonly List<HexCoord> _pins=new();
	private GardenRoute _route;
	private string _routeReceipt;
	private bool Waiting => _pins.Count<2 || _extending;
	private GardenPiece RouteBrush => new(GardenRoute.Materials[_routeMaterial],0,
		_routeTints[_routeMaterial],(GardenRim)_routeBorder);

	private void StartRoute()
	{
		CancelMove();
		_pressing=false;
		if (!OnMap) ToggleMap();
		if (_routes==null)
		{
			BuildRoutes();
			for (int i=0;i<_routeTints.Length;i++) _routeTints[i]=_tints[(int)GardenRoute.Materials[i]];
		}
		int tool=Array.IndexOf(GardenRoute.Materials,Brush.Tool);
		if (tool>=0)
		{
			_routeMaterial=tool;
			_routeTints[tool]=Brush.Tint;
		}
		if (Edging) _routeBorder=(int)Brush.Rim;
		ArrangeRoute();
		_routes.Show();
		_top.Hide();
		_shelf.Hide();
		_tip.Hide();
		_map.Hover(null);
		UpdateRouteTools();
		ResetRoute();
	}

	private void EndRoute()
	{
		_routes.Hide();
		_top.Show();
		_shelf.Show();
		_route=null;
		_pins.Clear();
		UpdatePalette();
	}

	private void RouteMaterial(int id)
	{
		_routeMaterial=id;
		_routeReceipt=null;
		UpdateRouteTools();
		ShowRoute();
	}

	private void RouteColour()
	{
		if (!RouteBrush.Paintable) return;
		_routeTints[_routeMaterial]=(RouteBrush.Tint+1)%GardenPaint.Names.Length;
		RouteMaterial(_routeMaterial);
	}

	private void RouteBorder(int id)
	{
		_routeBorder=Mathf.PosMod(id,_borders.Length);
		RouteMaterial(_routeMaterial);
	}

	private void RouteCross()
	{
		if (_crossings.Disabled) return;
		_cross=!_cross;
		RouteMaterial(_routeMaterial);
	}

	private void MarkStop(bool extend=false)
	{
		if (_field==null) return;
		_routeReceipt=null;
		var cell=_field.Coord;
		if (GardenRoute.Stop(Plan,RouteBrush,cell,out _)!=Problem.None)
		{
			ShowRoute(cell);
			return;
		}
		if (!Waiting && !(extend && _pins.Count<9)) _pins.RemoveAt(_pins.Count-1);
		if (_pins.Count==0 || !_pins[^1].Equals(cell)) _pins.Add(cell);
		_extending=false;
		ShowRoute();
	}

	private void ExtendRoute()
	{
		if (_routeExtend.Disabled) return;
		_extending=true;
		ShowRoute();
	}

	private void RemoveStop()
	{
		_routeReceipt=null;
		_extending=false;
		if (_pins.Count>0) _pins.RemoveAt(_pins.Count-1);
		ShowRoute();
	}

	private void ClearStops()
	{
		_pins.Clear();
		_extending=false;
		_routeReceipt=null;
	}

	private void ResetRoute()
	{
		ClearStops();
		ShowRoute();
	}

	private void BuildRoute()
	{
		if (_routeBuild.Disabled || _route?.CanBuild!=true || Waiting) return;
		var next=_route.Plan;
		int count=_route.Changes;
		ClearStops();
		_sounds.Place(RouteBrush.Tool);
		Commit(next);
		_routeReceipt=count==1?"Ein Feld gebaut":$"{count} Felder gebaut";
		ShowRoute();
	}

	private void RouteHistory(bool redo)
	{
		ClearStops();
		StepHistory(redo);
		ShowRoute();
	}

	private void ShowRoute() => ShowRoute(null);

	private void ShowRoute(HexCoord? invalid)
	{
		_routeUndo.Disabled=!_history.CanUndo;
		_routeRedo.Disabled=!_history.CanRedo;
		_routeSaved.Text=_saveFailed?"Speichern fehlgeschlagen":$"Garten {_slot.Number}  ·  {Plan.Count}/60";
		_routeSaved.AddThemeColorOverride("font_color",_saveFailed?Danger:Mint);
		_routeRemove.Disabled=_routeRestart.Disabled=_pins.Count==0;
		var active=_field?.Coord??GardenShore.Landing;
		bool preview=Waiting && _pins.Count>0 && !_pins[^1].Equals(active);
		var marks=new HexCoord[_pins.Count+(preview?1:0)];
		_pins.CopyTo(marks);
		if (preview) marks[^1]=active;
		var brush=RouteBrush;
		_route=marks.Length>1 ? GardenRoute.Join(Plan,brush,_cross,marks) : null;
		var error=_route?.Error??Problem.None;
		if (invalid is { } rejected) error=GardenRoute.Stop(Plan,brush,rejected,out _);
		else if (_pins.Count==1 && !preview) error=GardenRoute.Stop(Plan,brush,_pins[0],out _);
		bool bad=error!=Problem.None;
		bool proposal=!bad && _route?.Valid==true;
		var result=_route?.Plan??Plan;
		var water=new GardenWater(result);
		_map.ShowRoute(Plan,_route,active,marks,bad,water);
		_routeCount.Text=_pins.Count switch
		{
			0=>"Start und Ziel wählen",1=>"1 Punkt   ·   Ziel wählen",
			_=>$"{_pins.Count} Punkte   ·   "+(Waiting?"Verlängern":"abgesteckt")
		};
		_routeExtend.Disabled=Waiting || !proposal || _pins.Count>=9;
		_routeBuild.Disabled=Waiting || !proposal || !_route.CanBuild;
		_routeStep.Text=_pins.Count==0 ? "Klick oder Pfeile und Enter setzen den Start." :
			Waiting ? "Wähle ein Ziel. Ein Klick oder Enter steckt die Strecke ab." :
			!proposal ? "Versuche ein anderes Ziel oder löse den letzten Punkt." :
			"Ziel ändern per Klick   ·   X verlängert   ·   Rechtsklick löst den letzten Punkt.";
		_routeSummary.AddThemeColorOverride("font_color",bad?Danger:Paper);
		if (bad)
		{
			_routeSummary.Text=error==Problem.Unreachable?"Kein Durchgang":"Anderer Punkt";
			_routeInfo.Text=error switch
			{
				Problem.Oak=>"Die alte Eiche bleibt stehen. Plane um sie herum.",
				Problem.Door=>"Der Eingang braucht ein freies Feld oder einen Weg vor der Tür.",
				Problem.Blocked when brush.Path=>"Hier steht schon etwas. Wähle eine Wiese, einen Weg oder ein Haus mit Eingang.",
				Problem.Blocked=>"Belegt. Wähle eine Wiese oder ein passendes Stück der Strecke.",
				_ when !_cross && !_crossings.Disabled=>"Keine freie Strecke. Versuche es mit Brücken und Toren.",
				_=>"Die Strecke ist versperrt. Wähle einen anderen Punkt oder schaffe eine Lücke."
			};
			return;
		}
		if (!proposal)
		{
			_routeSummary.Text=_routeReceipt??(_pins.Count==0?"Neue Strecke":"Ziel wählen");
			_routeInfo.Text=_routeReceipt!=null ? "Mit Strg+Z nimmst du den Bau zurück. B zeigt dir das Ergebnis in 3D." :
				brush.Path ? "Plane von Tür zu Tür oder bis zum Steg. Der Weg führt um bepflanzte Beete herum." :
				brush.Water ? "Beginne an einer Quelle oder einem Brunnen. Das Wasser erreicht alle Beete am Bach." :
				brush.Lamp ? "Verbinde Laternen mit einer Lichterkette. Am Abend leuchten die Lampen." :
				"Mauer und Zaun können einen Weg am Tor queren. Hecken bleiben geschlossen.";
			return;
		}
		_routeSummary.Text=_route.Changes switch
		{
			0=>"Schon verbunden",1=>"Ein Feld ändern",_=>$"{_route.Changes} Felder ändern"
		};
		_routeInfo.Text=RouteNotes(brush,water);
	}

	private string RouteNotes(GardenPiece brush,GardenWater water)
	{
		int spans=_route.Bridges, gates=_route.Gates;
		string built=spans==0?"":spans==1?"1 Brücke":$"{spans} Brücken";
		if (gates!=0) built+=(spans==0?"":" und ")+(gates==1?"1 Tor":$"{gates} Tore");
		if (built.Length>0) built+=" in Orange. ";
		if (brush.Water)
			return built+(!water.Flows(_route.Cells[0])?"Dem Bach fehlt noch eine Quelle.":
				$"Insgesamt {water.Watered} Beete bewässert, {water.Running} Anlagen in Betrieb.");
		if (brush.Path && _route.Plan.PathsFrom(GardenShore.Landing).Contains(_route.Cells[0]))
			return built+"Die Strecke ist mit der Mühlenbrücke verbunden.";
		return built+(_route.Changes==0?"Hier ist nichts mehr zu bauen. Wähle einen neuen Punkt.":
			"Türkis zeigt neue Felder. Bestehende Beete bleiben stehen.");
	}

	private bool RouteInput(InputEvent e)
	{
		if (e is not InputEventKey { Pressed:true } key) return false;
		if (key.Echo && key.Keycode is not (Key.Up or Key.Down or Key.Left or Key.Right)) return true;
		if (key.CtrlPressed || key.MetaPressed)
		{
			if (key.Keycode is Key.Z or Key.Y) RouteHistory(key.Keycode==Key.Y || key.ShiftPressed);
			return true;
		}
		switch (key.Keycode)
		{
			case Key.Escape or Key.W: EndRoute(); break;
			case Key.B: EndRoute(); ToggleMap(); break;
			case Key.C: RouteColour(); break;
			case Key.X: ExtendRoute(); break;
			case Key.Q: RouteBorder(_routeBorder-1); break;
			case Key.E: RouteBorder(_routeBorder+1); break;
			case Key.Key0: RouteBorder(0); break;
			case Key.Space: RouteCross(); break;
			case Key.Delete: ResetRoute(); break;
			case Key.Backspace: RemoveStop(); break;
			case Key.Enter or Key.KpEnter:
				if (Waiting) MarkStop();
				else BuildRoute();
				break;
			case >=Key.Key1 and <=Key.Key7: RouteMaterial((int)key.Keycode-(int)Key.Key1); break;
			case Key.Home or Key.Up or Key.Down or Key.Left or Key.Right:
				if (!Waiting) RemoveStop();
				var step=key.Keycode switch
				{
					Key.Up=>Vector2.Up, Key.Left=>Vector2.Left, Key.Right=>Vector2.Right, _=>Vector2.Down
				};
				Select(key.Keycode==Key.Home?_board.GetTileView(GardenShore.Landing):NextField(step)??_field);
				break;
		}
		return true;
	}

	private void RoutePointer(InputEvent e)
	{
		if (e is InputEventMouseMotion motion)
		{
			if (Waiting && Hit(motion.Position) is { } tile) Select(tile);
			return;
		}
		if (e is not InputEventMouseButton { Pressed:true } click) return;
		if (click.ButtonIndex==MouseButton.Right) RemoveStop();
		else if (click.ButtonIndex==MouseButton.Left && Hit(click.Position) is { } point)
		{
			Select(point);
			MarkStop(click.ShiftPressed);
		}
		else return;
		GetViewport().SetInputAsHandled();
	}
}
