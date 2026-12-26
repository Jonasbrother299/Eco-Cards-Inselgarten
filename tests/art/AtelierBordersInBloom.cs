using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// A one-sided raceme. The bells become smaller and turn up towards
	// the growing tip. Each one can nod around its own stalk in a shower.
	private void Foxgloves()
	{
		for (int i=0;i<StemCount(4);i++)
		{
			var root=_half ? Root(i,4,.514f) : i switch { 0=>new Vector3(-.109f,0,-.377f), 1=>new(.396f,0,-.007f),
				2=>new(-.463f,0,.231f), _=>new(.081f,0,.438f) };
			var height=i switch { 0=>1.688f, 1=>1.419f, 2=>1.243f, _=>.998f };
			var dir=Radial(i*Spiral+.82f);
			var color=new Color("a32169").Lerp(new("ef6d91"),Wave(i)*.78f);
			var tip=root+Y*height+dir*.14f;
			var node=root.Lerp(tip,.382f)-dir*.049f;
			var foot=root-Y*.047f;
			Pivot(foot,.756f);
			Twig(foot,node,.024f,.02f,Herb,Finish.Blade,far?3:6);
			Twig(node,tip,.02f,.009f,GrassBlade,Finish.Blade,far?3:5);
			for (int k=0;k<(far?6:11);k++)
			{
				Vector3 d=Radial(k*Spiral+.461f*i);
				var bud=foot.Lerp(node,(k+.25f)/11);
				var size=.514f-.029f*k;
				Blade(bud,(d+(.628f-.075f*k)*Y)*size,.229f*size,Y,
					Jade.Lerp(new Color("91b343"),.056f*k),bow:size*.327f);
			}
			int bells=far?6:9;
			for (int j=0;j<bells;j++)
			{
				float t=(float)j/bells;
				var a=node.Lerp(tip,t*.92f);
				var front=Radial(Pi*.5f+(i==2?.471f:i==1?-.61f:.191f)+Sin(j*2.39f+.277f)*1.321f);
				var end=a+front*.086f+Y*.037f;
				var axis=(front+Y*(-.426f+.528f*t)).Normalized();
				var size=.295f-.132f*t;
				var tint=color.Lerp(new("ffadb5"),t*.861f);
				if (!far)
				{
					Twig(a,end,.009f,.014f,GrassBlade,Finish.Blade,4);
					Blade(a,front*.115f+Y*.083f,.028f,Y,Green,bow:.019f);
				}
				else end=a;
				_pose=new(Change.Nod,end,Y.Cross(front),.296f+.113f*t);
				FoxgloveBell(end,axis,size,tint);
				_pose=default;
			}
			for (int j=0;j<(far?2:6);j++)
			{
				var d=Radial(j*Spiral);
				var p=tip-Y*(j*.041f)+d*(.023f+j*.008f);
				var tint=j==0?SpringLeaf:new Color("ffc5a4").Lerp(color,j*.13f);
				if (far) Gem(p,new(.039f,.069f,.039f),tint,Finish.Flower);
				else
				{
					Twig(tip-Y*(j*.045f),p,.008f,.01f,GrassBlade);
					Orb(p,new(.042f,.069f,.042f),tint,Finish.Flower,6,3,axis:Y+d*.605f);
				}
			}
			Rosette(root,.493f,far?4:9,Herb);
		}
	}

	private void FoxgloveBell(Vector3 basePoint,Vector3 axis,float scale,Color color)
	{
		var side=Y.Cross(axis).Normalized();
		var up=axis.Cross(side);
		int n=far?6:12;
		Vector3 Rim(int i,int level)
		{
			float a=Tau*i/n;
			float h=Cos(a);
			float drop=Pow(Max(0,-h),3);
			var profile=level switch
			{
				0=>new Vector3(.38f,.208f,.217f),
				1=>new(.69f,.248f,.32f),
				2=>new(.841f,.22f,.307f),
				_=>new(.863f+.178f*drop+.049f*Cos(4*a),.27f,.358f+.076f*drop)
			};
			return basePoint+scale*(up*(h*profile.Z-.026f*level)+side*(Sin(a)*profile.Y)+axis*profile.X);
		}
		for (int k=0;k<n;k++)
		{
			var outward=up*Cos(Tau*(k+.5f)/n)+side*Sin(Tau*(k+.5f)/n);
			var a=Rim(k,far?1:0);
			var b=Rim(k+1,far?1:0);
			var c=Rim(k,3);
			var d=Rim(k+1,3);
			Polygon(new[]{basePoint,a,b},outward-axis,color.Darkened(.22f),Finish.Flower);
			if (far)
			{
				Face(a,b,d,c,outward,color.Lightened(.236f),Finish.Flower);
				continue;
			}
			var l=Rim(k,1);
			var r=Rim(k+1,1);
			var u=Rim(k,2);
			var v=Rim(k+1,2);
			Face(a,b,r,l,outward,color,Finish.Flower);
			Face(l,r,v,u,outward,color.Lightened(.225f),Finish.Flower);
			Face(u,v,d,c,outward+axis,color.Lightened(.534f),Finish.Flower);
			if (outward.Y>0) continue;
			// Pale tongue flecked with two irregular rows of purple spots.
			var light=Pearl.Lerp(CherryBlush,.319f);
			var inward=-outward*.008f;
			Face(l+inward,r+inward,d+inward,c+inward,-outward,light,Finish.Pollen);
			for (int j=0;j<2;j++)
			{
				var t=.218f+j*.42f+Range(-.066f,.094f);
				var p=l.Lerp(r,.497f).Lerp(c.Lerp(d,.5f),t)-outward*.011f;
				var radius=Range(.014f,.039f)*scale;
				var step=outward.Cross(axis)*radius;
				Face(p-step,p+axis*radius,p+step,p-axis*radius,-outward,new("8f2763"),Finish.Pollen);
			}
		}
		if (far) Polygon(new[]{Rim(2,3),Rim(4,3),Rim(3,1)},up,Pearl,Finish.Pollen);
		else Orb(basePoint+axis*scale*.41f,new(.041f,.029f,.041f),new("652452"),Finish.Pollen,5,3,axis:axis);
	}

	private void Peonies()
	{
		for (int i=0;i<StemCount(7);i++)
		{
			var foot=Root(i,7,.578f);
			Pivot(foot,.598f);
			var d=Radial(Spiral*i);
			var axis=(Y+d*.704f+Z*.302f).Normalized();
			var lean=d*.124f+Y*(.807f+.269f*Wave(i)-foot.Length()*.43f);
			var o=Stem(foot-Y*.045f,lean,.017f,Herb,3);
			// Divided peony leaves form the dark green cushion under the flowers.
			for (int j=0;j<(far?2:5);j++)
			{
				var p=foot+lean*(.14f+j*.113f);
				var shoot=Radial(j*Spiral+i);
				var joint=p+shoot*.136f+Y*.133f;
				var tone=Jade.Lerp(new Color("8aac42"),Wave(i,j)*.652f);
				if (far) Blade(p,joint-p+shoot*.23f,.135f,Y,tone);
				else
				{
					Twig(p,joint,.008f,.005f,Jade,Finish.Blade,3);
					for (int k=-1;k<=1;k++)
					{
						var ray=shoot.Rotated(Y,k*.952f);
						Blade(joint,ray*(k==0?.245f:.176f)+Y*Range(-.042f,.086f),.078f,Y,Tint(tone));
					}
				}
			}
			float size=i==0?.282f:.201f+.061f*Wave(i,2.1f);
			var tint=new Color("c81d4f").Lerp(new("fd9992"),Wave(i,.083f));
			if (i>=5)
			{
				Orb(o,new(.078f,.087f,.078f),tint,Finish.Flower,far?5:10,far?3:5,.032f,axis);
				Corolla(o-axis*.046f,axis,5,.101f,.049f,.077f,Herb,0,Finish.Blade);
				continue;
			}
			Peony(o,axis,size,tint);
		}
	}

	private void Peony(Vector3 o,Vector3 axis,float r,Color color)
	{
		_pose=new(Change.Fold,o,axis,.552f,.438f,1.205f);
		for (int layer=0;layer<(far?3:4);layer++)
		{
			int count=8-layer;
			float reach=(1.017f-.214f*layer)*r;
			float height=r*(.196f+layer*.179f);
			float width=(.471f-.085f*layer)*r;
			for (int k=0;k<count;k++)
			{
				var dir=Perp(axis).Rotated(axis,Tau*k/count+layer*Spiral);
				var rim=axis.Cross(dir);
				var p=o+dir*reach+axis*(height*Range(.84f,1.26f));
				var left=p+rim*width-dir*(reach*.282f)+axis*(.153f*height);
				var right=p-rim*width-dir*(reach*.277f)-axis*(.077f*height);
				var tint=Tint(color.Lerp(new("ffbfc4"),layer*.144f),.109f);
				var face=axis*reach-dir*height;
				if (far)
				{
					Face(o,left,p,right,face,tint,Finish.Flower);
					continue;
				}
				var l=o+dir*(reach*.542f)+rim*(width*.747f)+axis*(.141f*height);
				var u=o+dir*(reach*.444f)-rim*(width*.688f)+axis*(.166f*height);
				var centre=o+dir*(reach*.892f)+axis*(height*.543f-r*.098f);
				Face(o,l,centre,u,face,tint.Darkened(.203f),Finish.Flower);
				Polygon(new[]{l,left,centre},face,tint,Finish.Flower);
				Polygon(new[]{u,right,centre},face,tint.Darkened(.079f),Finish.Flower);
				var a=p.Lerp(left,.471f)+dir*(r*.077f)+axis*(r*.035f);
				var b=p.Lerp(right,.394f)+dir*(r*.089f)-axis*(r*.047f);
				Face(centre,left,a,p,face,tint.Lightened(.084f),Finish.Flower);
				Face(centre,p,b,right,face,tint.Lightened(.152f),Finish.Flower);
			}
		}
		_pose=default;
		var heart=o+axis*r*.464f;
		Orb(heart,Vector3.One*r*.169f,new("e87915"),Finish.Pollen,far?5:9,far?2:4,axis:axis);
		if (far) return;
		for (int k=0;k<23;k++)
		{
			var d=Perp(axis).Rotated(axis,Spiral*k);
			var tip=heart+(axis*Range(.184f,.327f)+d*Range(.063f,.207f))*r;
			Twig(heart,tip,.002f,.003f,new("ffaf20"),Finish.Pollen,3);
			Gem(tip,new(.009f,.013f,.009f),new("fff195"),Finish.Pollen);
		}
	}
}
