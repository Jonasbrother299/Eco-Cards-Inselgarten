using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private static readonly Color GrapeSkin=new("583981"), GrapeBloom=new("9877c6"),
		VineGold=new("96b82d"), RedRose=new("d51e43"), WildRose=new("fc668a");

	private void Vineyard()
	{
		foreach (int s in new[]{-1,1})
		{
			var ex=X*(s*.703f);
			Rail(ex-Y*.035f,ex+Y*1.759f,.094f,.121f,Hazel);
			Block(ex+Y*1.677f,new(.141f,.092f,.144f),Chestnut);
			Block(ex+Y*.081f,new(.147f,.199f,.16f),Slate,Finish.Stone);
		}
		foreach (float h in new[]{.463f,.992f,1.52f})
			Rail(-X*.826f+Y*h,X*.826f+Y*h,.073f,.083f,Tint(OakGold));

		for (int k=-1;k<=1;k++)
		{
			var x=X*(k*.494f);
			var from=x-Y*.024f;
			for (int j=0;j<7;j++)
			{
				Vector3 p=x+Y*(.22f*(j+1))+Radial(j*1.45f+k)*.099f;
				Twig(from,p,.054f-j*.004f,.054f-j*.004f,Beam,Finish.Trunk,far?4:6);
				if (j>=2)
				{
					float s=(j+k)%2==0?1:-1;
					var branch=p+X*(s*.21f)+Y*.132f;
					Twig(p,branch,.021f,.017f,Green,Finish.Trunk,far?3:5);
					// Palmate leaves fold around each of the horizontal rails.
					var outwards=(Z*s+Y*.436f).Normalized();
					GrapeLeaf(branch,outwards,Range(.165f,.253f));
					GrapeLeaf(p,-Z*s+Y*.476f,Range(.173f,.229f));
					if (!far)
					{
						GrapeLeaf(p,Radial(j*Spiral)+Y*.26f,.164f);
						Vector3 curl=branch;
						for (int i=1;i<=9;i++)
						{
							float t=i/9f;
							var tip=branch+Y*(.214f*t)+(X*Sin(t*Tau)+Z*(1-Cos(t*Tau)))*.051f;
							Twig(curl,tip,.008f,.006f,VineGold,Finish.Leaves,3);
							curl=tip;
						}
					}
				}
				from=p;
			}
			foreach (int s in new[]{-1,1})
			for (int i=0;i<2;i++)
			{
				var stem=x+Y*(.991f+i*.489f)+X*(s*(i==0?.102f:-.114f));
				var at=stem+Z*(s*.277f)-Y*.043f;
				Twig(stem,at,.019f,.013f,Green,Finish.Leaves,far?3:5);
				if (far)
				{
					Orb(at-Y*.107f,new(.149f,.168f,.144f),GrapeSkin,Finish.Fruit,5,3,.179f);
					Gem(at-Y*.235f,new(.109f,.166f,.104f),GrapeBloom,Finish.Fruit);
					continue;
				}
				for (int n=0;n<16;n++)
				{
					float t=n/15f;
					var direction=Radial(n*Spiral+k);
					var o=at+direction*(.094f*(1-t*t))-Y*(.031f+.287f*t);
					var c=GrapeSkin.Lerp(GrapeBloom,Wave(n+i,k)*.789f).Darkened(.107f*t);
					Orb(o,new Vector3(1,1.079f,1)*Range(.059f,.073f),c,Finish.Fruit,7,3);
				}
			}
		}
	}

	private void GrapeLeaf(Vector3 p,Vector3 normal,float size)
	{
		normal=normal.Normalized();
		var side=Perp(normal);
		var ray=normal.Cross(side);
		var shade=Tint(Green.Lerp(VineGold,Range(.08f,.896f)),.092f);
		if (far)
		{
			Blade(p,ray*size*1.39f,size*.765f,normal,shade,Finish.Leaves,.08f);
			return;
		}
		var hinge=p+normal*.037f;
		for (int i=-2;i<=2;i++)
		{
			var tip=ray.Rotated(normal,i*.798f);
			Blade(hinge,tip*(size*(1-.178f*Abs(i))),size*.343f,normal,shade,Finish.Leaves,.042f);
		}
		Twig(p,hinge,.016f,.01f,GrassBlade,Finish.Leaves,4);
	}

	private void RaisedBed()
	{
		// Three courses of planks, pegged corner posts and a broad top rail.
		var soil=new Color("553322");
		Block(Y*.319f,new(1.46f,.574f,1.016f),soil,Finish.Dark);
		foreach (int s in new[]{-1,1})
		{
			var ex=X*(s*.762f);
			var ez=Z*(s*.54f);
			for (int j=0;j<3;j++)
			{
				var h=Y*(j*.192f+.132f);
				Rail(h+ez-X*.81f,h+ez+X*.81f,.183f,.078f,OiledPlank(j+s));
				Rail(h+ex-Z*.561f,h+ex+Z*.561f,.186f,.084f,OiledPlank(j-s),X);
			}
			Block(ez+Y*.609f,new(1.672f,.061f,.142f),OakGold);
			Block(ex+Y*.609f,new(.148f,.063f,.938f),Honey);
			foreach (int k in new[]{-1,1})
			{
				var foot=ez+ex*k;
				Rail(foot-Y*.053f,foot+Y*.671f,.151f,.146f,Beam);
				if (far) continue;
				Block(foot+Y*.569f,new(.164f,.048f,.161f),Brass,Finish.Brass);
				foreach (float v in new[]{.161f,.44f})
					Rod(foot+Y*v+Z*(s*.062f),foot+Y*v+Z*(s*.094f),.027f,Iron,Finish.Iron,7);
			}
		}

		// Sorrel, chives, radish and curled salad leaves in contrasting rows.
		for (int i=0;i<4;i++)
		for (int j=-1;j<=1;j++)
		{
			var root=new Vector3((i-1.5f)*.359f,.603f,j*.301f);
			if (i==0)
			{
				Rosette(root,.311f,far?8:17,Tint(Jade),Finish.Blade);
				Rosette(root+Y*.061f,.266f,far?7:13,VineGold,Finish.Crop);
				Orb(root+Y*.141f,new(.13f,.106f,.113f),SpringLeaf,Finish.Crop,far?5:9,far?3:4,.137f);
			}
			else if (i==1)
			{
				for (int k=0;k<(far?8:17);k++)
				{
					var d=Radial(k*Spiral+j);
					Blade(root+d*.042f,d*Range(.086f,.177f)+Y*Range(.218f,.419f),
						.031f,d+Y*.16f,Tint(Herb,.18f));
				}
				for (int k=0;k<3;k++)
				{
					var flower=root+Radial(k*2.094f+j)*.126f+Y*Range(.412f,.593f);
					Twig(root,flower,.013f,.009f,Green,Finish.Blade,far?3:5);
					Orb(flower,Vector3.One*.071f,Tint(Wisteria),Finish.Flower,far?5:7,far?2:4,.176f);
					if (far) continue;
					for (int n=0;n<11;n++)
					{
						var p=flower+Radial(n*Spiral)*.055f+Y*(.013f*n-.048f);
						Gem(p,Vector3.One*.027f,Tint(Lilac,.128f),Finish.Flower);
					}
				}
			}
			else if (i==2)
			{
				Orb(root+Y*.048f,new(.095f,.127f,.101f),Tint(BerryRed),Finish.Crop,far?6:9,far?3:5,.038f);
				Rosette(root+Y*.147f,.213f,far?6:12,SpringLeaf);
				Rosette(root+Y*.142f,.183f,far?5:9,Herb);
			}
			else
			{
				for (int k=0;k<(far?3:5);k++)
				{
					var stem=root+Radial(k*Spiral+j)*.121f+Y*Range(.174f,.347f);
					Twig(root,stem,.014f,.009f,Herb,Finish.Blade,far?3:5);
					Rosette(stem,.176f,far?4:8,Tint(Jade,.164f));
					Blade(stem,Y*.132f+Radial(k*Spiral)*.058f,.044f,Z,Tint(Herb),Finish.Crop,.021f);
				}
			}
		}
	}

	private void Rosebush()
	{
		var deepLeaf=new Color("28683c");
		for (int i=0;i<13;i++)
		{
			float radius=i==0?0: i<=5?.389f:.638f;
			var direction=Radial(i*Spiral);
			var top=direction*radius+Y*(1.16f+.166f*Wave(i)-radius*.837f);
			var start=direction*.193f-Y*.062f;
			var joint=top*.761f;
			Twig(start,joint,.039f,.024f,Jade,Finish.Blade,far?4:6);
			Twig(joint,top,.026f,.017f,Green,Finish.Blade,far?3:6);
			Orb(joint-Y*.123f,new(.233f,.226f,.219f),Tint(deepLeaf,.14f),Finish.Blade,far?5:7,far?3:4,.194f);
			Rosette(joint-Y*.074f,.397f,far?8:13,Tint(Herb,.142f));
			if (!far)
			{
				Rosette(joint-Y*.237f,.431f,12,Tint(deepLeaf,.148f));
				// Face the lower leaves outwards, not all towards the sky.
				for (int k=0;k<8;k++)
				{
					var d=Radial(i+k*Pi*.25f);
					var p=joint-Y*.091f+d*.141f;
					Blade(p,d*.166f-Y*Range(.086f,.314f),.085f,d+Y*.453f,
						Tint(Jade.Lerp(Herb,Wave(k+i)),.109f),bow:.061f);
				}
				var twig=joint+Radial(i*1.95f)*.242f+Y*.213f;
				Twig(joint,twig,.017f,.012f,Herb);
				Orb(twig+Y*.049f,new(.061f,.09f,.061f),Tint(RedRose),Finish.Flower,7,4,.09f);
				Rosette(twig,.099f,6,Green);
			}
			// A convex cup of overlapping outer petals around a tightly
			// rolled heart. Alternate the direction of each whorl.
			var axis=(Y+direction*radius*1.301f).Normalized();
			var paint=RedRose.Lerp(WildRose,.178f+Wave(i)*.685f);
			float r=.198f+.054f*Wave(i,3);
			Corolla(top,axis,7,r,.11f,.049f,paint.Lightened(.161f),i);
			Corolla(top,axis,6,r*.798f,.102f,.116f,paint,i+.79f);
			Corolla(top+axis*.041f,axis,5,r*.517f,.077f,.121f,paint.Darkened(.194f),i);
			Orb(top+axis*.089f,new(.074f,.082f,.074f),RedRose,Finish.Flower,far?5:8,far?3:5,.21f,axis);
			Corolla(top+axis*.138f,axis,4,.072f,.051f,.042f,WildRose,i+1);
			if (!far)
				for (int j=0;j<5;j++)
				{
					var p=top+axis*.175f+Perp(axis).Rotated(axis,j*Tau/5)*.032f;
					Gem(p,Vector3.One*.016f,PeachGold,Finish.Pollen);
				}
		}
	}
}
