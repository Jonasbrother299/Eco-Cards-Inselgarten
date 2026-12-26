using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// Two ranks of overlapping tepals around an open, pleated trumpet.
	// Keep the flowers, stem tips and leaf arches in the same positions
	// at both distances. The evening pose pivots on the bent pedicel.
	private void Daffodils()
	{
		for (int i=0;i<StemCount(9);i++)
		{
			var foot=Root(i,9,.717f)-Y*.04f;
			Pivot(foot,.711f);
			var face=(Radial(Spiral*i)*.84f+Z*.714f+Y*(.34f+.52f*Wave(i))).Normalized();
			var d=new Vector3(face.X,0,face.Z).Normalized();
			var bend=foot+Radial(Spiral*i+.75f)*.104f+Y*(.648f+.288f*Wave(i,1));
			var o=bend+d*.143f-Y*.037f;
			var radius=.156f+.064f*Wave(i,3);
			var sage=new Color("538f52");
			Twig(foot,bend,.019f,.012f,sage,Finish.Blade,far?3:6);
			Twig(bend,o,.013f,.02f,GrassBlade,Finish.Blade,far?3:5);
			for (int k=0;k<(far?3:6);k++)
			{
				var dir=Radial(i+k*Spiral);
				var mid=foot+Y*(.298f+.14f*Wave(i+k))+.096f*dir;
				var top=mid+dir*(.12f+.182f*Wave(k,i))+Y*(.139f+.147f*Wave(i*k));
				var edge=dir.Cross(Y)*.033f;
				var color=sage.Lerp(new("add548"),.53f*Wave(i+k));
				Face(foot-edge*.55f,mid-edge,mid+edge,foot+edge*.55f,dir,color.Darkened(.16f),Finish.Blade);
				Polygon(new[]{mid-edge,mid+edge,top},Y-dir,color,Finish.Blade);
			}
			if (!far)
			{
				Blade(bend-Y*.068f,-d*.14f+Y*.154f,.038f,-d,new("a98b4a"),bow:.016f);
				Orb(o-face*.023f,new(.031f,.048f,.031f),Herb,Finish.Blade,6,3,axis:face);
			}
			_pose=new(Change.Nod,o,Y.Cross(d),.392f+.184f*Wave(i));
			var petal=i%3==0?new Color("ffffdf"):new Color("ffdd34");
			for (int k=0;k<6;k++)
			{
				var ray=Perp(face).Rotated(face,k*Pi/3+.23f*i);
				var side=face.Cross(ray)*radius;
				var u=ray*radius;
				var up=face*radius;
				var p=o+(k%2==0?-.078f:.015f)*up;
				var end=p+u+up*(k%2==0?-.087f:.19f);
				Vector3 left=p+u*.591f-side*.349f, right=p+u*.604f+side*.349f;
				var color=Tint(petal,.093f);
				if (far) Face(p,left,end,right,face,color,Finish.Flower);
				else
				{
					var mid=p+u*.614f+up*.103f;
					for (int sign=-1;sign<=1;sign+=2)
					{
						var edge=sign<0?left:right;
						var a=p+u*.31f+side*(sign*.224f)+up*.082f;
						var b=end*.72f+edge*.28f+side*(sign*.112f);
						Polygon(new[]{p,a,mid},face,color.Darkened(.153f),Finish.Flower);
						Polygon(new[]{mid,a,edge},face,color,Finish.Flower);
						Polygon(new[]{mid,edge,b},face,color.Lightened(.082f),Finish.Flower);
						Polygon(new[]{mid,b,end},face,color.Lightened(.144f),Finish.Flower);
					}
				}
			}
			int ribs=far?7:20;
			Vector3 Cup(int n,int j)
			{
				var a=n*Tau/ribs;
				var axis=Perp(face).Rotated(face,a);
				float w=j==0?.149f:j==1?.323f:.447f;
				float h=j==0?.01f:j==1?.48f:.626f+.051f*Sin(a*5);
				return o+(axis*(w*(n%2==0?1:.916f))+face*h)*radius;
			}
			for (int j=0;j<ribs;j++)
			{
				var a=Cup(j,0);
				var b=Cup(j+1,0);
				var c=Cup(j+1,2);
				var e=Cup(j,2);
				var radial=Perp(face).Rotated(face,(j+.5f)*Tau/ribs);
				var shade=j%2==0 ? new Color("ff7e08") : new("f0660a");
				if (far) Face(a,b,c,e,radial,shade,Finish.Pollen);
				else
				{
					var u=Cup(j,1);
					var v=Cup(j+1,1);
					Face(a,b,v,u,radial,shade,Finish.Pollen);
					Face(u,v,c,e,radial+face,new("ffac13"),Finish.Pollen);
					Polygon(new[]{e,c,(e+c)*.5f+(radial*.062f+face*.032f)*radius},face,GoldPollen,Finish.Pollen);
				}
			}
			if (far) Gem(o+face*radius*.301f,Vector3.One*.051f,GoldPollen,Finish.Pollen);
			else for (int j=0;j<6;j++)
			{
				var anther=o+face*(radius*(j%2==0?.448f:.543f))+Perp(face).Rotated(face,j*Pi/3)*.016f;
				Twig(o,anther,.003f,.002f,Pearl,Finish.Pollen,3);
				Gem(anther,Vector3.One*.009f,new("ffef45"),Finish.Pollen);
			}
			_pose=default;
		}
	}

	// Cornflowers have a ring of flaring, split rays and a dark pin
	// cushion of much smaller upright florets.
	private void Cornflowers()
	{
		for (int i=0;i<StemCount(15);i++)
		{
			var root=Root(i,15,.738f);
			Pivot(root,.876f);
			var direction=Radial(Spiral*i);
			var axis=(direction*.671f+Z*.227f+Y).Normalized();
			var green=new Color("588b61");
			float size=.119f+.048f*Wave(i,2.4f);
			var o=Stem(root-Y*.053f,direction*.091f+Y*(.733f+.414f*Wave(i)-root.Length()*.21f),
				.011f,green,far?2:4);
			var blue=new Color("3c55df").Lerp(new("619efe"),Wave(i,1.63f));
			if (!far)
			{
				Rosette(root,.242f,6,green);
				Orb(o-axis*.029f,new(.038f,.064f,.038f),Jade,Finish.Blade,6,3,axis:axis);
			}
			_pose=new(Change.Fold,o,axis,.647f,.531f);
			var violet=new Color("3b2267");
			for (int j=0;j<10;j++)
			{
				var d=Perp(axis).Rotated(axis,j*Tau/10+i);
				var u=d*size;
				var v=axis.Cross(d)*size;
				var w=axis*size;
				var top=o+u+w*(.219f+.169f*Wave(i+j));
				var colour=Tint(blue);
				var lip=top-u*.21f;
				var left=lip-v*.264f;
				var right=lip+v*.264f;
				if (far) Polygon(new[]{o,left+.167f*u,right+.167f*u},axis,colour,Finish.Flower);
				else
				{
					var l=o+u*.476f-v*.073f+w*.089f;
					var r=o+u*.476f+v*.073f+w*.089f;
					Polygon(new[]{o,l,r},axis,colour.Darkened(.369f),Finish.Flower);
					var ridge=lip+w*.129f;
					Polygon(new[]{l,r,ridge},axis,colour.Darkened(.174f),Finish.Flower);
					Polygon(new[]{left,l,ridge},axis,colour,Finish.Flower);
					Polygon(new[]{right,r,ridge},axis,colour,Finish.Flower);
					var light=colour.Lightened(.184f);
					Polygon(new[]{left,ridge,top-v*.24f+w*.077f},axis,light,Finish.Flower);
					Polygon(new[]{right,ridge,top+v*.24f+w*.077f},axis,light,Finish.Flower);
					Polygon(new[]{left.Lerp(ridge,.58f),right.Lerp(ridge,.58f),top+u*.129f+w*.184f},
						axis,colour.Lightened(.296f),Finish.Flower);
					var pin=o+w*(.41f+.11f*Wave(j+i))+.191f*u;
					Blade(o,pin-o,.009f,d,violet,Finish.Pollen,.001f,true);
					Gem(pin,Vector3.One*.006f,new("cabff5"),Finish.Pollen);
				}
			}
			_pose=default;
			Orb(o+axis*.021f,new(.045f,.031f,.045f),violet,Finish.Pollen,far?4:7,far?2:3,axis:axis);
		}
	}
}
