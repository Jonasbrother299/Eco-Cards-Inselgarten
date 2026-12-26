using Godot;
using static GardenTool;

public partial class WoodlandTests
{
	private void CheckGardenChanges()
	{
		for (int index=0;index<GardenPlan.Fields.Count;index++)
		{
			var cell=GardenPlan.Fields[index];
			Check(GardenPlan.IndexOf(cell)==index,"Feldindex für "+cell);
			var empty=new GardenPlan();
			var section=GardenDelta.Compare(empty,empty.Place(cell,new(Fence,0)),new(empty));
			foreach (var target in GardenPlan.Fields)
			{
				int distance=GardenGroup.Range(new HexCoord(cell.Q-target.Q,cell.R-target.R));
				Check(section.Touches(target)==(distance<=1),"Zaunbau betrifft genau das Beet und seine Nachbarn");
			}
		}
		foreach (int q in new[] {int.MinValue,int.MaxValue,-8,-5,5,9,133})
			Check(GardenPlan.IndexOf(new(q,q))==-1 && GardenPlan.IndexOf(new(q,0))==-1 &&
				GardenPlan.IndexOf(new(0,q))==-1,"Keine Adressen außerhalb der Insel");
		Check(GardenPlan.IndexOf(default)==-1 && GardenPlan.IndexOf(new(4,4))==-1,"Mitte und Wasser aussparen");
		var t=new HexCoord(1,1);
		var garden=new GardenPlan().Place(t,new(Tulip,0));
		var canal=new GardenWater(garden);
		var colour=GardenDelta.Compare(garden,garden.Place(t,new(Tulip,0,3)),canal);
		Check(colour.Touches(t) && System.Numerics.BitOperations.PopCount(colour.Fields)==1 &&
			!colour.Lamps && !colour.Shore && ReferenceEquals(colour.Water,canal),"Nur die Blütenfarbe tauschen");
		var dusk=GardenDelta.Compare(garden,garden with { Evening=true },canal);
		Check(dusk.Fields==0 && ReferenceEquals(canal,dusk.Water),"Der Himmel verändert keine Modelle");
		var lamp=GardenDelta.Compare(garden,garden.Place(t,new(Lantern,3)),canal);
		Check(lamp.Lamps && !lamp.Shore,"Lichtquellen ändern sich auch mitten auf der Insel");
		var deck=GardenDelta.Compare(garden,garden.Place(new(-4,1),new(Skiff,0)),canal);
		Check(deck.Shore && deck.Lamps,"Anlegen braucht Platz am Wasser und eine Laterne");
		var source=new HexCoord(-3,0);
		var row=new GardenPlan().Stroke(new(-3,1),new(2,1),new(Channel,0))
			.Place(source,new(Spring,0)).Place(new(2,2),new(Apple,0))
			.Place(new(3,1),new(Market,0)).Place(new(1,2),new(Jet,0));
		var wet=new GardenWater(row);
		var dry=GardenDelta.Compare(row,row.Place(source,default),wet);
		Check(wet.Stock(new(3,1))==1 && dry.Water.Stock(new(3,1))==0 &&
			dry.Touches(new(3,1)) && dry.Touches(new(2,2)) && dry.Touches(new(1,2)) &&
			!dry.Touches(new(-1,-3)),"Der letzte Tropfen erreicht Obstbaum, entfernten Stand und Fontäne");
		var join=new HexCoord(0,1);
		var flood=GardenDelta.Compare(row,row.Place(join,new(Spring,0)),wet);
		Check(flood.Water.Wet==wet.Wet && wet.Depth(new(2,1))!=flood.Water.Depth(new(2,1)) &&
			flood.Touches(new(2,1)),"Neue Fließrichtung bei durchgehend nassem Bach");
	}
}
