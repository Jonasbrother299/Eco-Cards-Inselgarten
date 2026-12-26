using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using static ForestUI;

// One page of three small local previews at a time. External drops and file
// selections only inspect the layout block. Never decode their pictures.
internal partial class GardenStudio
{
	private Panel _postcards;
	private Label _pageNumber, _postTip;
	private Button _earlier, _later, _selectFile;
	private FileDialog _openFile;
	private Control _cards;
	private int _offset;
	private readonly List<string> _photos = new();

	private void BuildPostcards(Control frame)
	{
		_postcards = Panel(frame,40,36,1370,784,Ink,24,2);
		_postcards.Name = "GardenPostcards";
		_postcards.Hide();
		GetWindow().FilesDropped += Drop;
	}

	private void PostcardControls()
	{
		Text(_postcards,"Postkarten",47,27,715,81,56,Paper).AddThemeFontOverride("font",Display);
		Text(_postcards,"Wähle ein Bild mit Bauplan. Vor dem Übernehmen siehst du den Grundriss.",
			49,113,1254,58,25,Fog);
		_later = Action(_postcards,"Later","Neuere",878,38,151,63,22,() => TurnPage(-3));
		_pageNumber = Text(_postcards,"",1033,39,127,61,24,Gold,true,center:true);
		_earlier = Action(_postcards,"Earlier","Ältere",1166,38,149,63,22,() => TurnPage(3));
		_postTip = Text(_postcards,"",50,601,1265,54,23,Mint,true,wrap:true);
		Action(_postcards,"BackToCodes","Zurück   ·   Esc",49,685,245,65,23,ClosePage);
		_selectFile = Action(_postcards,"ChoosePng","PNG öffnen",1009,685,304,65,24,ChoosePng,true);
		Text(_postcards,"Du kannst eine PNG auch ins Spielfenster ziehen.",348,687,632,61,22,Paper);
	}

	private void Postcards()
	{
		if (_selectFile==null) PostcardControls();
		_photos.Clear();
		if (DirAccess.DirExistsAbsolute(ForestAlbum.Folder))
		{
			using var directory = DirAccess.Open(ForestAlbum.Folder);
			if (directory != null)
			{
				string[] files = directory.GetFiles();
				Array.Sort(files,StringComparer.Ordinal);
				for (int i=files.Length-1;i>=0;i--)
				{
					string file = files[i];
					if (file.StartsWith("EcoCards-",StringComparison.Ordinal) &&
						file.EndsWith(GardenPostcard.Suffix,StringComparison.Ordinal))
						_photos.Add(ForestAlbum.Folder.PathJoin(file));
				}
			}
		}
		_page.Hide();
		_postcards.Show();
		_offset = 0;
		TurnPage(0);
	}

	private void TurnPage(int steps)
	{
		_offset = Math.Clamp(_offset+steps,0,Math.Max(0,_photos.Count-1));
		_later.Disabled = _offset==0;
		_earlier.Disabled = _offset+3>=_photos.Count;
		_pageNumber.Text = _photos.Count==0 ? "0 / 0" : $"{1+_offset/3} / {(_photos.Count+2)/3}";
		if (_cards != null)
		{
			_postcards.RemoveChild(_cards);
			_cards.QueueFree();
		}
		_cards = Add(_postcards,new Control { MouseFilter = Control.MouseFilterEnum.Ignore },48,192,1274,385);
		_postTip.Text = "Mit P öffnest du die Kamera. Wähle dort „Mit Bauplan“, auch mitten in einer Partie.";
		_postTip.AddThemeColorOverride("font_color",Mint);
		if (_photos.Count == 0)
		{
			var panel = Panel(_cards,0,0,1270,382,Spruce,16,1);
			Add(panel,new GardenChart { Plan = GardenIdeas.Make(0) },80,39,310,305);
			Text(panel,"Hier ist Platz für deine Inseln",457,70,782,86,38,Gold,true);
			Text(panel,"Speichere eine Postkarte mit Bauplan oder öffne eine geteilte PNG-Datei. Deine bisherigen Gärten bleiben erhalten, bis du einen Entwurf übernimmst.",
				457,159,713,158,26,Paper,wrap:true);
		}
		Button first = null;
		for (int i=0;i<3 && _offset+i<_photos.Count;i++)
		{
			string path = _photos[_offset+i];
			var plan = GardenPostcard.Read(path);
			var card = Action(_cards,"Picture"+(i+1),"",i*432,0,406,387,23,() => OfferFile(path));
			card.Disabled = plan == null;
			if (plan == null)
			{
				Text(card,"Bauplan nicht lesbar",24,135,360,114,25,Danger,true,wrap:true,center:true);
				continue;
			}
			first ??= card;
			string file = path.GetFile();
			string date = DateTime.TryParseExact(file[9..^GardenPostcard.Suffix.Length],"yyyy-MM-dd-HHmmss-fff",
				CultureInfo.InvariantCulture,DateTimeStyles.None,out var time) ? time.ToString("dd.MM.yyyy   ·   HH:mm") : "Postkarte";
			var thumb = ForestAlbum.Preview(path);
			if (thumb != null)
				Add(card,new TextureRect
				{
					Texture = thumb, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
					StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = Control.MouseFilterEnum.Ignore
				},12,12,382,221);
			Text(card,MillYear.Name(plan.Season)+(plan.Evening?"   ·   Abend":"   ·   Tag"),20,246,236,48,23,Gold,true);
			Text(card,date,20,302,238,42,21,Paper);
			Add(card,new GardenChart { Plan = plan },260,244,134,124);
		}
		(first ?? _selectFile).GrabFocus();
	}

	private void ChoosePng()
	{
		if (_openFile == null)
		{
			_openFile = new FileDialog
			{
				Name = "ImportPng", Title = "Postkarte mit Bauplan öffnen",
				Access = FileDialog.AccessEnum.Filesystem, FileMode = FileDialog.FileModeEnum.OpenFile,
				Filters = new[] { "*.png ; PNG" }, UseNativeDialog = true
			};
			AddChild(_openFile);
			_openFile.FileSelected += OfferFile;
		}
		if (DirAccess.DirExistsAbsolute(ForestAlbum.Folder))
			_openFile.CurrentDir = ForestAlbum.Folder;
		_openFile.PopupCenteredRatio(.75f);
	}

	private void Drop(string[] paths)
	{
		if (Mixing || InCatalogue || Grouping || Routing || _flight!=null || _walk!=null || GetTree().Paused || _confirm.IsVisibleInTree() || _stroke != null || paths.Length!=1 ||
			!paths[0].EndsWith(".png",StringComparison.OrdinalIgnoreCase)) return;
		if (!_menu.Visible) Menu();
		_help.Hide();
		_ideaGrid?.Hide();
		_album?.Hide();
		OfferFile(paths[0]);
	}

	private void OfferFile(string path)
	{
		var plan = GardenPostcard.Read(path,out var view,out var flight);
		if (plan == null)
		{
			if (!_postcards.Visible) Postcards();
			_postTip.Text = "Kein gültiger Bauplan im Bild. Verwende die unveränderte PNG oder den Gartencode.";
			_postTip.AddThemeColorOverride("font_color",Danger);
			return;
		}
		_postcards.Hide();
		_page.Show();
		Pick(plan);
		_view = view;
		_offeredFlight=flight;
		if (flight!=null)
			_message.Text="Besichtigen öffnet den Rundflug am Aufnahmeort. Mit der Leertaste fliegst du weiter.";
		else if (view is { Pass.Sailing:true })
			_message.Text="Besichtigen setzt dich ins Boot. Drücke die Leertaste, um weiterzufahren.";
		else if (view is { Pass.Mode:GardenOuting.Tower })
			_message.Text="Besichtigen öffnet den Ausblick vom Leuchtturm. Mit E steigst du wieder hinunter.";
		else if (view!=null)
		{
			_message.Text = "Besichtige den Garten vom Aufnahmeort aus." +
				(_apply.Disabled?"":" Übernehmen ersetzt deinen Garten.");
		}
	}
}
