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

	private bool _half;
	private int StemCount(int count) => _half ? (count+1)/2 : count;

	// Replant the stems over a half disc, facing +Z. This keeps whole
	// roots, leaves and opening petals at both detail levels. A second
	// half in the same hex faces -Z. Neither mesh covers the other.
	private Vector3 Root(int i,int n,float radius=.747f)
	{
		if (!_half) return Bed(i,n,radius);
		int count=StemCount(n);
		if (count==2) return (i==0 ? new Vector3(-.649f,0,.625f) : new Vector3(.66f,0,.744f))*radius;
		if (count==4)
		{
			var pos=i switch
			{
				0=>new Vector3(-.231f,0,.348f), 1=>new(.625f,0,.353f),
				2=>new(-.836f,0,.636f), _=>new(.079f,0,1.023f)
			};
			return pos*radius;
		}
		float radial=Sqrt((i+.764f)/count);
		float angle=(i*.618034f+.219f)%1*Pi;
		return new Vector3(Cos(angle)*radial,0,.128f+Sin(angle)*radial*.874f)*radius;
	}

	private void LavenderBed()
	{
		var green=new Color("53845d");
		for (int i=0;i<StemCount(24);i++)
		{
			var root=Root(i,24,.606f);
			var top=root*1.24f+Y*(.84f+.316f*Wave(i)-root.Length()*.34f);
			var axis=(top-root).Normalized();
			var r=.047f+.016f*Wave(i,1);
			var tint=new Color("7450c3").Lerp(new("ab86e9"),Wave(i,3));
			var basePoint=root*.82f-Y*.04f;
			Pivot(basePoint,.796f);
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
		for (int i=0;i<StemCount(3);i++)
		{
			var foot=_half ? new Vector3(i==0?-.307f:.374f,-.044f,i==0?.291f:.504f)
				: new Vector3(i==0?-.129f:i==1?.448f:-.505f,-.044f,i==0?-.258f:i==1?.06f:.391f);
			Pivot(foot,.771f);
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
		for (int i=0;i<StemCount(16);i++)
		{
			var foot=Root(i,16);
			Pivot(foot,.862f);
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
		for (int i=0;i<StemCount(9);i++)
		{
			var o=Root(i,9,.651f);
			Pivot(o,.79f);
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
				// Five flutes. Neighbours share the rim between their curled tips.
				for (int k=0;k<5;k++)
				{
					var u=V(k);
					var v=V(k+1);
					var d=(u+v).Normalized();
					var tip=mouth+d*(r*1.35f)+axis*(.061f+.009f*Wave(k,i));
					Vector3 a=mouth+u*r, b=mouth+v*r;
					if (far)
					{
						Polygon(new[] { p,a,b },d,tint,Finish.Flower);
						Polygon(new[] {a,b,tip},d,tint.Lightened(.254f),Finish.Flower);
						continue;
					}
					var throat=p+axis*.063f;
					var belly=p+axis*.123f;
					var lip=mouth+d*r*1.109f+axis*.035f;
					foreach (var radial in new[] {u,v})
					{
						var mid=(radial+d).Normalized();
						var left=throat+radial*r*.662f;
						var centre=throat+d*r*.746f;
						var right=belly+radial*r*.839f;
						var high=belly+d*r*.948f;
						var edge=mouth+radial*r;
						var seam=edge.Lerp(tip,.586f)+mid*.003f+axis*.011f;
						Polygon(new[] {p,left,centre},mid,tint.Darkened(.22f),Finish.Flower);
						Face(left,centre,high,right,mid,Tint(tint,.094f),Finish.Flower);
						Face(right,high,lip,edge,mid,tint.Lightened(.131f),Finish.Flower);
						Polygon(new[] {edge,lip,seam},mid,tint.Lightened(.249f),Finish.Flower);
						Polygon(new[] {seam,lip,tip},mid,tint.Lightened(.417f),Finish.Flower);
					}
				}
				_pose=default;
				if (far)
				{
					var style=mouth+axis*.028f;
					var wing=Perp(axis)*.025f;
					Face(style+wing,style+axis*.023f,style-wing,style-axis*.081f,
						axis.Cross(wing),GoldPollen,Finish.Pollen);
					continue;
				}
				Twig(p,mouth+axis*.028f,.011f,.008f,Pearl,Finish.Pollen,3);
				Gem(mouth+axis*.028f,Vector3.One*.022f,GoldPollen,Finish.Pollen);
			}
			Rosette(o,.361f,7,Herb);
		}
	}

	private void TulipBed()
	{
		Color[] palette={new("e84467"),new("ff9874"),new("ffcd47"),new("f77188"),new("ffe2aa")};
		for (int i=0;i<StemCount(11);i++)
		{
			var foot=Root(i,11,.701f);
			Pivot(foot,.709f);
			var axis=(Y+foot*.345f).Normalized();
			var o=Stem(foot-Y*.068f,axis*(.54f+.181f*Wave(i)),.016f,Herb,0);
			for (int j=0;j<5;j++)
			{
				var drift=Radial(i+j*Spiral);
				Blade(foot,drift*.285f+Y*Range(.291f,.621f),.092f,Y-drift*.71f,Tint(new("45976b")),bow:.134f);
			}
			float r=.091f+.035f*Wave(i,3);
			var tint=palette[(i*3)%palette.Length];
			// Three outer and three inner tepals, with their seams staggered.
			// The cup curves in both directions. Keep a small, rounded mouth
			// in the closed pose so the edges do not collapse into one spike.
			_pose=new(Change.Fold,o,axis,.032f,.07f,.218f/r);
			for (int ring=0;ring<(far?1:2);ring++)
			for (int j=0;j<3;j++)
			{
				Vector3 d=Perp(axis).Rotated(axis,Tau*j/3+i+ring*Pi/3);
				float lift=2.213f+ring*.086f+.143f*Wave(i+j,ring);
				int divisions=far?2:4;
				var c=tint.Darkened(ring*.125f).Lerp(new Color("ffd8b1"),.161f*Wave(i-j,ring));
				Vector3 At(int t,int s)
				{
					float v=2f*s/divisions-1f;
					float width=t==3?1.06f:t==4?.871f:1.215f;
					float height=t switch {1=>.215f,2=>.489f,3=>.798f,_=>1f-.176f*v*v};
					float radius=t switch {1=>.745f,2=>1.009f,3=>.955f,_=>1.09f-.24f*Abs(v)};
					radius*=1-(.207f+.129f*height)*ring;
					if (t==4) radius+=.079f*Wave(i+j,ring);
					var ray=d.Rotated(axis,width*v+height*.139f);
					return o+(axis*(height*lift)+ray*(radius+.048f*v))*r;
				}
				for (int k=0;k<divisions;k++)
				{
					var light=c.Lightened(.056f*(1-(k%2)));
					var normal=d.Rotated(axis,(k+.5f)*2.34f/divisions-1.17f);
					Vector3 a=At(far?2:1,k),b=At(far?2:1,k+1);
					Polygon(new[]{o,a,b},normal,light.Darkened(.252f),Finish.Flower);
					for (int t=far?4:2;t<=4;t++)
					{
						Vector3 end=At(t,k),side=At(t,k+1);
						Color shade=t==2?light.Darkened(.114f):t==3?light:light.Lightened(.201f);
						Face(a,b,side,end,normal,shade,Finish.Flower);
						a=end;
						b=side;
					}
				}
			}
			_pose=default;
			if (far) continue;
			var pistil=o+axis*r*1.697f;
			Twig(o,pistil,.014f,.01f,SpringLeaf,Finish.Pollen,4);
			Gem(pistil,Vector3.One*.024f,GoldPollen,Finish.Pollen);
			for (int k=0;k<6;k++)
			{
				var end=o+(Perp(axis).Rotated(axis,Tau*k/6)*.395f+axis*1.497f)*r;
				Twig(o+axis*r*.313f,end,.005f,.004f,PeachGold,Finish.Pollen,3);
				Gem(end,new(.011f,.023f,.011f),Shade,Finish.Pollen);
			}
		}
	}

	private void DaisyBed()
	{
		for (int i=0;i<StemCount(22);i++)
		{
			var o=Root(i,22,.788f);
			Pivot(o,.92f);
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
