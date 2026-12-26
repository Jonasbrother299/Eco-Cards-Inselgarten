using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private void Hydrangea()
	{
		for (int i=0;i<StemCount(7);i++)
		{
			var basePos=Root(i,7,.581f);
			Pivot(basePos*.618f,.317f);
			var crown=basePos+Y*(1.105f-basePos.Length()*.65f+.093f*Wave(i));
			float size=.326f+.058f*Wave(i,2.4f);
			var tint=new Color("7c9cea").Lerp(new("bf83ce"),Wave(i));
			Twig(basePos*.618f-Y*.053f,crown,.041f,.018f,Jade,Finish.Blade,4);
			Orb(crown,new Vector3(size,size*.814f,size)*.856f,tint.Darkened(.236f),Finish.Flower,
				far?7:10,far?3:6,.104f);
			for (int j=0;j<(far?10:43);j++)
			{
				float t=j/(far?10f:43f);
				var axis=(Radial(j*Spiral)*Sin(t*2.013f)+Y*Cos(t*2.013f)).Normalized();
				var bud=crown+axis*new Vector3(size,size*.81f,size)*.84f;
				var tone=Tint(tint.Lightened(.204f*(1-t)),.235f);
				if (far)
				{
					Gem(bud,Vector3.One*.119f,tone,Finish.Flower);
					continue;
				}
				// Four rounded sepals around a minute contrasting heart.
				for (int k=0;k<4;k++)
				{
					var d=Perp(axis).Rotated(axis,j+k*Pi*.5f);
					var w=axis.Cross(d)*.046f;
					var p=bud+d*.068f+axis*.028f;
					Polygon(new[] {bud,p-w,p+d*.035f,p+w},axis,Tint(tone),Finish.Flower);
				}
				Gem(bud+axis*.019f,Vector3.One*.018f,Pearl,Finish.Pollen);
			}
			for (int j=0;j<(far?8:16);j++)
			{
				var d=Radial(j*Spiral+i);
				var start=basePos.Lerp(crown,.062f+j*.521f/(far?8:16));
				Blade(start,d*.415f+Y*.151f,.175f,Y+d*.23f,Tint(new("367552"),.17f),bow:.116f);
			}
		}
	}

	private void Lupins()
	{
		Color[] palette={new("8258cd"),new("ed649c"),new("7f8afc"),new("ffb7bf")};
		for (int i=0;i<StemCount(8);i++)
		{
			var p=Root(i,8,.694f);
			Pivot(p,.793f);
			var axis=(Y+p*.21f).Normalized();
			var tip=p+axis*(1.024f+.388f*Wave(i));
			Twig(p-Y*.057f,tip,.021f,.005f,Herb,Finish.Blade,4);
			int tiers=far?6:11;
			for (int j=0;j<tiers;j++)
			{
				float t=j/(float)tiers;
				var o=tip-axis*(.554f*(1-t));
				float spread=.117f*(1-.64f*t);
				var tint=palette[i%4].Lerp(Pearl,.733f*t*t);
				if (far)
				{
					Orb(o,new(spread,.109f,spread),tint,Finish.Flower,5,2,axis:axis);
					continue;
				}
				for (int k=0;k<6;k++)
				{
					var d=Perp(axis).Rotated(axis,k*Tau/6+j*Spiral);
					var edge=o+d*spread+axis*.028f;
					Gem(edge-d*.019f,new(spread*.485f,.048f,spread*.482f),Tint(tint),Finish.Flower);
					Blade(o+d*.028f,(d+axis)*spread*.619f,spread*.37f,axis,tint.Lightened(.276f),
						Finish.Flower,.024f,true);
				}
			}
			for (int j=0;j<(far?4:8);j++)
			{
				var n=Radial(j*Spiral+i);
				var s=p+axis*(j*.037f+.081f);
				var center=s+n*.208f+Y*.106f;
				Twig(s,center,.008f,.006f,Jade,Finish.Blade,3);
				for (int k=0;k<7;k++)
					Blade(center,Radial(Tau*k/7)*.208f+Y*.046f,.036f,Y,Tint(Herb),bow:.046f,simple:true);
			}
		}
	}

	private void Ferns()
	{
		var leafColor=new Color("3c8b46");
		for (int i=0;i<StemCount(4);i++)
		{
			var p=Root(i,4,.421f);
			Pivot(p,.691f);
			for (int j=0;j<7;j++)
			{
				var ray=Radial(j*Tau/7+i);
				float rise=.328f+Wave(i*7+j)*.422f;
				float reach=.448f+.316f*Wave(i*7+j,1);
				var side=ray.Cross(Y);
				Vector3 Arch(float t) => p+ray*reach*t+Y*(Sin(t*2.832f)*rise+.107f*t);
				int rings=far?6:11;
				for (int k=0;k<rings;k++)
				{
					float t=k/(float)rings;
					var o=Arch(t);
					var b=Arch(t+1f/rings);
					var tint=leafColor.Lerp(SpringLeaf,t*.754f);
					if (far)
					{
						if (k==0) Twig(p,b,.024f,.018f,Jade,Finish.Blade,3);
						else
						{
							float breadth=.137f*Sin(t*Pi);
							Face(o-side*breadth,o+side*breadth,b+side*breadth*.79f,b-side*breadth*.79f,
								Y+ray,Tint(tint,.151f),Finish.Blade);
						}
						continue;
					}
					Twig(o,b,.014f*(1-t)+.003f,.012f*(1-t)+.002f,tint,Finish.Blade,3);
					if (k==0) continue;
					foreach (int s in new[]{-1,1})
					{
						var beam=(b-o)*.836f+side*(s*.158f*Sin(t*Pi))+Y*.032f;
						Blade(o,beam,.036f,ray*.34f+Y,Tint(tint),bow:.026f);
					}
				}
				Blade(Arch(1),ray*.131f-Y*.058f,.042f,Y,SpringLeaf,bow:.012f);
			}
			if (far) continue;
			var curl=p+Y*.739f;
			Twig(p,curl,.019f,.015f,Herb);
			for (int k=0;k<22;k++)
			{
				Vector3 Tip(int n)
				{
					float a=n*.409f;
					return curl+X*.137f+(Y*Sin(a)-X*Cos(a))*(.137f-.0053f*n);
				}
				Twig(Tip(k),Tip(k+1),.014f,.014f,SpringLeaf);
			}
		}
	}
}
