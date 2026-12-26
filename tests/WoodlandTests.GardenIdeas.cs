using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class WoodlandTests
{
	private void CheckGardenIdeas()
	{
		var here=new HexCoord(1,1);
		for (int turn=0;turn<6;turn++)
		{
			var planks=new GardenPlan().Place(here,new(GardenTool.Footbridge,turn));
			for (int edge=0;edge<6;edge++)
				planks=planks.Place(HexDirections.GetNeighbor(here,edge),new(GardenTool.Boardwalk,0));
			int front=(turn+5)%6;
			int expected=(1<<front)|(1<<((front+3)%6));
			Check(planks.Exits(here)==expected,"Der Weg folgt den Planken der Bachbrücke "+turn);
			for (int edge=0;edge<6;edge++)
			{
				int neighbor=planks.Exits(HexDirections.GetNeighbor(here,edge));
				Check(((neighbor>>((edge+3)%6))&1)==((expected>>edge)&1),"Die Wegverbindung gilt in beiden Richtungen");
			}
		}

		Check(GardenIdeas.Titles.Length==21,"Sieben Vorlagenseiten");
		var pieces=new HashSet<GardenTool>();
		var rims=new HashSet<GardenRim>();
		var codes=new HashSet<string>();
		for (int index=0;index<GardenIdeas.Titles.Length;index++)
		{
			var idea=GardenIdeas.Make(index);
			string title=GardenIdeas.Titles[index];
			Check(codes.Add(idea.Code) && GardenPlan.Parse(idea.Code)==idea,"Eigenständige Vorlage "+title);
			if (index<3) continue;
			var water=new GardenWater(idea);
			Check(water.Total==water.Wet,"Kein trockener Bach in "+title);
			var paths=idea.PathsFrom(new(4,-3));
			Check(paths.Count>=7 && paths.Count==GardenPlan.Fields.Count(p=>idea.At(p).Path),
				"Alle Wege sind vom Steg aus verbunden in "+title);
			foreach (var cell in GardenPlan.Fields)
			{
				var model=idea.At(cell);
				pieces.Add(model.Tool);
				if (model.Rim!=0) rims.Add(model.Rim);
				if (!model.Border && model.Tool!=GardenTool.Garland) continue;
				Check(Enumerable.Range(0,6).Any(i=>{
					var next=idea.At(HexDirections.GetNeighbor(cell,i));
					return model.Railing(next,i) || model.Cord(next);
				}),"Kein einzelner Zaunpfahl, Lichtmast oder Heckensetzling in "+title+" "+cell);
			}
		}
		Check(rims.Count==9,"Alle neun Ränder lassen sich in der Sammlung besichtigen");
		var masters = new HashSet<string>();
		Check(GardenGifts.Count==8, "Zwei Bände mit vier Werkstattvorlagen");
		for (int i=0;i<GardenGifts.Count;i++)
		{
			var gift = new GardenGift(i);
			string name = GardenGifts.Title(gift);
			var plan = GardenGifts.Make(gift);
			Check(masters.Add(name) && codes.Add(plan.Code) && GardenPlan.Parse(plan.Code)==plan &&
				plan.Season==gift.Season, "Eigene Vorlage in der richtigen Jahreszeit "+name);
			if (i<4)
			{
				Check(plan.Code.StartsWith("Garten1-"),"Einfache Vorlage aus dem ersten Band "+name);
				continue;
			}
			var paints=GardenPlan.Fields.Select(p=>plan.At(p).Tint).Where(t=>t>0);
			Check(paints.Distinct().Count()>=2,"Farbbeispiele in "+name);
			var wet = new GardenWater(plan);
			Check(wet.Running>0 && wet.Wet==wet.Total && wet.Watered>=3 && plan.Count>=48,
				"Fließendes Wasser und versorgte Beete in "+name);
			int length=plan.PathsFrom(new(4,-3)).Count;
			Check(length>=7 && length==GardenPlan.Fields.Count(p=>plan.At(p).Path),
				"Alle Wege der Meisterstücke beginnen am Steg in "+name);
			foreach (var cell in GardenPlan.Fields)
			{
				var piece=plan.At(cell);
				if (!piece.Border && piece.Tool!=GardenTool.Garland) continue;
				Check(Enumerable.Range(0,6).Any(i=>{
					var next=plan.At(HexDirections.GetNeighbor(cell,i));
					return piece.Railing(next,i) || piece.Cord(next);
				}),"Paare aus Lichtern, Hecken oder Zäunen in "+name+" "+cell);
			}
		}

		for (int tool=10;tool<GardenPiece.Count;tool++)
			Check(pieces.Contains((GardenTool)tool),"Beispiel für "+GardenPiece.Name((GardenTool)tool));
	}
}
