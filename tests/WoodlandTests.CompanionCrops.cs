using Godot;
using System.Linq;
using static GardenTool;

public partial class WoodlandTests
{
	private void CheckCompanionCrops()
	{
		var shop=new HexCoord(-2,0);
		var cart=new HexCoord(-3,0);
		var market=new HexCoord(-1,3);
		var bed=new HexCoord(-1,0);
		var kitchen=new HexCoord(-2,1);
		var field=new HexCoord(-2,2);
		var apron=new HexCoord(-1,2);
		var land=new GardenPlan().Place(new(-1,1),new(Spring,0)).Place(shop,new(Florist,0))
			.Place(cart,new(FlowerCart,0)).Place(market,new(Market,1)).Place(new(0,2),new(Cafe,0))
			.Place(new(-3,2),new(Windtower,1)).Place(new(0,1),new(Lemon,0))
			.Place(bed,new(Tulip,0,1,Second:new(Peony,3)))
			.Place(kitchen,new(Carrot,0,Second:new(Mint)))
			.Place(field,new(Fern,0,Second:new(Wheat)))
			.Place(apron,new(Fern,0,Second:new(Cornflower)));
		var water=new GardenWater(land);
		Check(water.Watered==5 && water.Produce(land,kitchen)==6 && water.Stock(market)==7 &&
			water.Delivery(new(0,2)).Contents==6 && water.Delivery(new(-3,2)).Contents==1,
			"Beide Sorten im Mischbeet versorgen Markt, Mühle und Café nach einer einzigen Bewässerung");
		Check(water.Delivery(shop).Hues==0x831 && water.Delivery(cart).Hues==0x831 &&
			water.Delivery(shop).Direct==(GardenReach.At(bed)|GardenReach.At(apron)),
			"Zwei benachbarte Blumen aus demselben Beet ergeben zwei Sträuße");
		var recoloured=land.Place(bed,land.At(bed) with {Second=new(Peony,6)});
		var delta=GardenDelta.Compare(land,recoloured,water);
		Check(delta.Water.Delivery(cart).Hues==0x861 && delta.Touches(cart) && delta.Touches(shop) && !delta.Touches(market),
			"Eine neue Blütenfarbe auf der Rückseite kommt bis zum Blumenwagen");
		var mono=land.Place(bed,land.At(bed) with {Second=new(Tulip,2)});
		var reduced=GardenDelta.Compare(land,mono,water);
		Check(reduced.Water.Delivery(cart).Hues==0x81 && reduced.Touches(cart) &&
			new GardenIndex(mono).Find("Tulpe",GardenFilter.Used).Single(e=>e.Piece.Tool==Tulip).Used==1,
			"Zwei Farben derselben Art zählen als ein Fundort");
		var without=land.Place(kitchen,new(Carrot,0));
		var change=GardenDelta.Compare(land,without,water);
		Check(change.Touches(market) && change.Water.Stock(market)==3 && change.Water.Delivery(new(0,2)).Contents==2,
			"Nur die zweite Hälfte umgepflanzt, die Minze fehlt am Stand und im Café");
		var projects=GardenProjects.Survey(land);
		Check(projects[0].Steps[0].Value==1 && projects[0].Steps[1].Value==3 && projects[23].Steps[0].Value==3 &&
			projects[20].Steps.Select(step=>step.Value).SequenceEqual(new[]{1,1,1}) && projects[19].Steps[1].Value==3,
			"Der Kranz zählt Felder, die Sorten zählen beide Hälften und am Kornfeld blühen die richtigen Pflanzen");
		var list=new GardenIndex(land);
		Check(list.Find("Kornblume",GardenFilter.Used).Single(e=>e.Piece.Tool==Cornflower).Used==1 &&
			list.Find("Weizen",GardenFilter.Used).Single(e=>e.Piece.Tool==Wheat).Used==1,
			"Auch im Katalog lassen sich die Begleitpflanzen wiederfinden");
	}
}
