using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private void GardenRose(Vector3 bud, Vector3 outward, float size, Color petal)
	{
		var axis = outward.Normalized();
		var tangent = axis.Cross(X).Normalized();
		float start = Range(0,Pi);
		// Nested cups, not camera-facing cut-outs. Keep a little dark
		// fold in the centre and turn the lips back towards the light.
		for (int ring=0;ring<(far?1:3);ring++)
		{
			float r = size*(1-ring*.26f);
			var o = bud+axis*size*(ring*.215f);
			int count = 6-ring;
			var lip = ring==0 ? petal.Lightened(.236f) : petal;
			var fold = petal.Darkened(.16f+.14f*ring);
			for (int i=0;i<count;i++)
			{
				Vector3 d = tangent.Rotated(axis,start+ring*.64f+i*Tau/count);
				Vector3 w = d.Cross(axis);
				var end = o + (d+axis*(.54f+ring*.176f))*r;
				var a = end-d*r*.193f-w*r*.527f;
				var b = end-d*r*.214f+w*r*.574f;
				if (far)
				{
					Polygon(new[] { o,a,b },axis,petal,Finish.Petal);
					continue;
				}
				var side = r*.31f*w;
				var p = o+d*r*.53f+axis*(.53f+ring*.17f)*r;
				Polygon(new[] { o,p-side,p+side },axis,fold,Finish.Petal);
				Face(p-side,a,b,p+side,axis,Tint(petal,.117f),Finish.Petal);
				Polygon(new[] {a,end,b},axis,lip,Finish.Petal);
			}
		}
		Vector3 core = bud+axis*size*(far?.44f:.83f);
		Rod(bud,core,size*(far?.355f:.17f),far?GoldPollen:petal.Darkened(.37f),Finish.Petal,5);
	}

	private void Arbor()
	{
		CentreStone();
		float r = .766f, h = 1.563f;
		foreach (int s in new[] {-1,1})
		{
			foreach (int z in new[] {-1,1})
			{
				var foot = new Vector3(s*r,0,z*.23f);
				Rail(foot,foot+h*Y,.097f,.1f,Hazel);
				Block(foot+Y*.114f,new(.151f,.28f,.154f),Slate,Finish.Stone);
				Block(foot+Y*1.52f,new(.134f,.112f,.138f),Pine);
			}

			Hoop(new(0,h,s*.23f),r+.052f,.11f,.103f,Hazel,Finish.Oak,far?8:17,0,Pi);
			for (int j=0;j<4;j++)
			{
				var o = new Vector3(r*s,.44f+j*.347f,0);
				Rail(o-Z*.27f,o+Z*.27f,.058f,.07f,Honey,X,soft:false);
				if (!far)
				{
					Rail(o-Z*.237f,o+Z*.237f+Y*.347f,.043f,.037f,Wood,X,soft:false);
					Rail(o+Z*.237f,o-Z*.237f+Y*.347f,.043f,.037f,Wood,X,soft:false);
				}
			}
		}

		for (int k=0;k<=8;k++)
		{
			float a = k*Pi/8;
			var outward = new Vector3(Cos(a),Sin(a),0);
			var o = Y*h+outward*(r+.048f);
			Rail(o-Z*.37f,o+Z*.37f,.071f,.093f,Tint(Pine),outward,soft:false);
			if (far) continue;
			foreach (int s in new[] {-1,1})
			{
				var pin = o+Z*(s*.23f)+outward*.03f;
				Rod(pin,pin+outward*.04f,.022f,Brass,Finish.Brass,7);
			}
		}

		// One continuous rambling rose climbs each outer face.
		var pinks = new Color[] { new("df3658"),new("fd828e"),new("ef5264"),new("ff9873") };
		foreach (int s in new[] {-1,1})
		{
			Vector3 Vine(float t)
			{
				float a = Clamp((t-h)/r,0,Pi);
				float bounce = Sin(t*8+s)*.114f;
				var radial = new Vector3(-s*Cos(a),Sin(a),0);
				if (t>h+Pi*r) return new(s*(r+bounce),h-(t-h-Pi*r),s*.32f);
				return radial*(r+bounce)+new Vector3(0,Min(t,h),s*(.298f+.044f*Cos(t*8)));
			}

			int segments = far?16:31;
			float step = (h+Pi*r+.92f)/segments;
			for (int i=0;i<segments;i++)
			{
				Vector3 p = Vine(i*step), q = Vine((i+1)*step);
				if (!far) Rod(p,q,.021f,Green.Darkened(.28f),Finish.Leaf,4);
				for (int k=0;k<(far?2:4);k++)
				{
					var d = new Vector3((k%2==0?1:-1)*Range(.107f,.253f),Range(-.21f,.197f),Range(-.215f,.160f)*s);
					Leaf(p.Lerp(q,k*.24f),d,Range(.061f,.11f),Tint(Green,.21f),Y+Z*s);
				}
			}
			for (int i=0;i<12;i++)
			{
				float t = .46f+i*.376f+Range(-.093f,.069f);
				Vector3 bud = Vine(t), normal = new(Range(-.57f,.57f),t>h && t<h+Pi*r ? .97f : .398f,s);
				GardenRose(bud,normal,Range(.091f,.161f),pinks[(12+i+s)%4]);
			}
		}
	}
}
