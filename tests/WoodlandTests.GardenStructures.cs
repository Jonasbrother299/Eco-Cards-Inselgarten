using Godot;
using System;
using System.Linq;

public partial class WoodlandTests
{
	private void CheckGardenStructures()
	{
		var bridge = new Transform3D(new Basis(Vector3.Up,Mathf.DegToRad(-75)),new(12.55938f,0,-3.36528f));
		GardenFootpath Walk(GardenPlan design) => new(design,1.25f,Vector2.Zero,bridge,4.088f);
		var location = new HexCoord(1,1);
		var start = new GardenPlan();
		var center = Walk(start).Point(location);
		foreach (var kind in new[] { GardenTool.Cherry, GardenTool.Willow, GardenTool.Fir, GardenTool.Maple,
			GardenTool.Apple, GardenTool.Firepit, GardenTool.Greenhouse, GardenTool.Pond, GardenTool.Spring,
			GardenTool.Waterwheel, GardenTool.Jet, GardenTool.Lily, GardenTool.Reeds, GardenTool.Spout,
			GardenTool.Windmill, GardenTool.Fence, GardenTool.Hedge, GardenTool.Garland })
		{
			var path=Walk(start.Place(location,new(kind,0)));
			Check(!path.Safe(center) && path.Approach(center,out var eye) && path.Safe(eye),
				$"An {kind} herantreten, ohne hineinzulaufen");
		}
		for (int edge=0;edge<6;edge++)
		{
			var next=HexDirections.GetNeighbor(location,edge);
			var plan=start.Place(location,new(GardenTool.Lily,0)).Place(next,new(GardenTool.Reeds,edge));
			var lake=Walk(plan);
			var ray=lake.Point(next)-center;
			var joint=center+ray*.5f;
			var side=ray.Orthogonal().Normalized();
			Check(!lake.Safe(joint) && !lake.Safe(joint+side*.614f) && !lake.Safe(joint-side*.614f),
				"Verbundene Teiche haben in jeder Richtung ein gemeinsames Ufer");
			var shore=Walk(plan.Place(next,default));
			Check(shore.Safe(joint),"Entfernter Teich gibt die Böschung wieder frei");
			Check(Walk(plan.Place(next,new(GardenTool.Channel,0))).Safe(joint),
				"Seichter Bach bleibt begehbar");
		}
		foreach (var kind in new[] { GardenTool.Fence,GardenTool.Hedge })
		{
			var other=new HexCoord(1,2);
			var plan = start.Place(location,new(kind,0)).Place(other,new(kind,0));
			var path=Walk(plan);
			var middle=center.Lerp(path.Point(other),.5f);
			Check(!path.Safe(middle) && path.Move(middle+Vector2.Right,Vector2.Left*2).X>middle.X &&
				Walk(plan.Place(other,default)).Safe(middle),
				$"Keine Lücke im verbundenen {kind}, nach dem Abbau wieder frei");
		}
		foreach (var kind in new[] { GardenTool.Boardwalk, GardenTool.Pavilion, GardenTool.Footbridge })
		{
			var path = Walk(start.Place(location,new(kind,0)));
			Check(path.Safe(center) && path.Ground(center)==Footing.Deck,
				$"Über {kind} laufen und auf Holz treten");
		}
		for (int turn=0;turn<6;turn++)
		{
			var swing=Walk(start.Place(location,new(GardenTool.Swing,turn)));
			Vector2 forward=Vector2.Down.Rotated(-turn*Mathf.Pi/3);
			var side=Vector2.Right.Rotated(-turn*Mathf.Pi/3);
			Check(!swing.Safe(center) && swing.Bench(center+forward) is { } seat &&
				seat.Tool==GardenTool.Swing && seat.Forward.DistanceTo(forward)<.001f &&
				swing.Approach(center,out var place) && new GardenView(place,Mathf.Atan2(forward.X,forward.Y),.1f,45,true).Fits(swing),
				"Auf der Schaukel sitzen und die Ansicht wiederherstellen "+turn);
			var crossing=Walk(start.Place(location,new(GardenTool.Footbridge,turn)));
			Check(crossing.Safe(center+forward*.76f) && !crossing.Safe(center+side*.548f) &&
				crossing.Ground(center+forward*.67f)==Footing.Deck,"Bachbrücke mit freien Planken und festen Pfosten "+turn);
		}
		var grass=Walk(start.Place(location,new(GardenTool.Lavender,0)));
		Check(grass.Safe(center) && grass.Ground(center)==Footing.Grass,"Durch Blumenbeete gehen");
	}
}
