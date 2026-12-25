using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private void Leaf(Vector3 origin, Vector3 axis,float width,Color color, Vector3 face, Finish kind=Finish.Leaf)
	{
		var v = axis.Normalized();
		var side = face.Cross(v).Normalized()*width;
		var mid = origin+axis*.332f;
		var tip = origin+axis;
		var ridge = mid+v.Cross(side)*.384f;
		foreach (int s in new[] {-1,1})
		{
			var p = mid+side*s;
			var n = mid+side*s*.715f+axis*.277f;
			var shade = s==1 ? color : color.Darkened(.095f);
			Polygon(new[] {origin,p,ridge},face,shade,kind);
			Polygon(new[] {ridge,p,n},face,color,kind);
			Polygon(new[] {ridge,n,tip},face,shade,kind);
		}
	}

	private void Blossom(Vector3 o,float r,Color color)
	{
		float start = Range(0,Pi);
		for (int j=0;j<5;j++)
		{
			var d = X.Rotated(Z,start+j*Tau/5);
			Leaf(o,(d+Z*Range(.18f,.51f))*r,r*.429f,color,Z,Finish.Bloom);
		}
		Rod(o,o+Z*(r*.37f),.29f*r,GoldPollen,Finish.Bloom,6);
	}

	private static readonly Color GoldPollen = new("ffc244");

	private void FlowersAndIvy()
	{
		var shades = new Color[] { new("ef4e59"),new("fd9369"),new("fff8b6"),new("ee6686") };
		foreach (int sign in new[] { -1,1 })
		{
			for (int i=0;i<29;i++)
			{
				var o = new Vector3(sign*1.52f+Range(-.492f,.492f),1.348f,Range(.339f,.521f));
				var axis = new Vector3(Range(-.176f,.176f),Range(-.11f,.316f),Range(.1f,.326f));
				Leaf(o,axis,Range(.052f,.129f),Tint(Green,.187f),Z+Y);
			}
			for (int i=0;i<16;i++)
			{
				var stem = new Vector3(sign*1.52f+(i%8-3.5f)*.138f,1.336f,.468f);
				var o = stem+new Vector3(Range(-.05f,.05f),Range(.163f,.293f)-i/8*.167f,Range(.119f,.235f));
				Rod(stem,o,.014f,Green,Finish.Leaf,4);
				Blossom(o,Range(.063f,.114f),Tint(shades[i%4]));
			}
			for (int i=0;i<12;i++)
			{
				var o = new Vector3(sign*Range(1.02f,2.4f),.154f,Range(.277f,.704f));
				float h = Range(.195f,.639f);
				Color bright = Tint(shades[(3*i)%4],.156f);
				Rod(o,o+Y*h,.011f,Green,Finish.Leaf,4);
				Leaf(o+Y*.099f,new(.101f*sign,h*.49f,.107f),.06f,Tint(Green),Z);
				Leaf(o+Y*.114f,new(-.095f*sign,h*.49f,.087f),.068f,Tint(Green),Z);
				Blossom(o+Y*h,Range(.064f,.14f),bright);
			}
		}

		// Climbing vine across the beam and two hanging runners.
		void Ivy(Vector3 p,Vector3 step,int n)
		{
			for (int i=0;i<n;i++)
			{
				var q = p+step+new Vector3(Range(-.036f,.039f),Range(-.032f,.037f),Range(-.016f,.016f));
				Rod(p,q,.021f,new("534928"),Finish.Oak,5);
				for (int k=0;k<2;k++)
				{
					float a = Range(-.6f,.63f)+(k==0 ? .9f : -.9f);
					Vector3 axis = step.Normalized().Rotated(Z,a)*Range(.114f,.253f)+Z*.084f;
					Color c = new Color("608832").Lerp(new Color("b6bb43"),Range(0,1));
					Leaf(p,axis,Range(.045f,.112f),c,Z);
				}
				if (i%6==4) Blossom(p+Z*.098f,.061f,new Color("fff7b1"));
				p = q;
			}
		}
		Ivy(new(-2.31f,.176f,.215f),new(.003f,.119f,0),21);
		Ivy(new(-2.391f,2.528f,.324f),new(.103f,.014f,0),31);
		Ivy(new(-1.813f,2.701f,.288f),new(.038f,-.085f,0),5);
		Ivy(new(.774f,2.944f,.29f),new(.006f,-.095f,0),12);
		Ivy(new(4.109f,2.095f,1.841f),new(.004f,-.083f,0),16);
		Ivy(new(.866f,2.993f,.244f),new(.108f,.018f,0),9);

		// Patches of young moss on individual clay shingles.
		foreach (int side in new[] {-1,1})
		{
			for (int j=0;j<6;j++)
			{
				float x = Range(1.232f,2.619f);
				var patch = new Vector3(side*x,5.691f-1.015f*x, Range(-4.1f,.38f));
				for (int k=0;k<12;k++)
				{
					var blade = new Vector3(side,-1.015f,0);
					var o = patch+blade*Range(-.129f,.126f)+Z*Range(-.292f,.297f);
					Leaf(o,blade*Range(.046f,.178f)+Z*Range(-.081f,.091f),Range(.046f,.105f),
						Tint(new Color("919337"),.209f),Y+X*side);
				}
			}
		}
	}
}
