using Godot;
using static ForestUI;

// Compose a brush without touching the map. Only a later stamp enters
// the garden's undo history. Quick slots store the whole composition.
internal partial class GardenStudio
{
	private GardenSeed _second;
	private Control _seeds;
	private GardenExhibit _seedExhibit;
	private GardenPiece _draft;
	private int _side;
	private Button _mixButton, _seedTurn;
	private Label _seedNote, _tintHint;
	private readonly Button[] _sides=new Button[2];
	private readonly Button[] _types=new Button[GardenSeed.Plants.Length];
	private readonly Button[] _tones=new Button[GardenPaint.Names.Length];
	private readonly TextureRect[] _tintsView=new TextureRect[GardenPaint.Names.Length];
	private bool Mixing => _seeds?.Visible==true;
	private GardenPiece ActiveSeed => _side==0 ? _draft : _draft.OtherHalf;
	private const string SeedHelp="Strg + 1 bis 9 merkt sich die Mischung auf einem Schnellplatz.";

	private static TextureRect SeedArt(Control parent,float x,float y,float width,float height) =>
		Add(parent,new TextureRect
		{
			MouseFilter=Control.MouseFilterEnum.Ignore, ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,
			TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps
		},x,y,width,height);

	private void BuildSeeds()
	{
		_seeds=new Control { Name="Mischbeet", Visible=false };
		AddChild(_seeds);
		_seeds.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		var page=Sheet(_seeds,new(1460,876));
		ForestBackdrop.Attach(_seeds,image:"res://assets/garden/Inselgarten.png");
		var book=Panel(page,16,18,1428,840,Ink,24,2);
		Text(book,"Mischbeet",39,11,410,93,55,Paper).AddThemeFontOverride("font",Display);
		Text(book,"Wähle eine Beethälfte und dann die Pflanze für diese Seite.",446,24,728,62,23,Mint,true,wrap:true);
		Tool(book,"SeedsBack","Zurück   ·   Esc",1195,25,192,60,()=>EndMix(false),21);
		for (int i=0;i<_types.Length;i++)
		{
			var species=GardenSeed.Plants[i];
			var card=_types[i]=Tool(book,"Seed"+species,"",36+166*(i%4),111+149*(i/4),156,139,
				()=>ChooseSeed(species),19);
			SeedArt(card,13,4,130,97).Texture=Art(species);
			Text(card,GardenPiece.Name(species),2,99,152,34,19,Paper,true,center:true);
		}
		_seedNote=Text(book,SeedHelp,41,724,643,82,21,Fog,wrap:true);
		for (int i=0;i<2;i++)
		{
			int id=i;
			_sides[i]=Tool(book,"SeedSide"+i,"",718+344*i,111,330,66,()=>SeedSide(id),22);
		}
		var mat=Panel(book,718,191,674,385,Paper,18,1);
		_seedExhibit=Add(mat,new GardenExhibit { Name="SeedModel" },1,1,672,384);
		_seedExhibit.SetUp(_props);
		_seedExhibit.GetNode<SubViewport>("Drehteller").Name="Beetvorschau";
		_tintHint=Text(book,"",719,581,671,42,21,Gold,true,center:true);
		for (int i=0;i<_tones.Length;i++)
		{
			int id=i;
			var card=_tones[i]=Tool(book,"SeedDye"+i,"",719+97*i,626,90,90,()=>SeedTint(id),18);
			card.TooltipText=$"{i+1}   ·   {GardenPaint.Names[i]}";
			_tintsView[i]=SeedArt(card,8,2,74,60);
			Text(card,GardenPaint.Names[i],1,59,88,26,17,Paper,true,center:true);
		}
		_seedTurn=Tool(book,"SeedTurn","",719,736,235,66,TurnSeeds,22);
		var apply=Tool(book,"SeedSelect","Als Pinsel wählen   ·   Enter",970,736,421,66,()=>EndMix(true),23);
		Style(apply,23,true);
	}

	private void MixSeeds()
	{
		if (_stroke!=null || _swatches.Visible) return;
		CancelMove();
		_pressing=false;
		_tip.Hide();
		_rig.SetInteractionEnabled(false);
		_props.Preview(null,Brush);
		if (_seeds==null) BuildSeeds();
		var basis=GardenSeed.Allows(Brush.Tool) ? Brush : new GardenPiece(GardenTool.Poppy,0);
		var other=basis.Tool==GardenTool.Cornflower ? GardenTool.Poppy : GardenTool.Cornflower;
		_draft=basis.Mixed ? basis : basis with { Second=new(other,_tints[(int)other]) };
		_palette.Hide();
		_seeds.Show();
		SeedSide(1);
	}

	private void SeedSide(int side)
	{
		_side=side;
		_seedNote.Text=SeedHelp;
		_sides[0].Text="1   ·   "+GardenPiece.Name(_draft.Tool);
		_sides[1].Text="2   ·   "+GardenPiece.Name(_draft.Second.Tool);
		for (int i=0;i<2;i++) Style(_sides[i],22,i==side);
		var seed=ActiveSeed;
		for (int i=0;i<_types.Length;i++)
			SeedStyle(_types[i],GardenSeed.Plants[i]==seed.Tool);
		_tintHint.Text=seed.Paintable ? $"Seite {side+1}   ·   Farbe mit 1 bis 7   ·   Tab wechselt die Seite" :
			$"{GardenPiece.Name(seed.Tool)} behält die Naturfarbe. Tab wechselt die Seite.";
		for (int i=0;i<_tones.Length;i++)
		{
			var card=_tones[i];
			card.Disabled=i>0 && !seed.Paintable;
			_tintsView[i].Texture=card.Disabled?null:_art.Picture(seed with { Tint=i });
			SeedStyle(card,i==seed.Tint);
		}
		_seedTurn.Text=$"Drehen   ·   R   ·   {_draft.Turn*60}°";
		_seedExhibit.Present(_draft,false);
	}

	private static void SeedStyle(Button button,bool selected)
	{
		Style(button,19,selected);
		button.GetChild<Label>(1).AddThemeColorOverride("font_color",selected?Ink:button.Disabled?Edge:Paper);
	}

	private void ChooseSeed(GardenTool species)
	{
		if (ActiveSeed.Tool!=species) ReplaceSeed(new(species,_tints[(int)species]));
	}

	private void SeedTint(int shade)
	{
		if (ActiveSeed.Paintable) ReplaceSeed(new(ActiveSeed.Tool,shade));
	}

	private void ReplaceSeed(GardenSeed seed)
	{
		_draft=_side==0 ? _draft with { Tool=seed.Tool, Tint=seed.Tint } : _draft with { Second=seed };
		SeedSide(_side);
	}

	private void TurnSeeds()
	{
		_draft=_draft with { Turn=(_draft.Turn+1)%6 };
		SeedSide(_side);
	}

	private void EndMix(bool use)
	{
		_seedExhibit.Clear();
		_seeds.Hide();
		CloseCatalogue(use?_draft:null);
	}

	private bool SeedInput(InputEvent e)
	{
		if (e is not InputEventKey { Pressed:true } key) return false;
		if (key.Echo) return true;
		if (key.CtrlPressed || key.MetaPressed)
		{
			if (key.Keycode is >=Key.Key1 and <=Key.Key9)
			{
				int id=(int)key.Keycode-(int)Key.Key1;
				_favourites??=new();
				_seedNote.Text=_favourites.Assign(id,_draft) ? $"Mischbeet gespeichert. Im Garten mit Strg + {id+1} auswählen." :
					"Schnellplatz konnte nicht gespeichert werden.";
			}
			return true;
		}
		switch (key.Keycode)
		{
			case Key.Tab: SeedSide(1-_side); break;
			case Key.Q: SeedSide(0); break;
			case Key.E: SeedSide(1); break;
			case Key.R: TurnSeeds(); break;
			case Key.Escape: EndMix(false); break;
			case Key.Enter or Key.KpEnter: EndMix(true); break;
			case >=Key.Key1 and <=Key.Key7: SeedTint((int)key.Keycode-(int)Key.Key1); break;
			case Key.Left or Key.Right or Key.Up or Key.Down:
				int step=key.Keycode switch { Key.Right=>1, Key.Left=>-1, Key.Up=>-4, _=>4 };
				var plants=GardenSeed.Plants;
				ChooseSeed(plants[Mathf.PosMod(System.Array.IndexOf(plants,ActiveSeed.Tool)+step,plants.Length)]);
				break;
		}
		return true;
	}
}
