using Godot;

internal partial class GardenStudio
{
	private GardenCatalogue _catalogue;
	private GardenShortcuts _favourites;

	private bool InCatalogue=>_catalogue?.Visible==true;

	private GardenPiece Preset(GardenPiece entry) => entry.Rim!=0 ? entry :
		(entry with { Turn=_rotation,Tint=_tints[(int)entry.Tool] }).Normalized();

	private void Catalogue()
	{
		if (_stroke!=null || _swatches.Visible) return;
		_pressing=false;
		CancelMove();
		_tip.Hide();
		_rig.SetInteractionEnabled(false);
		_props.Preview(null,Brush);
		_favourites??=new();
		if (_catalogue==null)
		{
			_catalogue=new GardenCatalogue { Name="Gartenkatalog",Visible=false };
			AddChild(_catalogue);
			_catalogue.SetUp(_props,_favourites,_art,CloseCatalogue,
				p=>p.Rim==0 ? Advice(p) : RimAdvice(p.Rim),Preset);
		}
		// Change the two opaque pages in order so only one holds the viewport.
		_palette.Hide();
		_catalogue.Open(Plan,Brush);
	}

	private void CloseCatalogue(GardenPiece? result)
	{
		_palette.Show();
		_rig.SetInteractionEnabled(!OnMap);
		if (result is { } piece) Equip(piece);
		else UpdatePreview();
	}

	private void Equip(GardenPiece piece)
	{
		if (piece.Rim!=0) SelectRim(piece.Rim);
		else
		{
			if (piece.Tool==GardenTool.Pier) SelectPier(piece.Drawbridge);
			if (piece.Rotates) _rotation=piece.Turn;
			_tints[(int)piece.Tool]=piece.Tint;
			Choose(piece.Tool,piece.Second);
		}
		if (_field==null) Select(NextField(Vector2.Zero));
	}

	private void QuickSlot(int id)
	{
		_favourites??=new();
		var piece=_favourites[id];
		if (piece.Empty) Catalogue();
		else Equip(piece);
	}
}
