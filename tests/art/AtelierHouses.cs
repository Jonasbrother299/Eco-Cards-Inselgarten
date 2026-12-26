using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private void Pavilion()
	{
		// Floor and open sides. The cross braces leave a clear promenade
		// through the centre even at full walking height.
		for (int i=-4;i<=4;i++)
		{
			float z=i*.187f;
			var o=Z*z+Y*.037f;
			Rail(o-X*.872f,o+X*.872f,.18f,.092f,Tint(OakGold,.122f),Y,soft:false);
		}
		foreach (int s in new[]{-1,1})
		{
			var ex=X*s*GardenFootpath.PostX;
			var ez=Z*s*GardenFootpath.PostZ;
			Rail(ex+Y*2.114f-Z*.881f,ex+Y*2.114f+Z*.881f,.156f,.149f,Hazel,X);
			Rail(ez+Y*2.132f-X*.89f,ez+Y*2.132f+X*.89f,.139f,.158f,Hazel);
			foreach (int j in new[]{-1,1})
			{
				Vector3 p=ex+ez*j;
				// s*j is the side on the second axis.
				Rock(p+Y*.153f,new(.304f,.35f,.304f),Slate);
				Rail(p+Y*.227f,p+Y*2.248f,.151f,.151f,Chestnut);
				Block(p+Y*.325f,new(.19f,.113f,.19f),Brass,Finish.Brass);
				Block(p+Y*2.007f,new(.221f,.182f,.221f),OakGold);
				Rail(p+Y*1.711f,p+Y*2.133f-X*s*.413f,.117f,.105f,Hazel);
				Rail(p+Y*1.711f,p+Y*2.133f-Z*s*j*.413f,.117f,.105f,Hazel,X);
				if (!far)
				{
					Ivy(p+Y*.21f,p+Y*1.921f,.114f,16);
					var l=new Vector3(.89f*s,0,.837f*s*j);
					Rod(l+Y*2.358f,l+Y*2.026f,.018f,Iron,Finish.Iron,5);
					Orb(l+Y*1.979f,new(.107f,.14f,.107f),PeachGold,Finish.Bulb,9,4,.083f);
					foreach (float h in new[]{1.845f,2.079f})
						Rod(l+Y*h,l+Y*(h+.034f),.078f,Brass,Finish.Brass,8);
				}
			}
		}

		// Four hipped slopes with an open, panelled underside. The ridges
		// rise towards the eaves and catch a thin copper edge.
		int bands=far?3:6;
		for (int side=0;side<4;side++)
		{
			var d=Radial(side*Pi/2);
			var along=d.Cross(Y);
			Vector3 Roof(float t,float x,float offset=0)
			{
				float span=1.008f-.908f*t;
				float height=2.215f+.889f*t*t+.123f*x*x*span;
				return (d+along*x)*span+Y*(height+offset);
			}
			for (int band=0;band<bands;band++)
			{
				int slices=far?4:12-band;
				float t=band/(float)bands;
				float u=(band+1f)/bands;
				for (int k=0;k<slices;k++)
				{
					float x=k*2f/slices-1;
					float y=(k+1f)*2/slices-1;
					var a=Roof(t,x,.034f);
					var b=Roof(t,y,.034f);
					var c=Roof(u,y);
					var e=Roof(u,x);
					var colour=Spruce.Lerp(Patina,.33f+.08f*band);
					Face(a,b,c,e,Y,Tint(colour,.167f),Finish.Tile);
					Face(a,b,b-Y*.042f,a-Y*.042f,d,Spruce,Finish.Tile);
					if (far) continue;
					Face(a-Y*.111f,b-Y*.111f,c-Y*.09f,e-Y*.09f,-Y,Tint(Chestnut),Finish.Oak);
					if (band==0) Rail(a-Y*.042f,b-Y*.042f,.098f,.062f,OakGold,d);
					if (k%3==0) Rail(a-Y*.117f,e-Y*.136f,.061f,.063f,Hazel,along,soft:false);
				}
				Rail(Roof(t,-1,.049f),Roof(u,-1,.049f),.081f,.077f,Brass,along,Finish.Brass);
			}
		}
		Rod(Y*3.052f,Y*3.163f,.195f,Chestnut,Finish.Oak,far?6:14);
		Orb(Y*3.192f,new(.136f,.139f,.136f),Brass,Finish.Brass,far?6:10,far?3:6);
		Gem(Y*3.323f,new(.079f,.235f,.079f),Pine,Finish.Brass);
	}

	private void Glasshouse()
	{
		var pane=new Color("7fd0bf");
		var frame=new Color("3c6b5b");
		var sill=new Color("aa582f");
		const float w=.762f, h=1.323f, z=.726f, ridge=1.994f;
		for (int s=-1;s<=1;s+=2)
		{
			var front=Z*z*s;
			var side=X*s*w;
			Block(front+Y*.123f,new(1.619f,.348f,.089f),sill,Finish.Tile);
			Block(side+Y*.122f,new(.093f,.345f,1.52f),sill,Finish.Tile);
			Rail(side-Z*(z+.111f)+Y*h,side+Z*(z+.111f)+Y*h,.119f,.131f,OakGold,X);
			Rail(front-X*w+Y*h,front+X*w+Y*h,.095f,.089f,frame);
			Rail(front+side*1.09f+Y*(h-.066f),front+Y*ridge,.101f,.116f,frame);
			Polygon(new[]{front-side+Y*h,front+side+Y*h,front+Y*ridge},front,pane,Finish.Pane);
			foreach (float t in new[]{-.433f,.433f})
			{
				var o=front+side*t;
				Rail(o+Y*h,o+Y*1.71f,.055f,.089f,frame,soft:false);
			}
			for (int j=0;j<4;j++)
			{
				var p=front+X*(w*(j*.5f-1));
				var q=side+Z*(z*(j*.5f-1));
				var c=Tint(pane,.141f);
				if (j!=2 || s<0)
					Rail(p+Y*.105f,p+Y*h,.071f,.105f,frame,soft:false);
				Rail(q+Y*.146f,q+Y*h,.065f,.104f,frame,X,soft:false);
				Block(p+X*w*.25f+Y*.797f,new(w*.5f,1.026f,.034f),c,Finish.Pane);
				Block(q+Z*z*.25f+Y*.798f,new(.034f,1.042f,z*.5f),c,Finish.Pane);
				var r=q+Y*h;
				var apex=r-side+Y*(ridge-h);
				Rail(r,apex,.063f,.082f,frame,kind:Finish.Oak,soft:false);
				Face(r,r+Z*z*.5f,apex+Z*z*.5f,apex,Y,Tint(pane,.165f),Finish.Pane);
			}
			Rail(front-X*w+Y*.849f,front+X*w+Y*.849f,.052f,.103f,frame);
			Rail(side-Z*z+Y*.849f,side+Z*z+Y*.849f,.055f,.106f,frame,X);
			var jamb=Z*(z+.04f)+X*.314f*s;
			Rail(jamb,jamb+Y*1.335f,.075f,.096f,Hazel);
			if (far) continue;
			Ivy(side+front,Y*1.41f+front+side,.067f,13);
			var box=side*1.106f;
			Block(box+Y*.663f,new(.213f,.187f,1.014f),Chestnut);
			Block(box+Y*.76f,new(.268f,.038f,1.105f),OakGold);
			for (int j=0;j<5;j++)
			{
				var o=box+Y*.773f+Z*(j*.203f-.417f);
				Rosette(o,.232f,6,Green,Finish.Leaf);
				Corolla(o+Y*.127f+X*s*.06f,Y+side,7,.096f,.041f,.062f,j%2==0?Window:Petals,0,Finish.Petal);
			}
			for (int j=0;j<6;j++)
			{
				var seam=X*(.243f*j-.646f)+Y*.223f;
				Block(seam+front,new(.228f,.114f,.101f),Tint(sill,.224f),Finish.Tile);
			}
		}
		Block(new(0,.553f,z+.066f),new(.561f,1.126f,.085f),Spruce);
		Block(new(0,.916f,z+.129f),new(.426f,.43f,.018f),pane,Finish.Pane);
		Block(new(0,.921f,z+.156f),new(.027f,.425f,.028f),OakGold);
		Block(new(0,.918f,z+.155f),new(.428f,.031f,.029f),OakGold);
		Block(new(0,1.165f,z+.078f),new(.606f,.094f,.095f),Hazel);
		Orb(new(.187f,.566f,z+.168f),Vector3.One*.051f,Brass,Finish.Brass,far?4:8,3);
		Rail(new(0,ridge,-.896f),new(0,ridge,.896f),.135f,.131f,Copper,X,Finish.Brass);
		if (far) return;
		for (int i=-3;i<=3;i++)
			Gem(new(0,ridge+.088f,.211f*i),new(.046f,.132f,.102f),Brass,Finish.Brass);
		Rosette(new(.584f,0,.769f),.434f,9,Herb,Finish.Leaf);
		Rosette(new(-.716f,0,.817f),.448f,8,Green,Finish.Leaf);
	}
}
