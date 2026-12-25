using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private const float Half = 2.4f, Length = 4.3f, Eaves = 3.02f, Ridge = 5.41f;

	private void House()
	{
		Foundation();
		Block(new(0,1.81f,-Length/2),new(2*Half,2.51f,Length),Cream,Finish.Plaster);
		foreach (int s in new[] {-1,1})
		{
			float z = s > 0 ? 0 : -Length;
			Polygon(new Vector3[] { new(-Half,Eaves,z),new(Half,Eaves,z),new(0,Ridge,z) },
				Z*s,Cream,Finish.Plaster);
			Gable(z,s);
			SideWall(s);
		}
		Door();
		WindowBox(0,4.087f,.845f,.73f,false);
		foreach (int i in new[] {-1,1}) WindowBox(i*1.51f,1.818f,.82f,.91f,true);
		Annex();
		Roof();
		Chimney();
		if (!far) FlowersAndIvy();
	}

	private void Foundation()
	{
		Block(new(0,.135f,-2.131f),new(4.94f,1.05f,4.49f),Dark,Finish.Stone);
		if (!far)
		{
			for (int j=0;j<3;j++)
			{
				int count = j%2==0 ? 9 : 8;
				float w = 4.98f/count;
				for (int i=0;i<count;i++)
				{
					float x = (i+.5f)*w-2.49f;
					Rock(new(x,j*.267f,.1f),new(w,.294f,Range(.229f,.349f)),Tint(Cool,.241f));
					if (i>=count-1) continue;
					foreach (int side in new[] { -1,1 })
						Rock(new(side*2.424f,.267f*j,-4.3f*(i+.5f)/(count-1)),
							new(.27f,.291f,4.45f/(count-1)),Tint(Cool,.18f));
				}
			}
		}
		for (int j=0;j<3;j++)
		{
			float h = .217f+j*.14f;
			float z = 1.126f-j*.356f;
			Block(new(0,h/2,z),new(1.59f,h,.46f),Dark,Finish.Stone);
			Rock(new(-.319f,h,z),new(1.07f,.152f,.484f),new("c6b8a1"));
			Rock(new(.548f,h,z),new(.7f,.152f,.484f),new("afab98"));
		}
	}

	private void Gable(float z,int s)
	{
		float d = z+.045f*s;
		void Bar(float x,float y,float a,float b,float w,Color? tint=null,float layer=0) =>
			Rail(new(x,y,d+s*layer),new(a,b,d+s*layer),w,.136f,tint ?? Tint(Beam));
		Bar(-2.532f,.718f,2.532f,.718f,.167f,Deep,.014f);
		Bar(-2.562f,2.69f,2.562f,2.69f,.173f,Beam,.023f);
		Bar(-2.61f,3.027f,2.61f,3.027f,.18f,Deep,.017f);
		Bar(-1.791f,3.765f,1.791f,3.765f,.137f);
		Bar(-.926f,4.53f,.926f,4.53f,.123f);
		Bar(0,4.58f,0,Ridge,.13f);
		if (s<0) Bar(0,.78f,0,4.53f,.15f);
		for (int side=-1;side<=1;side+=2)
		{
			Bar(2.36f*side,.628f,2.36f*side,3.06f,.175f,Beam,.027f);
			Bar(.735f*side,.722f,.735f*side,2.675f,.141f);
			Bar(2.361f*side,2.063f,1.867f*side,2.63f,.107f);
			Bar(2.374f*side,.736f,1.89f*side,1.248f,.103f);
			Bar(.466f*side,3.08f,.466f*side,4.486f,.13f);
			Bar(.511f*side,3.093f,1.101f*side,3.74f,.103f);
			Bar(1.695f*side,3.07f,1.31f*side,3.71f,.108f);
			Bar(2.877f*side,2.579f,0,5.509f,.19f,Deep,.129f);
			if (far || s<0) continue;
			foreach (float y in new[] { .73f,2.681f,3.031f,3.743f })
			{
				var pt = new Vector3((y<3.6f ? 2.364f : .471f)*side,y,z+.125f);
				Rod(pt,pt+Z*.046f,.028f,Iron,Finish.Iron,7);
			}
		}
	}

	private void SideWall(int sign)
	{
		float x = (Half+.02f)*sign;
		foreach (float y in new[] { .719f,2.69f,2.99f })
			Rail(new(x,y,-4.431f),new(x,y,.12f),.149f,.153f,Beam,X);
		foreach (float z in new[] { -1.249f,-2.923f })
		{
			Rail(new(x,.687f,z),new(x,Eaves,z),.16f,.144f,Beam,X);
			Rail(new(x,2.177f,z),new(x,2.69f,z+.521f),.127f,.108f,Wood,X);
		}
		if (sign > 0) return;
		foreach (float z in new[] { -.621f,-2.1f,-3.589f })
		{
			Block(new(x,1.8f,z),new(.172f,1.054f,.869f),Deep);
			Block(new(x-.09f,1.8f,z),new(.028f,.849f,.669f),Window,Finish.Glass);
			Block(new(x-.107f,1.8f,z),new(.035f,.885f,.065f),Beam);
			Block(new(x-.109f,1.8f,z),new(.044f,.058f,.726f),Beam);
		}
	}

	private void WindowBox(float x,float y,float w,float h,bool planter)
	{
		var p = new Vector3(x,y,.127f);
		Block(p,new(w+.151f,h+.159f,.067f),Deep);
		Block(p+Z*.042f,new(w-.045f,h-.047f,.035f),Window,Finish.Glass);
		float dz = p.Z+.098f;
		Rail(new(x,y-h*.51f,dz),new(x,y+h*.51f,dz),.058f,.05f,Wood);
		Rail(new(x-w*.5f,y,dz),new(x+w*.5f,y,dz),.06f,.058f,Beam);
		foreach (int sign in new[] {-1,1})
		{
			float edge=x+sign*(w*.5f+.026f);
			Rail(new(edge,y-h*.58f,dz),new(edge,y+h*.53f,dz),.105f,.141f,Tint(Beam));
			if (!planter || far) continue;
			float sx = edge+.195f*sign;
			for (int i=-1;i<=1;i++)
				Block(new(sx+i*.091f,y,dz-.11f),new(.088f,h*.969f,.074f),Tint(new("587763")));
			foreach (int j in new[] {-1,1})
				Block(new(sx,y+.272f*j,dz-.078f),new(.279f,.079f,.066f),new("39584e"));
		}
		float top = y+h*.5f+.081f;
		float sill = y-h*.5f-.064f;
		Rail(new(x-w*.671f,top,dz),new(x+w*.66f,top,dz),.125f,.204f,Beam);
		Rail(new(x-w*.661f,sill,dz),new(x+w*.67f,sill,dz),.11f,.312f,Honey);
		if (!planter) return;
		Block(new(x,sill-.093f,.376f),new(w+.251f,.232f,.324f),Wood);
		Block(new(x,sill+.022f,.382f),new(w+.203f,.057f,.279f),Shade);
		for (int i=-1;i<=1;i+=2)
		{
			Rail(new(x-.58f,sill+.108f*i-.088f,.545f),new(x+.58f,sill+.108f*i-.088f,.545f),.051f,.044f,Honey);
			Block(new(x+.37f*i,sill-.137f,.56f),new(.045f,.288f,.026f),Iron,Finish.Iron);
		}
		if (far) Block(new(x,sill+.086f,.396f),new(1.29f,.19f,.29f),Green,Finish.Leaf);
	}

	private void Door()
	{
		var centre = new Vector3(0,1.977f,.148f);
		Block(new(0,1.266f,.105f),new(1.291f,1.489f,.14f),Shade);
		// Closed arched door with individually cut boards.
		for (int i=0;i<9;i++)
		{
			float x = (i-4)*.123f;
			float h = centre.Y+Sqrt(.564f*.564f-x*x)-.533f;
			Rail(new(x,.53f,.187f),new(x,h+.53f,.187f),.122f,.095f,Tint(Wood));
		}
		foreach (int side in new[] { -1,1 })
			Rail(new(.609f*side,.506f,.224f),new(.609f*side,1.987f,.224f),.141f,.196f,Deep);
		Hoop(centre+Z*.086f,.684f,.157f,.187f,Beam,steps:far ? 8 : 19,from:0,to:Pi);
		Hoop(centre+Z*.152f,.585f,.069f,.065f,Honey,steps:far ? 8 : 19,from:0,to:Pi);
		foreach (float y in new[] { .802f,1.935f })
		{
			Rail(new(-.613f,y,.281f),new(.042f,y,.281f),.087f,.039f,Iron,kind:Finish.Iron);
			if (far) continue;
			for (int i=0;i<3;i++)
				Rod(new(-.473f+i*.21f,y,.301f),new(-.473f+i*.21f,y,.323f),.022f,Brass,Finish.Brass,7);
			Rod(new(-.538f,y-.08f,.302f),new(-.538f,y+.08f,.302f),.047f,Iron,Finish.Iron);
		}
		Rod(new(.374f,1.366f,.231f),new(.374f,1.366f,.322f),.092f,Iron,Finish.Iron);
		Hoop(new(.374f,1.292f,.346f),.098f,.024f,.043f,Brass,Finish.Brass,far ? 8 : 16);
	}
}
