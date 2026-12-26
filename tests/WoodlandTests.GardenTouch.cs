using Godot;
using static Godot.Mathf;

public partial class WoodlandTests
{
	private void CheckGardenTouch()
	{
		var origin=new Vector2(2.7f,-3.9f);
		var rest=default(GardenTouch);
		Check(rest.Sole==Vector4.Zero && rest.Wake==Vector4.Zero && rest.Step(null,.1f)==rest,
			"Keine Bewegung in unberührter Wiese");
		var first=rest.Step(origin,.023f);
		Check(first.Sole.X==origin.X && first.Sole.Y==origin.Y && first.Sole.Z is >0 and <.2f &&
			first.Lag==Vector2.Zero,"Weiches Aufsetzen am Ort der Kamera, keine Spur vom Nullpunkt");
		var still=first.Step(origin,1f);
		Check(still.Sole.Z==1 && still.Step(origin,.04f)==still,
			"Beim Stehen bleiben die Uniformen konstant");
		foreach(float speed in new[]{.72f,2.302f,4.2f})
		{
			var v=new Vector2(.8f,-.6f)*speed;
			var expected=still.Step(origin+v,1f);
			foreach (int hz in new[]{5,15,30,60,144,240})
			{
				var move=still;
				for (int k=1;k<=hz;k++) move=move.Step(origin+v*(k/(float)hz),1f/hz);
				Check(move.Foot.IsEqualApprox(origin+v) && move.Lag.DistanceTo(expected.Lag)<.0008f &&
					move.Lag.Length() is >.125f and <1.07f && move.Lag.Normalized().Dot(v.Normalized())<-.999f,
					"Spur hinter der Bewegung unabhängig von der Bildrate "+hz);
				Check(move.Wake.IsFinite() && move.Sole.IsFinite() && move.Step(move.Foot,.153f).Lag.Length()<move.Lag.Length()*.6f,
					"Der letzte Schritt klingt am Standplatz ab");
				Check(move.Step(null,.09f).Strength is >.25f and <1f && move.Step(null,1f)==rest,
					"Nach dem Aufstehen oder beim Abheben federn die Halme zurück");
				Check(move.Step(origin*5,.026f).Lag==Vector2.Zero,"Kein quer durch die Insel gezogener Strich beim Sprung zum Steg");
			}
		}
		var left=still.Step(origin+Vector2.Left*.43f,.122f);
		var turn=left.Step(origin+Vector2.Up*.196f+Vector2.Left*.43f,.083f);
		Check(turn.Lag.X>0 && turn.Lag.Y>0 && turn.Lag.Length()<.462f,"Nachwirkung beider Richtungen in der Kurve");
		Check(turn.Step(turn.Foot,3f).Lag==Vector2.Zero && turn.Step(turn.Foot,0f)==turn,
			"Begrenzte Nachwirkung bis zum Stillstand");
	}
}
