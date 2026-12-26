using Godot;
using static ForestUI;

internal partial class GardenStudio
{
	private readonly int[] _tints=new int[GardenPiece.Count];
	private Button _colours;
	private Panel _swatches;
	private Label _paintTitle;
	private int _cursorTint;
	private readonly Button[] _paints=new Button[GardenPaint.Names.Length];
	private readonly TextureRect[] _samples=new TextureRect[GardenPaint.Names.Length];
	private readonly Label[] _tone=new Label[GardenPaint.Names.Length];

	private void BuildColours()
	{
		_colours=Tool(_shelf,"Colours","Farbe · C",1331,104,95,37,ToggleColours,16);
		_swatches=Panel(_palette,0,0,1440,196,new("0b2928f8"),19,2);
		_swatches.Name="Farbkasten";
		_swatches.MouseFilter=Control.MouseFilterEnum.Stop;
		_swatches.Hide();
		_paintTitle=Text(_swatches,"",24,7,500,44,26,Paper,true);
		Text(_swatches,"1–7 wählen    ·    Natur stellt die Grundfarbe wieder her",518,8,689,42,21,Mint,true,center:true);
		Tool(_swatches,"CloseSwatches","Zurück  ·  Esc",1230,10,193,40,CloseColours,19);
		for (int i=0;i<_paints.Length;i++)
		{
			int id=i;
			var card=_paints[i]=Tool(_swatches,"Swatch"+i,"",16+202*i,58,195,125,() => PickColour(id));
			_samples[i]=Add(card,new TextureRect
			{
				ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,
				TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps,
				MouseFilter=Control.MouseFilterEnum.Ignore
			},45,1,105,90);
			_tone[i]=Text(card,$"{i+1}  {GardenPaint.Names[i]}",3,88,189,34,21,Paper,true,center:true);
		}
	}

	private void ShowColour()
	{
		_colours.Disabled=!Brush.Paintable && !Brush.Mixed || _origin.HasValue;
		_colours.Text=Brush.Mixed?"Farben · C":Brush.Tint==0 ? "Farbe · C" : GardenPaint.Names[Brush.Tint]+" · C";
		_colours.TooltipText=Brush.Mixed?"Beide Pflanzen und Farben wählen.":Brush.Paintable ? "Farbe für den nächsten Pinselstrich wählen   ·   C" :
			"Farben gibt es für Blüten, Bänke und viele Bauten.";
		if (Brush.Paintable)
			_pictures[(int)_tool-_tab*GardenPiece.PerPage].Texture=Painted(_tool);
	}

	private Texture2D Painted(GardenTool tool) =>
		_art.Tool(PresetFor(tool));

	private void CloseColours()
	{
		_swatches.Hide();
		_shelf.Show();
	}

	private void ToggleColours()
	{
		if (_swatches.Visible) { CloseColours(); return; }
		if (Brush.Mixed && !_colours.Disabled) { MixSeeds(); return; }
		if (_colours.Disabled)
		{
			Hint("Wähle zum Färben eine Blüte, eine Bank oder ein Bauwerk.");
			return;
		}
		_pressing=false;
		_tip.Hide();
		_paintTitle.Text="Farbkasten   ·   "+Brush.Title;
		for (int i=0;i<_samples.Length;i++)
			_samples[i].Texture=_art.Picture(Brush with { Tint=i });
		_shelf.Hide();
		_swatches.Show();
		MarkColour(Brush.Tint);
	}

	private void MarkColour(int i)
	{
		_cursorTint=Mathf.PosMod(i,_paints.Length);
		for (int n=0;n<_paints.Length;n++)
		{
			bool current=n==_cursorTint;
			Style(_paints[n],19,current);
			_tone[n].AddThemeColorOverride("font_color",current ? Ink : Paper);
		}
	}

	private void PickColour(int id)
	{
		_tints[(int)_tool]=id;
		CloseColours();
		UpdatePalette();
		Hint($"{Brush.Title}   ·   {GardenPaint.Names[id]}. Zum Auftragen ein Feld wählen.");
	}

	private bool ChooseColour(InputEvent input)
	{
		if (!_swatches.Visible) return false;
		if (input is InputEventMouseButton { Pressed:true } mouse)
		{
			bool Inside(Control panel) => new Rect2(Vector2.Zero,panel.Size)
				.HasPoint(panel.GetGlobalTransformWithCanvas().AffineInverse()*mouse.Position);
			if (Inside(_swatches)) return false;
			CloseColours();
			return !Inside(_top);
		}
		if (input is not InputEventKey { Pressed:true } key) return false;
		if (key.Echo || key.CtrlPressed || key.MetaPressed) return true;
		switch (key.Keycode)
		{
			case Key.C or Key.Escape: CloseColours(); break;
			case Key.Right: MarkColour(_cursorTint+1); break;
			case Key.Left: MarkColour(_cursorTint-1); break;
			case Key.Enter or Key.KpEnter or Key.Space: PickColour(_cursorTint); break;
			case >=Key.Key1 and <=Key.Key7: PickColour((int)key.Keycode-(int)Key.Key1); break;
		}
		return true;
	}
}
