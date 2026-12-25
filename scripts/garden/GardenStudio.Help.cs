using Godot;
using static ForestUI;

internal partial class GardenStudio
{
	private Panel _help;
	private Button _closeHelp;

	private void BuildHelp(Control frame)
	{
		_help = Panel(frame,40,36,1370,784,Ink,24,2);
		_help.Name = "GardenHelp";
		_help.Hide();
		Text(_help,"Gartenwerkzeuge",51,24,1150,93,55,Paper).AddThemeFontOverride("font",Display);
		void Column(int x,string title,(string Keys,string Action)[] items)
		{
			Text(_help,title,x,126,595,53,31,Gold,true);
			int y = 201;
			foreach (var (keys,description) in items)
			{
				Text(_help,keys,x,y,261,53,22,Mint,true);
				Text(_help,description,x+269,y,334,53,22,Paper,wrap:true);
				y+=60;
			}
		}
		Column(52,"Bauen",new[]
		{
			("1 bis 9", "Werkzeug wählen"),
			("Klick oder Enter", "Setzen oder ersetzen"),
			("Umschalt + Ziehen", "Mehrere Felder bemalen"),
			("Esc beim Malen","Pinselzug verwerfen"),
			("Strg + Klick","Objekt und Winkel kopieren"),
			("R","Um 60° drehen"),
			("Entf  /  0","Entfernen  /  Spaten wählen"),
			("Strg + Z  /  Strg + Y","Rückgängig  /  Wiederholen")
		});
		Column(710,"Ansicht",new[]
		{
			("B  /  L","Gartenplan  /  Raster oder Wege"),
			("Pfeile oder Rechtsklick","Im Plan ein Feld wählen"),
			("Ziehen links  /  rechts","Verschieben  /  drehen"),
			("Mausrad","Ein- und auszoomen"),
			("Leertaste  /  Pos1","Nahansicht  /  Übersicht"),
			("J  /  F  /  G","Jahreszeit, Licht, Wasserrad"),
			("P","Postkarte gestalten"),
			("H  /  F1","Tipps ein oder aus  /  Hilfe")
		});
		_closeHelp = Action(_help,"BackToMenu","Zurück   ·   Esc",52,695,267,61,23,ClosePage,true);
		Text(_help,"Tab startet den Spaziergang. E öffnet die Werkstatt oder setzt dich auf eine Bank.",350,682,968,79,21,Fog,wrap:true);
	}

	private void Help()
	{
		if (!_menu.Visible) Menu();
		_page.Hide();
		_help.Show();
		_closeHelp.GrabFocus();
	}
}
