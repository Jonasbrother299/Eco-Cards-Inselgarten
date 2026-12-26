using Godot;
using System.Collections.Generic;

internal partial class GardenProps
{
	// Two passes fill each changed bed. The first places the plants, floor
	// and edging, the second makes links after water phases have settled.
	// Keep unchanged parts in their original GPU slots across both passes.
	private readonly BedView[] _views=new BedView[GardenPlan.Fields.Count];
	private BedView _writing;

	private sealed class BedView
	{
		internal readonly List<Item> Parts=new(8);
		private int _cursor;

		internal void Include(string kind,Transform3D pose,Coat paint,Color data)
		{
			int slot=_cursor++;
			if (slot==Parts.Count)
			{
				Parts.Add(new(kind,pose,paint,data));
				return;
			}
			var old=Parts[slot];
			if (old.Kind==kind && old.Paint==paint && old.Pose==pose && old.Data==data) return;
			old.Remove();
			Parts[slot]=new(kind,pose,paint,data);
		}

		internal void End()
		{
			for (int i=_cursor;i<Parts.Count;i++) Parts[i].Remove();
			if (_cursor<Parts.Count) Parts.RemoveRange(_cursor,Parts.Count-_cursor);
			_cursor=0;
		}
	}

	private void UpdateShore(GardenPlan plan)
	{
		var (decks,boats,spans)=GardenShore.Occupied(plan);
		_board.OpenShore(decks);
		if (_moorings==boats && _crossings==spans) return;
		if (_board.GetNodeOrNull<MeshInstance3D>("Ufergarten")?.Mesh?.SurfaceGetMaterial(0) is ShaderMaterial waterPlants)
		{
			waterPlants.SetShaderParameter("moorings",boats);
			waterPlants.SetShaderParameter("crossings",spans);
		}
		_moorings=boats;
		_crossings=spans;
	}

	private void GatherLamps(GardenPlan plan)
	{
		_lanterns.Clear();
		_halos.Clear();
		_moved=true;
		foreach (var field in GardenPlan.Fields)
		{
			var piece=plan.At(field);
			if (piece.Lights) AddLamp(Pose(_board.GetTileView(field),piece),piece,field);
		}
		PlaceGlows();
	}
}
