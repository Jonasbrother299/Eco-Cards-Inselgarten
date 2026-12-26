using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// A field fills one hex. A handful of extra blades overlap the
	// boundary but no opaque soil tile interrupts the meadow underneath.
	private void Wheat()
	{
		for (int k=0;k<StemCount(57);k++)
		{
			var ground=Root(k,57,1.017f)-Y*.04f;
			Pivot(ground,.977f);
			var direction=Radial(k*Spiral+.73f);
			var lean=direction*.054f+X*(.079f*Wave(k,2));
			var end=ground+lean+Y*(.798f+.339f*Wave(k,.96f));
			var stem=new Color("a5812f").Lerp(new("edbf46"),Wave(k,1.78f));
			var leaf=new Color("789140").Lerp(new("d2b03a"),Wave(k,2.77f));
			var grain=new Color("b46a18").Lerp(new("f4b735"),Wave(k,1.04f));
			if (!far)
				Twig(ground,end,.014f,.01f,stem,Finish.Culm,3);
			else for (int j=0;j<2;j++)
			{
				var side=Radial(j*Pi*.5f)*.018f;
				Face(ground-side,end-side,end+side,ground+side,side.Cross(Y),stem,Finish.Culm);
			}
			for (int n=0;n<(far?2:4);n++)
			{
				var d=Radial(k*Spiral+n*2.636f);
				var start=ground.Lerp(end,.089f+.186f*n);
				float lift=.14f+.126f*Wave(k,n);
				var tip=start+d*.197f+Y*lift;
				var side=d.Cross(Y)*(far?.063f:.037f);
				var mid=start.Lerp(tip,.487f)+Y*.132f;
				Face(start,mid-side,tip,mid+side,Y-d,leaf,Finish.Culm);
			}

			var axis=(Y+lean*2.4f+X*.137f).Normalized();
			float length=.219f+.082f*Wave(k,4);
			var last=end+axis*length;
			if (far)
			{
				for (int i=0;i<2;i++)
				{
					var side=Perp(axis).Rotated(axis,i*Pi*.5f)*.059f;
					var a=end+axis*length*.34f;
					var b=end+axis*length*.767f;
					var face=side.Cross(axis);
					Polygon(new[]{end,a-side,a+side},face,grain.Darkened(.13f),Finish.Grain);
					Face(a-side,a+side,b+side*.669f,b-side*.669f,face,grain,Finish.Grain);
					Polygon(new[]{b-side*.669f,b+side*.669f,last+axis*.066f},face,grain.Lightened(.216f),Finish.Grain);
				}
				continue;
			}
			Twig(end,last,.013f,.004f,grain,Finish.Grain,3);
			var right=Perp(axis).Rotated(axis,k*Spiral);
			for (int i=0;i<13;i++)
			{
				var d=right.Rotated(axis,Pi*i+.656f*i);
				var root=end.Lerp(last,.876f*i/13);
				float width=.026f-.007f*(i/13f);
				var belly=root+axis*.037f+d*(width*.821f);
				var peak=belly+d*.014f+axis*.051f;
				var edge=axis.Cross(d)*width;
				var rib=belly+d*width;
				Color color=grain.Lightened(.167f*(i/13f));
				Face(root,belly-edge,rib,belly+edge,d,color.Darkened(.128f),Finish.Grain);
				Face(peak,belly+edge,rib,belly-edge,d,color.Lightened(.166f),Finish.Grain);
				if (i%2==0)
					Polygon(new[]{rib,belly+edge*.49f,peak+axis*.072f+d*.012f},d,
						PeachGold.Lerp(Pearl,.24f),Finish.Grain);
			}
		}
	}

	private void Carrots()
	{
		var soil=new Color("78402b");
		for (int row=_half?0:-1;row<=(_half?0:1);row++)
		{
			var centre=Z*(_half?.387f:.487f*row);
			Pivot(Vector3.Zero,0);
			int length=row==0 ? 5 : 4;
			float span=length*.184f;
			// Three furrows with rounded ends and a ragged surface.
			Orb(centre,new(span,.154f,.301f),Tint(soil),Finish.Stone,far?12:19,far?4:6,.048f);
			if (!far)
				for (int i=0;i<27;i++)
				{
					float t=Range(-.896f,.896f);
					float f=Range(-.661f,.661f);
					var p=centre+X*(t*span)+Z*(f*.282f)+Y*(.138f*Sqrt(Max(0,1-t*t-f*f)));
					Gem(p,new(.076f,.048f,.061f),Tint(soil,.223f),Finish.Stone);
				}
			for (int n=0;n<length;n++)
			{
				var p=centre+X*((n-.5f*(length-1))*.343f)+Z*(.092f*Sin(n*9.478f+row));
				var up=(Y+Radial(n*Spiral+row)*.244f).Normalized();
				float nx=p.X/span, nz=(p.Z-centre.Z)/.301f;
				float ground=.154f*Sqrt(Max(0,1-nx*nx-nz*nz));
				var top=p+Y*(ground+.092f+.019f*Wave(n,row));
				var root=top-up*.233f;
				Pivot(Vector3.Zero,0);
				Color tint=new Color("e94913").Lerp(new("ff9917"),.716f*Wave(n,2.691f*row));
				_pose=new(Change.Ripen,top,Y,.361f);
				var shoulder=top-up*.068f;
				Twig(root,shoulder,.022f,.118f,tint,Finish.Crop,far?5:9);
				Orb(shoulder,new(.116f,.086f,.116f),tint,Finish.Crop,far?6:9,far?3:4,axis:up);
				if (!far) for (int j=0;j<3;j++)
				{
					var d=Radial(j*Spiral+n);
					var across=up.Cross(d)*.05f;
					var at=shoulder+d*.118f;
					Polygon(new[]{at+across,at-across,at-up*.014f},d,tint.Darkened(.31f),Finish.Crop);
				}
				_pose=default;
				Pivot(top,.833f);

				for (int j=0;j<(far?5:8);j++)
				{
					var d=Radial(j*Spiral+row+n);
					var lengthwise=up*(.298f+.209f*Wave(n+j))+.163f*d;
					var color=Herb.Lerp(SpringLeaf,Wave(n+j,row)*.713f);
					var tip=top+lengthwise;
					if (far)
					{
						Blade(top,lengthwise,.093f,Y,color,bow:.032f);
						continue;
					}
					Twig(top,tip,.01f,.004f,Jade,Finish.Blade,3);
					for (int i=0;i<5;i++)
					{
						var stem=top.Lerp(tip,.314f+i*.155f);
						var outward=i==4?d:d.Rotated(Y,i%2==0?-1.27f:1.27f);
						Blade(stem,(outward+up)*(.101f-i*.01f),.032f,Y,Tint(color),bow:.017f,simple:true);
					}
				}
			}
		}
	}

	// Opposed pairs of serrated leaves, with the next pair at right
	// angles, and a short lilac spike rising from the last pair.
	private void Mint()
	{
		for (int i=0;i<StemCount(14);i++)
		{
			var foot=Root(i,14,.693f)-Y*.027f;
			Pivot(foot,.742f);
			var top=foot*1.12f+Y*(.565f+.292f*Wave(i)-.192f*foot.Length());
			var axis=(top-foot).Normalized();
			var green=new Color("247b55").Lerp(new("8fc741"),Wave(i)*.596f);
			Twig(foot,top,.013f,.008f,green,Finish.Blade,far?3:5);
			for (int n=0;n<5;n++)
			for (int sign=-1;sign<=1;sign+=2)
			{
				var dir=Radial(i*Spiral+n*Pi*.5f)*sign;
				var p=foot.Lerp(top,.116f+.203f*n);
				float r=(.283f-.016f*n)*(.93f+.165f*Wave(i+n,sign));
				var end=p+dir*r+Y*(.092f+.076f*Sin(i+n));
				Color leaf=Tint(green.Lightened(.034f*n),.114f);
				if (far)
				{
					Blade(p,end-p,r*.371f,Y,leaf,bow:.083f);
					continue;
				}
				for (int k=-1;k<=1;k+=2)
				{
					var side=dir.Cross(Y)*(r*k);
					var vein=p.Lerp(end,.459f)+Y*.074f;
					var edge=p;
					for (int j=1;j<=7;j++)
					{
						float t=j/8f;
						float swell=Sin(Pi*t);
						var point=p.Lerp(end,t)+side*(swell*(j%2==0?.267f:.39f))+Y*(swell*.058f);
						Polygon(new[]{vein,edge,point},Y,j%2==0?leaf:leaf.Darkened(.117f),Finish.Blade);
						edge=point;
					}
					Polygon(new[]{vein,edge,end},Y,leaf,Finish.Blade);
					Polygon(new[]{vein,p,end+side*.021f},Y,leaf.Lightened(.161f),Finish.Blade);
				}
			}
			if (i%3==2) continue;
			var blush=new Color("9b70b8").Lerp(new("dabdf1"),Wave(i,3));
			for (int k=0;k<(far?3:5);k++)
			{
				var o=top+axis*(k*(far?.064f:.031f));
				float spread=.063f-.006f*k;
				if (far) Gem(o,new(spread,.059f,spread),blush,Finish.Flower);
				else
				{
					Corolla(o,axis,6,spread,.022f,.036f,Tint(blush),k*.49f);
					Gem(o+axis*.019f,new(.018f,.035f,.018f),Pearl,Finish.Pollen);
				}
			}
		}
	}
}
