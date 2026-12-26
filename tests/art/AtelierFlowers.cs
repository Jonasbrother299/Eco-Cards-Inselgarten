using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// A disk of plants grown at the golden angle keeps the centre dense.
	// Use a second sequence for silhouette-critical measurements so that a
	// change of mesh detail never moves the principal flowers.
	private const float Spiral = 2.39996323f;
	private static Vector3 Bed(int i,int n,float r=.747f) => Radial(i*Spiral)*Sqrt((i+.24f)/n)*r;
	private static float Wave(int i,float offset=0) => .5f+.5f*Sin(i*13.85f+.63f+offset);

	private void LavenderBed()
	{
		var green=new Color("53845d");
		for (int i=0;i<24;i++)
		{
			var root=Bed(i,24,.606f);
			var top=root*1.24f+Y*(.84f+.316f*Wave(i)-root.Length()*.34f);
			var axis=(top-root).Normalized();
			var r=.047f+.016f*Wave(i,1);
			var tint=new Color("7450c3").Lerp(new("ab86e9"),Wave(i,3));
			var basePoint=root*.82f-Y*.04f;
			Twig(basePoint,top-axis*.104f,.012f,.008f,green,Finish.Blade,3);
			for (int j=0;j<(far?2:6);j++)
			{
				Vector3 d=Radial(j*Spiral+i);
				var o=basePoint.Lerp(top,.052f*(j+1));
				Blade(o,d*.18f+Y*(.318f-j*.014f),.034f,d+Y,Tint(green,.19f),bow:.028f);
			}
			if (far)
			{
				Orb(top-axis*.096f,new(r,.165f,r),tint,Finish.Flower,5,3,axis:axis);
				continue;
			}
			for (int j=0;j<6;j++)
			{
				float t=j*.196f;
				var o=top-axis*(.228f*(1-t));
				float spread=r*(1-.452f*t);
				for (int k=0;k<3;k++)
				{
					var d=Radial(k*Tau/3+j*Spiral);
					Gem(o+d*spread*.606f,new(spread*.64f,.056f,spread*.64f),
						Tint(tint.Darkened(.24f).Lerp(new("d6b7fc"),t*.8f)),Finish.Flower);
				}
			}
		}
	}

	private void SunflowerBed()
	{
		var gold=new Color("ffc11b");
		for (int i=0;i<3;i++)
		{
			var foot=new Vector3(i==0?-.129f:i==1?.448f:-.505f,-.044f,i==0?-.258f:i==1?.06f:.391f);
			Vector3 look=new Vector3(i==0?.17f:i==1?.6f:-.693f,.41f,1).Normalized();
			float size=i==0?.393f:i==1?.299f:.255f;
			float h=i==0?1.688f:i==1?1.282f:.966f;
			var o=Stem(foot,Y*h+look*.105f,.034f,Herb,5);
			_pose=new(Change.Nod,o,Y.Cross(look).Normalized(),.538f+i*.079f);
			for (int k=0;k<7;k++)
			{
				var d=Perp(look).Rotated(look,k*Tau/7);
				Blade(o,(d*.76f-look*.62f)*size,size*.18f,-look,Jade,bow:.01f);
			}
			Corolla(o-look*.021f,look,16,size,size*.147f,-size*.12f,new("ee8b12"),.193f);
			Corolla(o,look,16,size*.923f,size*.151f,size*.086f,gold);
			Orb(o+look*.023f,new(size*.482f,.068f,size*.482f),new("623113"),Finish.Pollen,far?8:17,far?3:5,axis:look);
			if (far) { _pose=default; continue; }
			for (int j=0;j<70;j++)
			{
				float u=Sqrt((j+.42f)/70);
				var ring=Perp(look).Rotated(look,Spiral*j)*(.452f*size*u);
				var seed=o+ring+look*(.021f+.066f*Sqrt(1-u*u));
				Gem(seed,Vector3.One*size*.044f,Tint(u>.816f ? new("ef9a0a") : new("8d4819"),.16f),Finish.Pollen);
			}
			_pose=default;
			Rosette(foot,.394f,8,Herb);
		}
	}

	private void PoppyBed()
	{
		for (int i=0;i<16;i++)
		{
			var foot=Bed(i,16);
			var axis=(foot*1.317f+Radial(Spiral*i+2)*.154f+Y).Normalized();
			var p=Stem(foot-Y*.05f,axis*.17f+Y*(.42f+.343f*Wave(i)),.011f,Herb,far?2:5);
			var tint=new Color("ee3637").Lerp(new("ff642d"),Wave(i,2));
			float r=.109f+.071f*Wave(i,1);
			if (i%6==4)
			{
				Orb(p,new(.051f,.085f,.051f),Tint(Green),Finish.Blade,5,3,axis:axis);
				continue;
			}
			_pose=new(Change.Fold,p,axis,.676f,.491f);
			Corolla(p,axis,5,r,r*.696f,r*.595f,tint,i,notch:.064f);
			Corolla(p+axis*.012f,axis,5,r*.41f,r*.298f,.033f,new("651e2c"),i+.108f);
			_pose=default;
			var heart=p+axis*.047f;
			Orb(heart,new(.033f,.027f,.033f),new("2e2131"),Finish.Pollen,far?4:6,far?2:3);
			if (far) continue;
			for (int u=0;u<10;u++)
			{
				var pos=heart+Perp(axis).Rotated(axis,Tau*u/10)*.044f+axis*.029f;
				Twig(heart,pos,.003f,.002f,Shade,Finish.Pollen,3);
				Gem(pos,Vector3.One*.007f,GoldPollen,Finish.Pollen);
			}
			Rosette(foot,.237f,6,Herb);
		}
	}

	private void BellflowerBed()
	{
		for (int i=0;i<9;i++)
		{
			var o=Bed(i,9,.651f);
			float height=.807f+Wave(i)*.391f-o.LengthSquared()*.307f;
			Vector3 top=Stem(o-Y*.052f,Y*height+o*.26f,.015f,Jade,4);
			var tint=new Color("5162cf").Lerp(new("9974ef"),Wave(i,3));
			for (int j=0;j<3;j++)
			{
				var dir=Radial(i*1.156f+j*Spiral);
				var axis=(dir-Y*1.08f).Normalized();
				var knot=top-Y*(.205f*j);
				var p=knot+dir*.129f+Y*.018f;
				Twig(knot,p,.009f,.006f,Herb,Finish.Blade,3);
				float r=.081f+Wave(i+j)*.026f;
				var mouth=p+axis*.162f;
				Vector3 V(int k) => Perp(axis).Rotated(axis,Tau*k/5);
				_pose=new(Change.Fold,p,axis,.088f,.061f,2.41f);
				// Fluted bells with five reflexed tips and a golden style.
				for (int k=0;k<5;k++)
				{
					var u=V(k);
					var v=V(k+1);
					Vector3 a=mouth+u*r, b=mouth+v*r;
					var tip=mouth+(u+v).Normalized()*(r*1.26f)+axis*.067f;
					if (far) Polygon(new[] { p,a,b },u+v,tint,Finish.Flower);
					else
					{
						var mid=p+axis*.072f;
						var left=mid+u*r*.774f;
						var right=mid+v*r*.774f;
						Polygon(new[] { p,left,right },u+v,tint.Darkened(.17f),Finish.Flower);
						Face(left,right,b,a,u+v,Tint(tint),Finish.Flower);
					}
					Polygon(new[] {a,b,tip},u+v,tint.Lightened(.254f),Finish.Flower);
				}
				_pose=default;
				Twig(p,mouth+axis*.028f,.011f,.008f,Pearl,Finish.Pollen,3);
				Gem(mouth+axis*.028f,Vector3.One*.022f,GoldPollen,Finish.Pollen);
			}
			Rosette(o,.361f,7,Herb);
		}
	}

	private void TulipBed()
	{
		Color[] palette={new("e84467"),new("ff9874"),new("ffcd47"),new("f77188"),new("ffe2aa")};
		for (int i=0;i<11;i++)
		{
			var foot=Bed(i,11,.701f);
			var axis=(Y+foot*.345f).Normalized();
			var o=Stem(foot-Y*.068f,axis*(.54f+.181f*Wave(i)),.016f,Herb,0);
			for (int j=0;j<5;j++)
			{
				var drift=Radial(i+j*Spiral);
				Blade(foot,drift*.285f+Y*Range(.291f,.621f),.092f,Y-drift*.71f,Tint(new("45976b")),bow:.134f);
			}
			float r=.091f+.035f*Wave(i,3);
			var tint=palette[(i*3)%palette.Length];
			_pose=new(Change.Fold,o,axis,.026f,.141f,.352f/r);
			for (int ring=0;ring<(far?1:2);ring++)
			for (int j=0;j<5;j++)
			{
				Vector3 d=Perp(axis).Rotated(axis,Tau*j/5+i+ring*.623f);
				Vector3 s=axis.Cross(d);
				var m=o+d*r*(1-ring*.245f)+axis*r;
				var tip=o+d*r*(.88f-.47f*ring)+axis*r*(2.25f+ring*.132f);
				Vector3 a=m-s*r*.672f,b=m+s*r*.672f;
				var c=tint.Darkened(ring*.125f);
				Polygon(new[] {o,a,b},d,c.Darkened(.13f),Finish.Flower);
				if (far) { Polygon(new[]{a,b,tip},d,c,Finish.Flower); continue; }
				var cap=tip-axis*.051f+d*.012f;
				Face(a,b,cap+s*r*.441f,cap-s*r*.441f,d,Tint(c),Finish.Flower);
				Polygon(new[]{cap-s*r*.441f,cap+s*r*.441f,tip},d,c.Lightened(.332f),Finish.Flower);
			}
			_pose=default;
		}
	}

	private void DaisyBed()
	{
		for (int i=0;i<22;i++)
		{
			var o=Bed(i,22,.788f);
			var axis=(Y+Radial(i*1.522f)*.691f).Normalized();
			var p=Stem(o-Y*.053f,Y*(.363f+.255f*Wave(i))+o*.093f,.01f,GrassBlade,3);
			float size=.091f+.064f*Wave(i,1);
			_pose=new(Change.Fold,p,axis,.537f,.764f);
			Corolla(p,axis,far?9:14,size,size*(far?.35f:.203f),size*.113f,Pearl,i);
			_pose=default;
			Orb(p+axis*.013f,new(size*.339f,.033f,size*.339f),GoldPollen,Finish.Pollen,far?4:8,far?2:3,axis:axis);
			if (!far)
			{
				Rosette(o,.203f,5,GrassBlade);
				for (int k=0;k<8;k++)
					Gem(p+axis*.041f+Perp(axis).Rotated(axis,Tau*k/8)*.026f,Vector3.One*.011f,Tint(GoldPollen),Finish.Pollen);
			}
		}
	}
}
