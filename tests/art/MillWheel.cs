using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// Model space origin is the bearing. The complete wheel animates as a
	// single rigid object. Its lowest paddles run about 30 cm under water.
	private void Wheel()
	{
		int edges = far ? WaterMill.Paddles : 48;
		for (int k=0;k<2;k++)
		{
			float z = k == 0 ? .407f : -.407f;
			var o = Z*z;
			Hoop(o,1.416f,.175f,.112f,k == 0 ? Honey : Wood,steps:edges);
			if (!far)
			{
				float s = Sign(z);
				Hoop(o+Z*s*.05f,1.405f,.028f,.023f,new("e5a564"),steps:edges);
				Hoop(o+Z*s*.052f,1.263f,.02f,.022f,Beam,steps:edges);
				Hoop(o,1.427f,.024f,.071f,Iron,Finish.Iron,edges);
			}
			for (int i=0;i<8;i++)
			{
				float t = i*Tau/8;
				var v = new Vector3(Cos(t),Sin(t),0);
				var u = new Vector3(-v.Y,v.X,0);
				Rail(o+v*.115f,o+v*1.299f,.124f,.097f,Tint(Honey,.11f));
				if (far) continue;
				var point = o+v*1.317f;
				var face = Z*Sign(z);
				Rod(point+face*.054f,point+face*.078f,.057f,Iron,Finish.Iron);
				Rod(point+face*.075f,point+face*.096f,.029f,Brass,Finish.Brass,6);
				Rail(o+v*.42f+u*.012f,o+v*.24f+u*.29f,.08f,.072f,Wood);
			}
			Rod(o-Z*.09f,o+Z*.09f,.266f,Wood,sides:far ? 8 : 16);
			if (!far)
			{
				Hoop(o,.28f,.031f,.113f,Iron,Finish.Iron);
				for (int i=0;i<8;i++)
				{
					var point = o+Y.Rotated(Z,i*Pi/4+.2f)*.219f;
					var face = Z*Sign(z);
					Rod(point+face*.088f,point+face*.109f,.021f,Iron,Finish.Iron,6);
				}
			}
		}

		for (int i=0;i<WaterMill.Paddles;i++)
		{
			float a = Tau*i/WaterMill.Paddles;
			var radial = new Vector3(Cos(a),Sin(a),0);
			var along = radial.Rotated(Z,Pi/2);
			var centre = radial*WaterMill.ScoopRadius;
			var across = new Vector3(0,0,.37f);
			var tilt = radial.Rotated(Z,-.174f);
			var plane = along.Rotated(Z,-.174f);
			Box(centre,across,tilt*.154f,plane*.029f,Tint(Honey,.13f));
			if (!far)
			{
				Box(centre+tilt*.142f,across,tilt*.025f,plane*.037f,Trim);
				Box(centre-tilt*.103f-plane*.041f,across,tilt*.038f,plane*.024f,Deep);
				foreach (int side in new[] {-1,1})
					Box(centre+across*.9f*side+plane*.052f,tilt*.116f,plane*.028f,Z*.032f,Beam);
			}
		}
		Rod(-Z*1.235f,Z*.782f,.154f,Beam,sides:far ? 8 : 16);
		Rod(.52f*Z,.607f*Z,.18f,Iron,Finish.Iron);
		Rod(.71f*Z,.789f*Z,.165f,Iron,Finish.Iron);
		Rod(.76f*Z,.821f*Z,.098f,Brass,Finish.Brass,8);
	}
}
