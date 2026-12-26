using Godot;
using System.Linq;
using static Godot.Mathf;

public partial class WoodlandTests
{
	private void CheckBridges()
	{
		var empty=new GardenPlan();
		var corner=new HexCoord(-4,0);
		var side=new HexCoord(-4,1);
		var slope=new HexCoord(-4,2);
		var inlet=new HexCoord(-2,-2);
		string pattern="Garten2-8xP"+new string('.',118);
		var first=GardenPlan.Parse(pattern);
		Check(first!=null && first.Code==pattern,"Klappbrücke im sonst ungenutzten Drehplatz");
		string Plain(string symbol)=>pattern.Replace("xP",symbol);
		var pier=new GardenPiece(GardenTool.Pier,0,3);
		var bridge=first.At(corner);
		Check(bridge!=pier && bridge.Tool==pier.Tool && bridge.Tint==3 && bridge.Turn==0 && !bridge.Rotates &&
			bridge.Timber && bridge.Path && bridge.Quay && empty.Place(corner,bridge)==first &&
			GardenPlan.Parse(Plain("xO")).At(corner)==pier && GardenPlan.Parse(Plain("x2"))==null &&
			GardenPlan.Parse(Plain("yP"))==null && GardenPlan.Parse(Plain("xv"))==null,
			"Die Bauform gilt nur für Stege, alte Pläne und Farbgrenzen bleiben erhalten");
		var cards=Enumerable.Range(0,7).Select(i=>GardenPaint.Index(bridge with { Tint=i }));
		var other=Enumerable.Range(0,7).Select(i=>GardenPaint.Index(pier with { Tint=i }));
		Check(cards.Concat(other).Distinct().Count()==14, "Eigene Werkzeugbilder in allen Farben für Brücke und Steg");
		var crossing=GardenDelta.Compare(first,first.Place(corner,pier),new(first));
		Check(crossing.Shore && crossing.Lamps && crossing.Touches(corner),
			"Ein Tausch mit dem Steg verschiebt die Lampen und die Seerosen");
		var mask=GardenGroup.Capture(first,corner,1).Rotate().Mirror().Pack();
		var group=GardenGroup.Open(GardenPlan.Parse(mask.Code,true));
		Check(group.AtTarget(empty,slope,true).Preview.At(slope)==bridge &&
			!group.AtTarget(empty,inlet,true).Fits && first.Swap(corner,inlet)==first &&
			first.Swap(corner,side).At(side)==bridge &&
			empty.Stamp(inlet,bridge,GardenPattern.Wreath)==empty,
			"Als Gruppe oder versetzt nur an Ufern mit Land auf der anderen Seite");
		var full=empty;
		foreach (var cell in GardenPlan.Fields)
		{
			bool fits=GardenGroup.Range(cell)==4 && !(cell.Q==4 && cell.R<=-2) && !cell.Equals(inlet);
			Check(bridge.Fits(cell)==fits && (empty.Place(cell,bridge).Count==1)==fits &&
				(GardenPlan.Parse(empty.Place(cell,bridge,true).Code)!=null)==fits,
				"Fester Halt an beiden Ufern bei "+cell);
			full=full.Place(cell,bridge with { Rim=GardenRim.Light });
		}
		Check(full.Count==20 && GardenPlan.Parse(full.Code)==full,"Alle zwanzig Brücken mit einem Rand");
		var mill=new Transform3D(new Basis(Vector3.Up,DegToRad(-75)),new(12.55938f,0,-3.36528f));
		var walk=new GardenFootpath(full,1.25f,Vector2.Zero,mill,4.088f);
		foreach (var cell in GardenPlan.Fields.Where(bridge.Fits))
		{
			var o=walk.Point(cell);
			var d=o.Normalized();
			var radius=o.Length()*2.25f;
			var far=walk.Move(o,d*19.56f);
			Check(Abs(far.Length()-radius)<.207f && walk.Safe(far) && walk.Ground(far)==Footing.Deck &&
				!walk.Safe(d*(radius+.7f)), "Auf den Planken bis zur Bank "+cell);
			var lateral=d.Orthogonal();
			bool safe=true;
			for (float t=o.Length()+1.496f;t<=radius-.35f;t+=.244f)
			{
				Vector2 center=d*t;
				safe&=walk.Safe(center-lateral*.288f) && walk.Safe(center+lateral*.288f) &&
					!walk.Safe(center+lateral*1.126f) && !walk.Safe(center-lateral*1.126f);
			}
			Check(safe,"Auf allen Brücken zwischen den Geländern bleiben "+cell);
			var seat=walk.Bench(far);
			var card=new GardenView(far,Atan2(-d.X,-d.Y),-.183f,63,true);
			Check(seat.HasValue && seat.Value.Forward.Dot(-d)>.999f && card.Fits(walk) &&
				walk.Move(far,-d*(far.Length()-o.Length())).DistanceTo(o)<.001f, "Hinsetzen und zurück zum Garten "+cell);
		}
		var harbor=GardenIdeas.Make(15);
		Check(harbor.At(side).Drawbridge && harbor.PathsFrom(GardenShore.Landing).Contains(side) &&
			GardenPlan.Parse(harbor.Code)==harbor && GardenProjects.Survey(harbor)[15].Finished,
			"Windhafen mit einer erreichbaren Klappbrücke");
		var view=new GardenFlight(harbor,1.25f,GardenShore.Landing,side);
		var aim=view.Frame(GardenFlight.Focus,.3f).Target;
		Check(Abs(new Vector2(aim.X,aim.Z).Length()-GardenVoyage.Radius)<.007f,
			"Der Detailflug umkreist die beweglichen Klappen mitten auf dem Fluss");
		var search=new GardenIndex(full.Place(corner,pier));
		Check(search.Find("Klappbruecke",GardenFilter.Paths).Single().Used==19 &&
			search.Find("Steg").First().Used==1 && search.Find("Zugbrücke",GardenFilter.Water).Single().Piece.Tool==GardenTool.Pier,
			"Stege und Klappbrücken getrennt zählen");
	}
}
