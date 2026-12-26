using Godot;
using static ForestUI;

// Optional projects live in the garden menu. A stored page is offered to
// the existing preview flow, never applied to a garden just by opening it.
internal partial class GardenStudio
{
	private const int PerVolume=12;
	private readonly Button[] _volumes=new Button[(GardenProjects.Count+PerVolume-1)/PerVolume];
	private int _selectedProject, _pinned=-1;
	private bool _replacing;
	private Panel _album;
	private Control _menuFrame;
	private Label _projectTitle, _suggestion, _collected, _albumFeedback;
	private Label _pinName, _pinProgress;
	private TextureRect _pinArt;
	private Button _record, _review, _keep, _badge;
	private readonly Button[] _pages=new Button[GardenProjects.Count];
	private readonly Label[] _titles=new Label[GardenProjects.Count], _captions=new Label[GardenProjects.Count];
	private readonly Label[] _steps=new Label[3], _values=new Label[3];
	private readonly ColorRect[] _bars=new ColorRect[3];
	private readonly GardenArchive[] _archive=new GardenArchive[GardenProjects.Count];
	private GardenChart _sample;
	private GardenProject[] _survey;
	private GardenPlan _surveyed;
	private Tween _stamped;

	private void ProjectMenu(Control frame)
	{
		_menuFrame=frame;
		var open=Action(_page,"Projects","Gartenalbum   ·   N",567,36,314,66,23,Projects);
		open.TooltipText=$"{GardenProjects.Count} freiwillige Bauprojekte. Sammle Entwürfe aus allen drei Gärten.";
		_badge=Tool(_palette,"PinnedGoal","",0,121,298,108,Projects);
		_badge.Hide();
		_pinArt=ProjectArt(_badge,11,4,43);
		_pinName=Text(_badge,"",60,6,202,37,21,Gold,true);
		Text(_badge,"N",259,7,30,35,18,Mint,true,center:true);
		_pinProgress=Text(_badge,"",15,44,268,56,18,Paper,true,wrap:true);
		_pinProgress.Name="PinnedCount";
	}

	private static TextureRect ProjectArt(Control parent,float x,float y,float size) =>
		Add(parent,new TextureRect
		{
			MouseFilter=Control.MouseFilterEnum.Ignore,
			TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps,
			ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered
		},x,y,size,size);

	private void BuildProjects()
	{
		_album=Panel(_menuFrame,40,36,1370,784,Ink,24,2);
		_album.Name="ProjectAlbum";
		Text(_album,"Gartenalbum",48,18,857,83,56,Paper).AddThemeFontOverride("font",Display);
		Text(_album,"Wechsle den Band mit Bild auf und Bild ab. Mit N geht es zurück zum Garten.",
			51,95,1137,43,23,Fog);
		_collected=Text(_album,"",921,29,395,61,28,Gold,true);
		_collected.HorizontalAlignment=HorizontalAlignment.Right;
		for (int i=0;i<_volumes.Length;i++)
		{
			int volume=i;
			int first=volume*PerVolume, last=Mathf.Min(first+PerVolume,GardenProjects.Count);
			_volumes[i]=Action(_album,"Volume"+(i+1),$"Band {volume+1}     ·     {first+1} bis {last}",
				48+i*357,159,341,64,22,() => SelectVolume(volume));
		}
		for (int i=0;i<GardenProjects.Count;i++)
		{
			int id=i;
			_archive[id]=new GardenArchive(id);
			var card=_pages[id]=Action(_album,"Project"+(id+1),"",48+i%3*238,241+i%PerVolume/3*99,222,87,21,
				() => SelectProject(id));
			ProjectArt(card,5,12,60).Texture=Art(_survey[i].Icon);
			_titles[id]=Text(card,_survey[i].Title,68,10,151,35,19,Paper,true);
			_captions[id]=Text(card,"",68,46,151,29,18,Mint,true);
		}
		var page=Panel(_album,778,159,539,466,new("143a33"),18,1);
		_projectTitle=Text(page,"",25,12,384,71,34,Gold,true);
		_sample=Add(page,new GardenChart { Plan=Plan },419,7,100,86);
		for (int i=0;i<3;i++)
		{
			float y=93+79*i;
			_steps[i]=Text(page,"",25,y,400,45,21,Paper,true);
			_values[i]=Text(page,"",420,y,94,45,21,Mint,true);
			_values[i].HorizontalAlignment=HorizontalAlignment.Right;
			Add(page,new ColorRect { Color=Ink },26,y+49,486,7);
			_bars[i]=Add(page,new ColorRect { Color=Mint },26,y+49,0,7);
		}
		_suggestion=Text(page,"",25,326,486,122,22,Fog,wrap:true);
		_albumFeedback=Text(_album,"",51,627,1268,50,21,Mint,true);
		Action(_album,"BackToGardenMenu","Menü   ·   Esc",48,684,222,65,23,ClosePage);
		_keep=Action(_album,"PinProject","",286,684,263,65,22,Pin);
		Action(_album,"ProjectIdea","Beispiel ansehen",565,684,240,65,22,ExampleProject).TooltipText=
			"Den passenden Entwurf im Menü öffnen. Dein Garten bleibt erhalten.";
		_review=Action(_album,"ReviewProject","Eintrag öffnen",821,684,240,65,22,ReviewProject);
		_record=Action(_album,"StampProject","Ins Album",1077,684,240,65,22,RecordProject,true);
	}

	private void Survey()
	{
		if (_surveyed==Plan) return;
		_surveyed=Plan;
		_survey=GardenProjects.Survey(Plan);
	}

	private void Projects()
	{
		if (_album?.Visible==true) { BackToEditor(); return; }
		if (!_menu.Visible) Menu();
		Survey();
		if (_album==null) BuildProjects();
		_page.Hide();
		_album.Show();
		SelectProject(_pinned>=0?_pinned:_selectedProject);
		_pages[_selectedProject].GrabFocus();
	}

	private void SelectVolume(int volume)
	{
		volume=Mathf.PosMod(volume,_volumes.Length);
		if (volume!=_selectedProject/PerVolume) SelectProject(volume*PerVolume);
		_pages[_selectedProject].GrabFocus();
	}

	private void ExampleProject()
	{
		ClosePage();
		ShowIdea(GardenIdeas.ExamplePage(_selectedProject),GardenIdeas.Example(_selectedProject));
	}

	private void SelectProject(int id)
	{
		_selectedProject=id;
		_replacing=false;
		int count=0;
		for (int i=0;i<_volumes.Length;i++) Style(_volumes[i],22,i==id/PerVolume);
		for (int i=0;i<_pages.Length;i++)
		{
			bool selected=i==id, saved=_archive[i].Stored!=null;
			if (saved) count++;
			var card=_pages[i];
			card.Visible=i/PerVolume==id/PerVolume;
			var item=_survey[i];
			Style(card,21,selected);
			_titles[i].AddThemeColorOverride("font_color",selected?Ink:Paper);
			_captions[i].AddThemeColorOverride("font_color",selected?Spruce:saved || item.Finished?Gold:Mint);
			_captions[i].Text=saved?"Im Album":item.Finished?"Bereit":$"{item.Progress} / 3";
			card.TooltipText=item.Hint;
		}
		_collected.Text=$"{count} / {GardenProjects.Count} gesammelt";
		var project=_survey[id];
		var entry=_archive[id];
		_projectTitle.Text=project.Title;
		_suggestion.Text=project.Hint;
		_sample.Visible=entry.Stored!=null;
		_sample.Plan=entry.Stored??Plan;
		_sample.QueueRedraw();
		for (int i=0;i<_steps.Length;i++)
		{
			var step=project.Steps[i];
			_steps[i].Text=step.Label;
			_values[i].Text=step.Number;
			_bars[i].Size=new(486*Mathf.Min(1f,(float)step.Value/step.Goal),7);
			_bars[i].Color=step.Done?Gold:Mint;
		}
		_keep.Text=_pinned==id?"Ziel ausblenden":"Beim Bauen zeigen";
		_review.Disabled=entry.Stored==null;
		_record.Disabled=!project.Finished || entry.Stored==Plan;
		_record.Text=entry.Stored==Plan?"Eingetragen":entry.Stored!=null?"Eintrag ersetzen":"Ins Album";
		_albumFeedback.Text=entry.Damaged?"Diese Seite ist beschädigt. Bei einem neuen Eintrag werden die alten Dateien gesichert.":
			entry.Recovered?"Diese Seite wurde aus der Sicherung gelesen.":
			entry.Stored==Plan?"Dieser Garten ist bereits auf der Seite eingetragen.":
			project.Finished?"Alle drei Ziele sind erreicht. Du kannst diesen Garten im Album aufbewahren.":
			"Die Balken zeigen deinen aktuellen Garten. Erfülle alle drei Ziele für einen Eintrag.";
	}

	private void BackToEditor()
	{
		_album.Hide();
		_page.Show();
		ClosePage();
	}

	private void Pin()
	{
		_pinned=_pinned==_selectedProject?-1:_selectedProject;
		BackToEditor();
		UpdatePreview();
	}

	private void ReviewProject()
	{
		if (_archive[_selectedProject].Stored is not { } entry) return;
		ClosePage();
		Pick(entry);
	}

	private void RecordProject()
	{
		var entry=_archive[_selectedProject];
		if (_record.Disabled) return;
		if (!_replacing && (entry.Stored!=null || entry.Damaged))
		{
			_replacing=true;
			_albumFeedback.Text=entry.Damaged?"Die alten Dateien sichern und eine neue Seite beginnen?":
				"Die bisherige Fassung im Album ersetzen? Der offene Garten bleibt unverändert.";
			_record.Text="Jetzt bestätigen";
			return;
		}
		bool success=entry.Record(Plan,_replacing);
		SelectProject(_selectedProject);
		if (!success) { _albumFeedback.Text="Das Album konnte nicht gespeichert werden."; return; }
		_review.GrabFocus();
		if (_props.Still) return;
		_stamped?.Kill();
		_sample.PivotOffset=_sample.Size*.5f;
		_sample.Scale=Vector2.One*1.72f;
		_stamped=CreateTween();
		_stamped.TweenProperty(_sample,"scale",Vector2.One,.32).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
	}

	private GardenProject ShowProject()
	{
		_badge.Visible=_pinned>=0 && !OnMap;
		if (_pinned<0) return null;
		Survey();
		var item=_survey[_pinned];
		if (OnMap) return item;
		_pinName.Text=item.Title;
		_pinArt.Texture=Art(item.Icon);
		int first=System.Array.FindIndex(item.Steps,step=>!step.Done);
		_pinProgress.Text=first<0 ? _archive[_pinned].Stored==Plan?"Im Album   ·   N":"Eintragen   ·   N" :
			$"{item.Steps[first].Label}   ·   {item.Steps[first].Number}";
		_badge.TooltipText=first<0?"Gartenalbum öffnen":item.Steps[first].Label+"   ·   "+item.Steps[first].Number;
		return item;
	}
}
