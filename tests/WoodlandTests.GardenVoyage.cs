using Godot;
using System;
using System.Linq;
using static Godot.Mathf;

public partial class WoodlandTests
{
	private void CheckVoyage()
	{
		using (var sound=GardenSound.OarSound())
		{
			byte[] wave=sound.Data;
			var samples=System.Runtime.InteropServices.MemoryMarshal.Cast<byte,short>(wave.AsSpan());
			float power=0, peak=0;
			foreach (short v in samples)
			{
				float amp=v/32768f;
				power+=amp*amp;
				peak=Max(peak,Abs(amp));
			}
			Check(samples.Length is >=13230 and <24750 && sound.MixRate==22050 &&
				power/samples.Length is >.00069f and <.045f && peak is >.215f and <.987f &&
				samples[0]==0 && samples[^1]==0,"Sanfter Ruderschlag mit ausklingenden Tropfen");
		}
		Check(GardenVoyage.Dips(.195f,.28f) && !GardenVoyage.Dips(.32f,.764f) &&
			GardenVoyage.Dips(1.862f,2.025f) && !GardenVoyage.Dips(.243f,.243f) &&
			!GardenVoyage.Dips(8f,.14f),"Nur das Eintauchen der Blätter löst den Klang aus");
		foreach (int hz in new[]{5,24,71,165})
		{
			int dips=0;
			for (int k=0;k<100*hz;k++)
				if (GardenVoyage.Dips((float)k/hz,(k+1f)/hz)) dips++;
			Check(dips==59,"Gleicher Rudertakt bei "+hz+" Bildern pro Sekunde");
		}
		var bridge=new Transform3D(new Basis(Vector3.Up,DegToRad(-75)),new(12.55938f,0,-3.36528f));
		var empty=new GardenPlan();
		var full=empty;
		var berths=GardenPlan.Fields.Where(GardenShore.Free).ToArray();
		foreach (var p in berths) full=full.Place(p,new(GardenTool.Boathouse,0));
		GardenFootpath Walk(GardenPlan design)=>new(design,1.25f,Vector2.Zero,bridge,4.088f);
		var path=Walk(full);
		var vacant=Walk(empty);
		foreach (var cell in berths)
		{
			var fixture=path.Wharf(cell);
			Check(fixture is { Tool:GardenTool.Boathouse } && !vacant.Wharf(cell).HasValue,
				"Ausflug nur an Anlegern "+cell);
			var trip=new GardenVoyage(fixture.Value,path.Forward);
			Check(trip.Duration>38 && trip.Duration<119,"Fahrtlänge am Anleger "+cell);
			var start=trip.At(0);
			var end=trip.At(1);
			var d=GardenShore.Forward(cell);
			var cross=new Vector2(d.Y,-d.X);
			var cast=path.Point(cell)+d*2.562f+cross*GardenVoyage.Offset;
			Check(start.Position.DistanceTo(cast)<.001f && end.Position.DistanceTo(cast)<.001f &&
				start.Speed==0 && end.Speed==0 && Abs(AngleDifference(start.Yaw,GardenShore.Angle(cell)))<.001f &&
				Abs(AngleDifference(start.Yaw,end.Yaw))<.001f,"Anlegen an exakt demselben Platz "+cell);
			// Even a lily floating beyond the prow at rest must part when
			// the boat sails out of the shed. Other bays stay independent.
			int flag=GardenShore.Occupied(empty.Place(cell,new(GardenTool.Skiff,0))).Boats;
			bool open=true;
			for (float z=2.56f;z<=5.69f;z+=.2f)
			{
				Vector2 lily=path.Point(cell)+d*z+cross*(GardenVoyage.Offset+.55f);
				if (lily.Length()>13.429f) break;
				int flags=GardenShore.Under(new(lily.X,0,lily.Y),1.25f,.37f);
				open&=flags==flag;
			}
			Check(open,"Seerosen auf der gesamten Ausfahrt aussparen "+cell);
			Check(!new GardenView(Vector2.Zero,0,.3f,56,false,new(GardenOuting.Boat,cell,.5f)).InRange,
				"Die Außenansicht bleibt über der Wasserlinie");
			int steps=CeilToInt(trip.Duration*24);
			bool moving=false, free=true, smooth=true, turn=false;
			var prev=start;
			for (int k=1;k<=steps;k++)
			{
				var now=trip.At((float)k/steps);
				var p=now.Position;
				smooth&=p.IsFinite() && p.DistanceTo(prev.Position)<.133f &&
					Abs(AngleDifference(now.Yaw,prev.Yaw))<.104f && now.Speed is >=0 and <=1.001f &&
					Abs(now.Speed-prev.Speed)<.16f && now.Reach is >=0 and <=1.001f;
				if (now.Speed>.802f && now.Reach>.99f) moving=true;
				if (p.Length()>13.8f && new Vector2(Sin(now.Yaw),Cos(now.Yaw)).Dot(p.Normalized())<-.98f)
					turn=true;
				// Full 1.1 m tip, midships and the transom must stay in
				// the channel, away from bridge piles and other jetties.
				for (int tip=-1;tip<=1;tip++)
				{
					var hull=p+new Vector2(Sin(now.Yaw),Cos(now.Yaw))*1.104f*tip;
					if (hull.Length()>15.28f || hull.Dot(-path.Forward)>0 &&
						Abs(hull.Cross(path.Forward))<1.835f) free=false;
					foreach (var neighbor in berths)
					{
						if (cell.Equals(neighbor)) continue;
						var direction=GardenShore.Forward(neighbor);
						var delta=hull-path.Point(neighbor);
						if (delta.Dot(direction) is >.4f and <4.22f && Abs(delta.Cross(direction))<1.392f)
							free=false;
					}
				}
				prev=now;
			}
			Check(smooth && free && moving && turn,$"Rundfahrt {cell} · ruhig {smooth}, frei {free}, Fahrt {moving}, Wende {turn}");
		}
	}
}
