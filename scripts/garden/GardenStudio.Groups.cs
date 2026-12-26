using Godot;
using static ForestUI;

internal partial class GardenStudio
{
	private int _rings=1, _confirmCard;
	private bool _replaceBeds,_replaceShown;
	private GardenGroup _copy,_lastCopy;
	private readonly GardenSlot[] _groupFiles=new GardenSlot[3];
	private readonly GardenGroup[] _stored=new GardenGroup[3];
	private bool Grouping => _groups?.Visible==true;
	private HexCoord Pivot => _field?.Coord??default;

	private void StartGroup()
	{
		CancelMove();
		_pressing=false;
		if (!OnMap) ToggleMap();
		if (_groups==null) BuildGroups();
		ArrangeGroup();
		_groups.Show();
		_top.Hide();
		_shelf.Hide();
		_tip.Hide();
		_map.Hover(null);
		ChooseRings(_rings);
	}

	private void EndGroup()
	{
		_groups.Hide();
		_top.Show();
		_shelf.Show();
		_copy=null;
		_map.Hover(null);
		UpdatePalette();
	}

	private void GroupWorld()
	{
		EndGroup();
		ToggleMap();
	}

	private void ChooseRings(int rings)
	{
		_rings=rings;
		_copy=null;
		_replaceBeds=false;
		Style(_groupSmall,21,rings==1);
		Style(_groupLarge,21,rings==2);
		ShowGroup();
	}

	private void TakeGroup()
	{
		if (_copy!=null) { ChooseRings(_rings); return; }
		var content=GardenGroup.Capture(Plan,Pivot,_rings);
		if (content.Count==0) return;
		HoldGroup(content);
	}

	private void HoldGroup(GardenGroup group)
	{
		_lastCopy=_copy=group;
		_replaceBeds=false;
		ShowGroup();
	}

	private void ChangeGroup(bool mirror)
	{
		if (_copy==null) return;
		_lastCopy=_copy=mirror?_copy.Mirror():_copy.Rotate();
		ShowGroup();
	}

	private void UseLastGroup()
	{
		if (_lastCopy!=null) HoldGroup(_lastCopy);
		else
		{
			foreach (var saved in _stored)
				if (saved!=null) { HoldGroup(saved); return; }
			_groupStep.Text="Die Ablage ist leer. Wähle eine Gruppe und drücke C.";
		}
	}

	private void ToggleReplace()
	{
		if (_copy==null) return;
		_replaceBeds=!_replaceBeds;
		ShowGroup();
	}

	private void GroupHistory(bool redo)
	{
		StepHistory(redo);
		ShowGroup();
	}

	private void PlaceGroup()
	{
		if (_copy==null) { TakeGroup(); return; }
		var proposal=_copy.AtTarget(Plan,Pivot,_replaceBeds);
		if (!proposal.CanSet) return;
		foreach (var cell in GardenPlan.Fields)
		{
			var piece=proposal.Preview.At(cell);
			if (piece==Plan.At(cell)) continue;
			_sounds.Place(piece.Tool);
			break;
		}
		Commit(proposal.Preview);
		_replaceBeds=false;
		ShowGroup();
		_groupStep.Text=proposal.Changes==1?"Ein Feld gesetzt. Strg+Z macht den Schritt rückgängig.":
			$"{proposal.Changes} Felder gesetzt. Strg+Z nimmt die Gruppe zurück.";
	}

	private void LoadCard(int i)
	{
		var file=_groupFiles[i];
		_stored[i]=GardenGroup.Open(file.Plan);
		var item=_stored[i];
		bool occupied=file.Damaged || file.Plan?.Count>0;
		string caption=item!=null?SizeOf(item):occupied?"Beschädigt":"Frei";
		_slotText[i].Text=$"Platz {i+1}   ·   {caption}";
		_remembered[i].ShowGroup(item);
		_takeStored[i].Disabled=item==null;
		_clearStored[i].Disabled=!occupied;
		_writeStored[i].Text=occupied?"Ersetzen":"Merken";
	}

	private void Recall(int i)
	{
		if (_stored[i]==null) return;
		HoldGroup(_stored[i]);
		if (_groupFiles[i].Recovered) _groupStep.Text="Gruppe aus der Sicherung gelesen. Wähle den Zielort.";
	}

	private void StoreGroup(int i,bool clear)
	{
		var file=_groupFiles[i];
		if (!clear && _copy==null) return;
		int request=(i+1)*(clear?-1:1);
		if (_confirmCard!=request && (file.Damaged || file.Plan?.Count>0))
		{
			ResetConfirmation();
			_confirmCard=request;
			var action=clear?_clearStored[i]:_writeStored[i];
			action.Text="Bestätigen";
			_groupStep.Text=clear?$"Platz {i+1} leeren? Der Garten bleibt erhalten.":
				$"Gruppe auf Platz {i+1} ersetzen? Bestätige unten.";
			return;
		}
		bool success=file.PreserveDamaged() && file.Save(clear?new GardenPlan():_copy.Pack());
		LoadCard(i);
		ShowGroup();
		_groupStep.Text=!success?"Die Ablage konnte nicht gespeichert werden.":
			clear?$"Platz {i+1} ist wieder frei.":$"Auf Platz {i+1} für alle drei Gärten gemerkt.";
	}

	private void ResetConfirmation()
	{
		if (_confirmCard<0) _clearStored[-1-_confirmCard].Text="Leeren";
		if (_confirmCard>0) LoadCard(_confirmCard-1);
		_confirmCard=0;
	}

	private static string SizeOf(GardenGroup g) => g.Count==1 ? "1 Teil" : $"{g.Count} Teile";

	private void ShowGroup()
	{
		ResetConfirmation();
		bool capture=_copy==null;
		var item=_copy??GardenGroup.Capture(Plan,Pivot,_rings);
		_heldCard.ShowGroup(item,capture?_rings:0);
		_groupCount.Text=SizeOf(item)+(capture?" im Bereich":" kopiert");
		_groupStep.Text=capture?"Klick oder Pfeile wählen die Mitte. C kopiert das Beet.":
			"Ziel wählen   ·   Enter setzt   ·   Strg+Z zurück";
		_groupTake.Text=capture?"Kopieren · C":"Neu wählen · C";
		_groupTake.Disabled=capture && item.Count==0;
		_groupUndo.Disabled=!_history.CanUndo;
		_groupRedo.Disabled=!_history.CanRedo;
		_groupSaveState.Text=_saveFailed?"Speichern fehlgeschlagen":$"Garten {_slot.Number}  ·  {Plan.Count}/60";
		_groupSaveState.AddThemeColorOverride("font_color",_saveFailed?Danger:Mint);
		_overwrite.Disabled=_turnGroup.Disabled=_flipGroup.Disabled=capture;
		var packed=_copy?.Pack();
		for (int i=0;i<3;i++)
			_writeStored[i].Disabled=capture || _groupFiles[i].Plan==packed && !_groupFiles[i].Recovered;
		if (_replaceShown!=_replaceBeds)
		{
			_replaceShown=_replaceBeds;
			Style(_overwrite,20,_replaceBeds);
		}
		_overwrite.Text=_replaceBeds?"Auch belegte Felder":"Nur freie Felder";
		var proposal=_copy?.AtTarget(Plan,Pivot,_replaceBeds)??default;
		_groupSet.Disabled=!proposal.CanSet;
		if (capture)
		{
			_groupTarget.Text="In allen Gärten";
			_groupInfo.Text="Lade eine Gruppe aus der Ablage oder kopiere links ein Stück deiner Insel.";
		}
		else if (!proposal.Fits)
		{
			_groupTarget.Text="Kein Platz";
			_groupInfo.Text=proposal.Shore?"Stege und Türme brauchen ein freies Ufer. Drehe die Gruppe oder gehe an den Rand.":
				proposal.Oak?"Die Eiche steht im Weg. Wähle eine andere Stelle.":
				"Die Gruppe ragt ins Wasser. Drehe sie oder wähle ein Feld weiter innen.";
		}
		else
		{
			_groupTarget.Text=proposal.Changes switch
			{
				0=>"Keine Änderung",1=>"1 Feld setzen",_=>$"{proposal.Changes} Felder setzen"
			};
			int n=proposal.Occupied;
			_groupInfo.Text=n==0
				? proposal.Changes==0?"Hier steht diese Gruppe schon. Wähle ein anderes Feld.":"Hellblau zeigt die neuen Felder. Die Lücken bleiben erhalten."
				: _replaceBeds
					? n==1?"1 belegtes Feld wird ersetzt. Orange markiert es im Plan.":$"{n} belegte Felder werden ersetzt. Orange markiert sie im Plan."
					: n==1?"1 belegtes Feld bleibt erhalten. Gold zeigt es im Plan.":$"{n} belegte Felder bleiben erhalten. Gold zeigt sie im Plan.";
		}
		_groupTarget.AddThemeColorOverride("font_color",capture?Gold:proposal.CanSet?Mint:Danger);
		_map.ShowGroup(Plan,Pivot,_rings,_copy,proposal);
	}

	private bool GroupInput(InputEvent e)
	{
		if (e is InputEventMouseMotion)
		{
			if (GetViewport().GuiGetHoveredControl()!=null) _map.Hover(null);
			return false;
		}
		if (e is not InputEventKey { Pressed:true } key) return false;
		_map.Hover(null);
		if (key.Echo && key.Keycode is not (Key.Up or Key.Down or Key.Left or Key.Right)) return true;
		if (key.CtrlPressed || key.MetaPressed)
		{
			if (key.Keycode==Key.V) UseLastGroup();
			else if (key.Keycode==Key.C) { ChooseRings(_rings); TakeGroup(); }
			else if (key.Keycode is Key.Z or Key.Y) GroupHistory(key.Keycode==Key.Y || key.ShiftPressed);
			return true;
		}
		switch (key.Keycode)
		{
			case Key.Escape or Key.D: EndGroup(); break;
			case Key.B: GroupWorld(); break;
			case Key.C: TakeGroup(); break;
			case Key.Q: ChooseRings(1); break;
			case Key.E: ChooseRings(2); break;
			case Key.R: ChangeGroup(false); break;
			case Key.X: ChangeGroup(true); break;
			case Key.Space: ToggleReplace(); break;
			case Key.Enter or Key.KpEnter: PlaceGroup(); break;
			case Key.Key1 or Key.Key2 or Key.Key3:
				int id=(int)key.Keycode-(int)Key.Key1;
				if (key.ShiftPressed) StoreGroup(id,false); else Recall(id);
				break;
			case Key.Up or Key.Down or Key.Left or Key.Right:
				var step=key.Keycode switch
				{
					Key.Up=>Vector2.Up, Key.Left=>Vector2.Left, Key.Right=>Vector2.Right, _=>Vector2.Down
				};
				Select(NextField(step)??_field);
				break;
		}
		return true;
	}
}
