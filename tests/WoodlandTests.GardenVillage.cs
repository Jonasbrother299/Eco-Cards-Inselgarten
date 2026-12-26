using Godot;
using System;
using System.Linq;
using static GardenTool;

public partial class WoodlandTests
{
	private void CheckVillage()
	{
		string[] names={"Pflaster","Arkade","Stadthaus","Backhaus","Café","Bistrotisch","Blumenladen","Blumenwagen","Uhrturm"};
		var tools=new GardenIndex(new GardenPlan());
		var sample=new GardenPlan();
		for (int i=0;i<names.Length;i++)
		{
			var piece=new GardenPiece((GardenTool)(73+i),i==0?0:4,6,GardenRim.Light);
			Check(piece.Normalized()==piece && GardenPiece.Page(piece.Tool)==8 &&
				GardenPiece.Slot(8,i+1)==piece.Tool && piece.Title==names[i] && piece.Paintable &&
				!piece.Quay && !piece.Botanical && !piece.Water && piece.Path==(i<2) && piece.Seat==(i==5) &&
				piece.HasDoor==(i is 2 or 3 or 4 or 6 or 8) && GardenChart.Fill(piece with { Tint=0 }).A==1,
				"Dorfwerkzeug "+names[i]);
			sample=sample.Place(GardenPlan.Fields[i],piece);
			Check(tools.Find(names[i],GardenFilter.Buildings).First().Piece.Tool==piece.Tool,
				"Eigenes Gebäude im Katalog "+names[i]);
		}
		Check(sample.Count==9 && sample.Code.StartsWith("Garten4-") && GardenPlan.Parse(sample.Code)==sample,
			"Alle Dorfstücke mit Farbe und Licht aus dem Gartencode lesen");
		Check(tools.Find("cafe").First().Piece.Tool==Cafe && tools.Find("baeckerei").First().Piece.Tool==Bakery &&
			tools.Find("glocke").Any(x=>x.Piece.Tool==Clocktower) && tools.Find("pflaster",GardenFilter.Paths).First().Piece.Tool==Plaza,
			"Suche mit Akzent, Umschrift und Synonym");

		var frame=new Transform3D(new Basis(Vector3.Up,Mathf.DegToRad(-75)),new(12.55938f,0,-3.36528f));
		var site=new HexCoord(-2,1);
		var free=new GardenPlan();
		foreach (var item in new[]{Plaza,Arcade,Townhouse,Bakery,Cafe,Bistro,Florist,FlowerCart,Clocktower})
		for (int direction=0;direction<6;direction++)
		{
			var piece=new GardenPiece(item,direction).Normalized();
			var walk=new GardenFootpath(free.Place(site,piece),1.25f,Vector2.Zero,frame,4.088f);
			var point=walk.Point(site);
			var x=Vector2.Right.Rotated(-piece.Turn*Mathf.Pi/3);
			Check(walk.Safe(point)==piece.Path,"Nur Platz und Bogen erlauben Durchgang "+item);
			if (item==Plaza)
				Check(walk.Ground(point+x*.95f)==Footing.Rock,"Steinschritte bis zum Platzrand");
			if (item==Arcade)
				Check(!walk.Safe(point+x*.81f) && !walk.Safe(point-x*.81f) && walk.Safe(point+x*.37f),
					"Platz zwischen beiden Pfeilern der Arkade "+direction);
			if (item==Bistro)
				Check(walk.Approach(point,out var here) && walk.Bench(here)?.Tool==Bistro,"Am Tisch Platz nehmen "+direction);
		}
		for (int turn=0;turn<6;turn++)
		for (int edge=0;edge<6;edge++)
		{
			var next=HexDirections.GetNeighbor(site,edge);
			var plan=free.Place(site,new(Arcade,turn)).Place(next,new(Plaza,0,4));
			Check(plan.SquareMask(site)==1<<Mathf.PosMod(edge-turn,6) && plan.SquareMask(next)==1<<((edge+3)%6),
				"Eine gemeinsame Fuge für zwei gedrehte Seiten");
		}
		var carpet=free.Stamp(new(0,1),new(Plaza,0),GardenPattern.Wreath).Place(new(-1,2),new(Plaza,0));
		Check((carpet.SquareMask(new(0,1))&64)!=0 && (carpet.SquareMask(new(-1,2))&64)==0,
			"Windrosen markieren den Platz in größeren Abständen, auch am Rand");
		var road=free.Place(new(-3,1),new(Townhouse,1)).Place(new(2,1),new(Bakery,4))
			.Place(new(-1,1),new(Arcade,1,3));
		var lane=GardenRoute.Join(road,new(Plaza,0,4),true,new(-3,1),new(2,1));
		Check(lane.CanBuild && lane.Changes==3 && lane.Plan.Exits(new(-1,1))==9 &&
			lane.Plan.At(new(0,1))==new GardenPiece(Plaza,0,4) && lane.Plan.Paving(new(-3,1))==1 &&
			lane.Plan.Paving(new(2,1))==8,"Gefärbtes Pflaster zwischen zwei Eingängen durch einen Bogen");
		foreach (var host in new[]{Townhouse,Clocktower,Bakery,Cafe,Florist})
		{
			var mounts=GardenBoxes.Mounts(host);
			Check(mounts.Length==2 && GardenBoxes.Grows(new(host,0,2,GardenRim.Star)) &&
				!GardenBoxes.Grows(new(host,0,2,GardenRim.Light)),"Zwei bepflanzbare Fenster für "+host);
			foreach (var bracket in mounts)
			{
				Vector3 o=bracket.Origin;
				Check(o.Y>.54f && o.X*bracket.Basis.Z.X+o.Z*bracket.Basis.Z.Z>.43f &&
					bracket.Basis.Determinant()>.29f && bracket.Basis.Determinant()<=1.15f,
					"Blumenkästen über dem Boden zeigen vom Haus weg "+host);
			}
		}

		var tower=new GardenFootpath(free.Place(site,new(Clocktower,2)),1.25f,Vector2.Zero,frame,4.088f);
		Check(tower.BellLevel(tower.Point(site))==1 && tower.BellLevel(tower.Point(new(2,1)))==0 &&
			tower.BellLevel(tower.Point(new(-4,1))) is >.15f and <.94f,"Leiserer Glockenklang mit zunehmendem Abstand");
		Check(GardenSound.Strikes(5.1f,5.3f) && GardenSound.Strikes(19.98f,20.36f) &&
			!GardenSound.Strikes(20.37f,20.45f) && !GardenSound.Strikes(19.857f,19.857f) &&
			!GardenSound.Strikes(15.71f,5.3f) && !GardenSound.Strikes(1.4f,29.3f),
			"Nur beim ersten Ausschlag der Glocke, ohne Nachholen nach einer Pause");
		using (var sound=GardenSound.BellSound())
		{
			var samples=System.Runtime.InteropServices.MemoryMarshal.Cast<byte,short>(sound.Data.AsSpan());
			float power=0, peak=0, tail=0;
			for (int i=0;i<samples.Length;i++)
			{
				float amp=samples[i]/32768f;
				power+=amp*amp;
				peak=Mathf.Max(peak,Mathf.Abs(amp));
				if (i>=samples.Length*3/4) tail+=amp*amp;
			}
			Check(samples.Length is >=44100 and <=66150 && sound.MixRate==22050 &&
				power/samples.Length is >.001f and <.038f && tail<power*.05f && peak is >.251f and <.99f &&
				samples[0]==0 && samples[^1]==0,"Ein weicher Anschlag und ein sauber ausklingender Bronzeguss");
		}
		var mill=new HexCoord(-2,1);
		var oven=new HexCoord(1,1);
		var cafe=new HexCoord(2,0);
		var table=new HexCoord(4,-3);
		var lemon=new HexCoord(3,0);
		var mint=new HexCoord(3,-1);
		var wheat=new HexCoord(-4,1);
		var well=new HexCoord(-4,0);
		var bread=new GardenPlan().Place(well,new(Spring,1)).Place(wheat,new(Wheat,0))
			.Place(mill,new(Windtower,5)).Place(oven,new(Bakery,4)).Place(cafe,new(Cafe,4))
			.Place(table,new(Bistro,5)).Place(lemon,new(Lemon,0)).Place(mint,new(Mint,0)).Place(new(4,-1),new(Well,0));
		var shop=new GardenWater(bread);
		Check(shop.Delivery(mill).Contents==1 && shop.Delivery(oven).Contents==1 &&
			shop.Delivery(cafe).Contents==7 && shop.Delivery(table).Contents==7,
			"Durchgehende Lieferkette von der Quelle bis zum gedeckten Tisch");
		Check(shop.Delivery(table).Direct==GardenReach.At(cafe) && shop.Delivery(table).Sources==
			(new[]{wheat,mill,oven,lemon,mint,cafe}).Aggregate(0UL,(bits,p)=>bits|GardenReach.At(p)),
			"Der Plan zeigt den direkten Lieferanten und das Ursprungsfeld über die ganze Insel hinweg");
		var without=GardenDelta.Compare(bread,bread.Place(well,default),shop);
		Check(without.Water.Delivery(table).Contents==6 && without.Touches(cafe) && without.Touches(table) &&
			without.Touches(oven) && without.Touches(mill) && !without.Touches(mint),
			"Entfernte Gebäckauslage aktualisieren, benachbarte Minze nicht neu aufbauen");
		foreach (var cell in new[]{wheat,mill,oven})
		{
			var delta=GardenDelta.Compare(bread,bread.Place(cell,default),shop);
			Check(delta.Touches(table) && delta.Water.Delivery(table).Contents==6,
				"Das fehlende Glied bei "+cell+" trennt die Lieferkette");
		}
		Check(new GardenWater(bread.Place(cafe,default)).Delivery(table).Contents==0 &&
			new GardenWater(bread.Swap(oven,new(2,1))).Delivery(table).Contents==6 &&
			new GardenWater(bread.Place(mint,default)).Delivery(table).Contents==3 &&
			new GardenWater(bread.Place(lemon,default)).Delivery(table).Contents==5,
			"Ein Tisch braucht ein Café, eine Bäckerei braucht Mehl und Getränke brauchen die richtige Ernte");
		var other=bread.Place(new(3,-3),new(Cafe,0));
		Check(new GardenWater(other).Delivery(table).Direct==GardenReach.At(cafe),
			"Bei mehreren Cafés kommt die vollständigste Lieferung an den Tisch");

		var store=new HexCoord(0,1);
		var cart=new HexCoord(3,1);
		var rose=new HexCoord(-3,1);
		var garden=new GardenPlan().Place(store,new(Florist,2)).Place(cart,new(FlowerCart,1))
			.Place(new(-2,0),new(Well,0)).Place(rose,new(Rose,0,1)).Place(new(-1,0),new(Daffodil,1,3))
			.Place(new(-2,1),new(Cornflower,0,5)).Place(new(-1,-1),new(Cornflower,0,6));
		var florist=new GardenWater(garden);
		var bouquet=florist.Delivery(cart);
		Check(bouquet.Contents==7 && bouquet.Hues!=0 && bouquet.Hues==florist.Delivery(store).Hues,
			"Der Wagen führt dieselben drei Sträuße wie der Laden");
		var dye=GardenDelta.Compare(garden,garden.Place(rose,new(Rose,0,4)),florist);
		Check(dye.Water.Delivery(cart).Hues!=bouquet.Hues && dye.Touches(cart) && dye.Touches(store) &&
			dye.Touches(rose) && System.Numerics.BitOperations.PopCount(dye.Fields)==3,
			"Nur Blüte, Blumenladen und Wagen wechseln die Farbe");
		Check(new GardenWater(garden.Place(rose,default)).Delivery(cart).Contents==3 &&
			new GardenWater(garden.Place(rose,new(Mint,0))).Delivery(cart).Contents==3 &&
			new GardenWater(garden.Place(new(-2,0),default)).Delivery(cart).Contents==0,
			"Eine Sorte nie doppelt zählen, keine Kräuter oder trockenen Blumen binden");
		var round=GardenPlan.Parse(garden.Code);
		Check(new GardenWater(round).Delivery(cart)==bouquet,"Die Sträuße überstehen das Teilen als Gartencode");
	}
}
