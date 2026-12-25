using Godot;
using System.Linq;
using static ForestUI;

public partial class ForestJournal
{
	private void MapPage()
	{
		var panel = Panel(_book, 45, 114, 589, 515, Spruce, 16, 1);
		var info = Panel(_book, 660, 114, 555, 515, Spruce, 16, 1);
		var title = Text(info, "", 26, 19, 505, 46, 31, Gold, true);
		var status = Text(info, "", 26, 77, 505, 88, 22, Paper, wrap: true);
		status.VerticalAlignment = VerticalAlignment.Top;
		Text(info, "Hier pflanzen", 26, 174, 505, 44, 24, Mint, true);
		_handButtons = new Button[_turn.State.HandCards.Count];
		for (int i = 0; i < _handButtons.Length; i++)
		{
			int slot = i;
			_handButtons[i] = Action(info, $"Place{i + 1}", "", 26, 230 + i * 64, 503, 52, 21, () => Plant(slot));
		}
		if (_handButtons.Length == 0)
			Text(info, "Morgen ziehst du neue Karten.", 26, 225, 501, 86, 22, Fog);
		var path = _game.LanternPath;
		if (path == null)
			Text(info, "Wähle ein Feld per Klick oder mit den Pfeiltasten. Der Punkt unter einer Pflanze zeigt, dass sie wächst.",
				26, 422, 506, 81, 19, Fog, wrap: true);
		else
		{
			string label = $"Lichterpfad   ·   {path.Ready}/{path.Steps.Count-1} reif";
			string hint = path.Connected && _turn.Plan.IsMill ? "Dein Pfad ist bereit. Im Winter bringt er dir ein Siegel." :
				path.Connected ? "Die Brücke leuchtet. Mit F schaltest du beim Tierbesuch das Abendlicht ein." :
				"Verbinde Eiche und Brücke mit reifen Pflanzen. Die goldenen Punkte zeigen einen möglichen Weg.";
			Text(info,label,26,409,506,36,21,Gold,true);
			Text(info,hint,26,442,506,66,19,Fog,wrap:true);
		}
		_map = Add(panel, new LightMap { Name = "Plan", Path = path }, 14, 8, 561, 499);
		var highlighted = new bool[_handButtons.Length];
		_map.Selected += field =>
		{
			_field = field;
			string light = field.LightLevel switch
			{
				LightLevel.Sun => "Sonne",
				LightLevel.Shade => "Schatten",
				_ => "Halbschatten"
			};
			title.Text = $"{field.Plant?.Definition.DisplayName ?? (field.IsBlocked ? "Gesperrt" : "Frei")}   ·   {light}";
			if (field.Plant is { } plant)
			{
				var water = _balance.Plants.First(p => p.Coord.Equals(field.Coord));
				string phase = plant.IsMature ? "Ausgewachsen" : plant.RemainingGrowthRounds == 1 ?
					"Reif in einem Tag" : $"Reif in {plant.RemainingGrowthRounds} Tagen";
				status.Text = $"{phase}   ·   {water.NetChange:+0;−0;±0} Wasser pro Tag\n" +
					$"Ertrag   +{water.Production + water.AdjacentProductionBonus}      Verbrauch   −{water.Consumption}";
			}
			else if (field.IsBlocked)
				status.Text = field.BlockedRounds == 1 ? "Ab morgen wieder frei." :
					$"In {field.BlockedRounds} Tagen wieder frei.";
			else
			{
				var choices = PlantDatabase.GetAll().Where(p => p.Type != PlantType.Oak && field.CanPlacePlant(p));
				status.Text = "Hier wachsen " + string.Join(", ", choices.Select(p => p.DisplayName)) +
					". Die Vorschau zeigt den Vorrat für morgen.";
			}
			for (int i = 0; i < _handButtons.Length; i++)
			{
				var card = _turn.State.HandCards[i];
				var definition = card.PlantDefinition;
				bool legal = field.CanPlacePlant(definition);
				bool partner = legal && _game.HelpsGoal(field,card.PlantType);
				int cost = WaterBalanceCalculator.PlantingCost(definition, _turn.WaterManagement);
				int next = Mathf.Clamp(_turn.State.Water + _balance.NetChange - cost, 0, _turn.Config.WinWaterLimit);
				string forecast = legal ? next == 0 ? "   ·   Gefahr! 0 Wasser" : $"   ·   {next} Wasser" : "";
				_handButtons[i].Text = $"{i + 1}   {definition.DisplayName}{forecast}" +
					(!partner ? "" : _game.GuideToBridge ? "   ·   Pfad" : _turn.Plan.IsMill ? "   ·   Siegel" : "   ·   Paar");
				_handButtons[i].Disabled = !legal;
				// Moving over the map should not recreate button styles on every step.
				if (highlighted[i] != partner)
				{
					highlighted[i] = partner;
					Style(_handButtons[i], 21, partner);
				}
			}
		};
		_map.Populate(_board);
	}

	private void Plant(int index)
	{
		if (_field == null || index < 0 || index >= _handButtons.Length || _handButtons[index].Disabled)
			return;
		var card = _turn.State.HandCards[index];
		var field = _field;
		Close();
		_game.PlantFromMap(card, field);
	}

	private void TradePage()
	{
		var state = _turn.State;
		var hand = state.HandCards;
		var options = PlantDatabase.GetAll().Where(p => p.Type != PlantType.Oak && p.DrawWeight > 0)
			.OrderBy(p => p.Type).ToArray();
		int slot = 0;
		int choice = -1;
		var offer = new Button[hand.Count];
		var request = new Button[options.Length];
		var panel = Panel(_book, 45, 114, 1170, 515, Spruce, 16, 1);
		Text(panel, $"Ab Tag {TurnManager.TradeInterval} kannst du alle {TurnManager.TradeInterval} Tage eine Handkarte für {TurnManager.TradeCost} Wasser tauschen.",
			32, 18, 1106, 48, 23, Paper);
		Text(panel, "1    Abgeben", 32, 84, 438, 43, 26, Gold, true);
		Text(panel, "2    Dafür erhalten", 467, 84, 650, 43, 26, Mint, true);
		var message = Text(panel, "", 32, 396, 728, 92, 22, Paper, true, true);
		var confirm = Action(panel, "ConfirmTrade", "Tauschen", 831, 407, 304, 70, 25, () =>
		{
			if (!_turn.CanTrade || choice < 0)
				return;
			Close();
			_game.ExchangeCard(slot, options[choice].Type);
		}, true);

		void Update()
		{
			for (int i = 0; i < offer.Length; i++)
				Style(offer[i], 24, i == slot);
			for (int i = 0; i < request.Length; i++)
			{
				request[i].Disabled = hand.Count == 0 || hand[slot].PlantType == options[i].Type;
				Style(request[i], 22, choice == i);
			}
			confirm.Disabled = !_turn.CanTrade || choice < 0;
			int cost = TurnManager.TradeCost;
			int after = state.Water - cost;
			int next = Mathf.Clamp(after + _balance.NetChange, 0, _turn.Config.WinWaterLimit);
			message.Text = state.CurrentRound < _turn.NextTradeDay ? $"Nächster Tausch ab Tag {_turn.NextTradeDay}." :
				hand.Count == 0 ? "Deine Hand ist leer. Morgen ziehst du neue Karten." :
				after <= _turn.Config.LoseWaterLimit ? "Dein Wasservorrat reicht nicht für den Tausch." :
				choice < 0 ? $"Vorrat   {state.Water} Wasser   ·   Wähle eine neue Karte." :
				$"{hand[slot].PlantDefinition.DisplayName} gegen {options[choice].DisplayName}   ·   Sofort −{cost} Wasser\n" +
				$"Danach im Vorrat   {after}   ·   Morgen   {next}" + (next == 0 ? "   ·   Eiche in Gefahr!" : "");
			message.AddThemeColorOverride("font_color", _turn.CanTrade && choice >= 0 && next == 0 ? Danger : Paper);
		}

		for (int i = 0; i < hand.Count; i++)
		{
			int index = i;
			offer[i] = Action(panel, $"Offer{i + 1}", $"{i + 1}   {hand[i].PlantDefinition.DisplayName}",
				32, 155 + i * 77, 353, 57, 24, () =>
				{
					slot = index;
					choice = -1;
					Update();
				});
		}
		for (int i = 0; i < options.Length; i++)
		{
			int index = i;
			var plant = options[i];
			var button = Action(panel, "Take" + plant.Type, plant.DisplayName, 467 + i * 170, 143, 156, 239, 22, () =>
			{
				choice = index;
				Update();
			});
			button.Icon = plant.CardImage;
			button.TextureFilter = TextureFilterEnum.LinearWithMipmaps;
			button.ExpandIcon = true;
			button.IconAlignment = HorizontalAlignment.Center;
			button.VerticalIconAlignment = VerticalAlignment.Top;
			button.AddThemeConstantOverride("icon_max_width", 114);
			button.AddThemeConstantOverride("v_separation", 6);
			button.TooltipText = $"Reift in {plant.GrowthRounds} Tagen   ·   −{plant.WaterConsumption} Wasser pro Tag";
			request[i] = button;
		}
		Update();
	}
}
