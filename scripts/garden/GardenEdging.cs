using Godot;

// Stored independently of what grows or stands at the centre of a bed.
// Zero always means bare grass. The numbers are part of the postcard format.
internal enum GardenRim { None, Chickweed, Star, Crocus, Feather, Clover, Pebble, Wicker, Timber, Light }

internal static class GardenEdging
{
	internal const int Tab=7;
	internal static readonly string[] Names={
		"Rand weg","Sternmiere","Blaustern","Krokus","Federgras","Rotklee","Kiesel","Flechtzaun","Holzrand","Windlicht"
	};
	internal static string Name(GardenRim rim)=>Names[(int)rim];
	internal static string Model(GardenRim rim)=>"Rim"+rim;

	private static bool Entrance(GardenPiece piece,int edge)
	{
		int face=Mathf.PosMod(edge+1-piece.Turn,6);
		return piece.Tool switch
		{
			GardenTool.Cottage or GardenTool.Market or GardenTool.Greenhouse or GardenTool.Windtower => face==0,
			GardenTool.Arbor or GardenTool.Gate or GardenTool.Footbridge or GardenTool.Pergola => face%3==0,
			_ => false
		};
	}

	// Explicit gaps keep thresholds, bridge decks and running water clear.
	// Interior edges of a region disappear and grow back when it is split.
	internal static int Mask(GardenPlan plan,HexCoord cell,HexCoord? landing=null)
	{
		var here=plan.At(cell);
		if (here.Rim==GardenRim.None) return 0;
		int mask=0;
		for (int edge=0;edge<6;edge++)
		{
			var neighbor=HexDirections.GetNeighbor(cell,edge);
			var other=plan.At(neighbor);
			if (other.Rim==here.Rim || here.Road(other,edge) || GardenWater.Linked(here,other) ||
				here.Railing(other,edge) || Entrance(here,edge) ||
				(here.Path && Entrance(other,(edge+3)%6))) continue;
			if ((here.Quay || here.Path && landing?.Equals(cell)==true) && GardenGroup.Range(neighbor)>GardenPlan.Radius) continue;
			mask|=1<<edge;
		}
		return mask;
	}
}
