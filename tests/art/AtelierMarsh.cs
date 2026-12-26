using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// Negative part numbers distinguish these rooted flowers from the
	// earlier water lilies which ride on a leaf on the pond's surface.
	private void IrisBed()
	{
		Basin(.838f,true);
		int shoots=6;
		for (int i=0;i<shoots;i++)
		{
			_part=-4-i;
			Vector3 root=Radial(i*Spiral)*(.126f+.482f*Wave(i,1))+Y*.052f;
			Color light=new("8cbe74"), dark=new("287069");
			Vector3 fan=Radial(.76f+i*Spiral);
			float height=.705f+.437f*Wave(i,2)-.295f*root.Z;
			for (int j=0;j<(far?5:10);j++)
			{
				float u=2*(j+.5f)/(far?5:10)-1;
				var v=fan.Rotated(Y,Range(-.4f,.4f));
				Blade(root+v*(u*.069f),v*(u*.36f)+Y*height*Range(.66f,.975f)*(1-u*u*.42f),
					Range(.031f,.053f),v.Cross(Y),dark.Lerp(light,Wave(i,j)),Finish.Blade,.013f);
			}
			var lean=Y*height+Radial(Spiral*i)*.122f;
			Vector3 top=Stem(root,lean,.028f,Jade,0);
			Blade(top-Y*.122f,Y*.186f+fan*.055f,.036f,fan,Herb,Finish.Blade,.028f);
			Color blue=new Color("5148ca").Lerp(new Color("8974ec"),Wave(i));
			float size=.892f+.184f*Wave(i,3);
			for (int j=0;j<3;j++)
			{
				Vector3 d=Radial(i+Tau*j/3)*size, w=Y.Cross(d);
				// Lobed, drooping falls with a golden beard. Standards
				// rise between the falls to make the bonnet of each iris.
				Vector3 knee=top+d*.092f+Y*.047f, lip=top+d*.173f-Y*.034f;
				Vector3 tip=lip-Y*.092f+d*.011f;
				Color c=blue.Darkened(.155f);
				if (far)
				{
					Polygon(new[]{top,lip-w*.108f,lip+w*.108f},Y,c,Finish.WaterPetal);
					Polygon(new[]{lip-w*.108f,lip+w*.108f,tip},d,c,Finish.WaterPetal);
					Polygon(new[]{top+Y*.023f,knee+d*.04f+w*.04f,knee+d*.04f-w*.04f},Y,Window,Finish.Pollen);
				}
				else
				{
					foreach (int side in new[]{-1,1})
					{
						var a=knee+side*w*.061f-Y*.028f;
						var b=lip+side*w*.093f+Y*.017f;
						var end=tip+side*w*.055f-Y*.014f;
						Polygon(new[]{top,knee,a},Y,blue,Finish.WaterPetal);
						Face(knee,lip,b,a,d+Y,c,Finish.WaterPetal);
						Face(lip,b,end,tip,d,c.Lightened(.091f),Finish.WaterPetal);
						var ridge=knee+Y*.008f;
						var edge=ridge+side*w*.023f-Y*.003f;
						Polygon(new[]{top+Y*.004f,ridge,edge},Y,Window,Finish.Pollen);
						Polygon(new[]{ridge,edge,lip+Y*.017f},Y+d,Window,Finish.Pollen);
					}
				}
				var ray=-d*.099f+Y*(.19f+.018f*Wave(i,j));
				Blade(top,ray,.082f,-d,blue.Lightened(.29f),Finish.WaterPetal,.063f);
				if (!far) Blade(top,ray*.786f,.045f,-d,blue.Lightened(.533f),Finish.WaterPetal,-.024f);
			}
			if (far) continue;
			var twig=top-lean*.327f;
			var bud=twig+Y*.191f+fan*.151f;
			Twig(twig,bud,.014f,.01f,Jade);
			Orb(bud+Y*.057f,new(.038f,.088f,.038f),blue,Finish.WaterPetal,7,4,axis:Y+.211f*fan);
			Blade(bud-Y*.051f,Y*.132f+fan*.058f,.037f,fan,Herb,Finish.Blade,.026f);
		}
		_part=0;
		for (int i=0;i<5;i++) Pad(Radial(i*Spiral)*.567f+Y*.087f,.119f+.065f*Wave(i),i);
	}

	// A fine ridge running along a pointed petal, pale at the base.
	// All rings share a hinge so that the corolla can close as night falls.
	private void LotusCrown(Vector3 root,float size)
	{
		Color petal=new("f75380");
		for (int row=0;row<(far?2:3);row++)
		{
			int count=(far?8:11)-row*2;
			float width=(.089f-row*.012f)*size;
			for (int i=0;i<count;i++)
			{
				var d=Radial(Tau*i/count+row*.723f);
				var v=Y.Cross(d);
				float r=(.287f-row*.066f)*size;
				float h=(.123f+row*.068f)*size;
				var ray=d*r+Y*h;
				var face=(Y*r-d*h).Normalized();
				var tip=root+ray;
				var mid=root+ray*.546f-face*size*.032f;
				var rib=mid-face*width*.201f;
				Color edge=petal.Lightened(.119f*row+.098f*Wave(i));
				foreach (int side in new[]{-1,1})
				{
					var leaf=mid+v*side*width;
					if (far)
					{
						Polygon(new[]{root,leaf,rib},face,CherryBlush,Finish.WaterPetal);
						Polygon(new[]{rib,leaf,tip},face,edge,Finish.WaterPetal);
						continue;
					}
					var shoulder=root+ray*.273f+v*side*width*.732f-face*size*.016f;
					var point=mid+ray*.227f+v*side*width*.742f+face*size*.013f;
					Polygon(new[]{root,rib,shoulder},face,Pearl.Lerp(CherryBlush,.416f),Finish.WaterPetal);
					Polygon(new[]{rib,shoulder,leaf},face,CherryBlush,Finish.WaterPetal);
					Polygon(new[]{rib,leaf,point},face,edge.Lerp(Pearl,.38f),Finish.WaterPetal);
					Polygon(new[]{rib,point,tip},face,edge,Finish.WaterPetal);
				}
			}
		}
		var pod=root+Y*.059f*size;
		Orb(pod,new Vector3(.067f,.053f,.067f)*size,Window,Finish.Pollen,far?5:12,far?3:4);
		if (far) return;
		for (int i=0;i<12;i++)
		{
			var d=Radial(Tau*i/12);
			var top=root+(d*.094f+Y*(.074f+.037f*Wave(i)))*size;
			Twig(root,top,.009f,.006f,Brass,Finish.Pollen,3);
			Gem(top,new(.015f,.02f,.015f),Window.Lightened(.28f),Finish.Pollen);
			if (i%2==0) Gem(pod+(.05f*Y+d*.031f)*size,new(.009f,.006f,.009f),Ochre,Finish.Pollen);
		}
	}

	private void LotusBed()
	{
		Basin(.838f,true);
		// In the water shader the same three points are used as pivots.
		var flowers=new Vector3[]{new(-.274f,.587f,-.176f),new(.327f,.721f,-.083f),new(.052f,.421f,.377f)};
		for (int i=0;i<3;i++)
		{
			_part=-1-i;
			var o=flowers[i];
			var p=o*.64f; p.Y=.043f;
			Stem(p,o-p,.023f,Jade,0);
			LotusCrown(o,1.14f-i*.087f);
		}
		for (int i=0;i<10;i++)
		{
			_part=-6-i;
			var d=Radial(i*Spiral);
			var r=.177f+.119f*Wave(i);
			var o=d*(.507f+.102f*Wave(i,1))+Y*(.098f+.259f*Wave(i,2));
			Twig(d*.21f+Y*.039f,o,.019f,.014f,Herb,Finish.Blade,far?3:6);
			var c=Jade.Lerp(new("8aca58"),.17f+.66f*Wave(i,1));
			var tilt=(Y+d*Range(-.53f,.09f)).Normalized();
			int n=far?10:24;
			Vector3 Edge(int j)
			{
				var ray=Perp(tilt).Rotated(tilt,j*Tau/n);
				return o+(ray+tilt*(.33f+.112f*Sin(Tau*4*j/n)))*r;
			}
			for (int j=0;j<n;j++)
			{
				var a=Edge(j); var b=Edge(j+1);
				Polygon(new[]{o,a,b},Y,c.Lightened(.087f*Wave(j,i)),Finish.Blade);
				if (!far && j%3==0)
					Twig(o+Y*.003f,a+Y*.002f,.004f,.002f,c.Lightened(.33f),Finish.Blade,3);
			}
			if (!far) Gem(o+Y*.012f,new(.03f,.012f,.032f),SpringLeaf,Finish.Blade);
		}
		_part=0;
	}

	private void MarigoldBed()
	{
		Basin(.838f,true);
		for (int i=0;i<8;i++)
		{
			_part=-4-i;
			var d=Radial(i*Spiral);
			var p=d*(.094f+.498f*Wave(i))+Y*.043f;
			for (int j=0;j<(far?2:4);j++)
			{
				var dir=Radial(i*2.15f+j*1.613f);
				var o=p+dir*.145f+Y*(.117f+.112f*Wave(i,j));
				Twig(p,o,.011f,.006f,Jade,Finish.Blade,far?3:4);
				int n=far?8:18;
				Color green=Herb.Lerp(Jade,Wave(i,j));
				float r=.151f+.047f*Wave(j,i);
				// A kidney shaped leaf with a deep notch at the stem.
				Vector3 Leaf(int k)
				{
					float t=k*Tau/n;
					float s=(.688f-.537f*Cos(t))*(k%2==0?1.061f:1);
					return o+(-dir*Cos(t)+Y*.29f+Y.Cross(dir)*Sin(t)*1.165f)*r*s;
				}
				for (int k=0;k<n;k++)
				{
					var end=Leaf(k);
					Polygon(new[]{o,end,Leaf(k+1)},Y,green.Lightened(.093f*Wave(k,i)),Finish.Blade);
					if (!far && k%4==0)
						Twig(o+Y*.004f,end+Y*.002f,.004f,.002f,green.Lightened(.218f),Finish.Blade,3);
				}
			}
			for (int j=0;j<2;j++)
			{
				var lean=Radial(i+j*3.1f)*.159f+Y*(.268f+.239f*Wave(i,j+1));
				Vector3 centre=Stem(p,lean,.014f,Herb,1);
				Vector3 axis=(Y+d*.485f).Normalized();
				float r=.1f+.052f*Wave(i,j);
				Corolla(centre,axis,5,r,r*.584f,r*.469f,new Color("ffc516").Lightened(.113f*Wave(i)),
					i,Finish.WaterPetal,.065f);
				var head=centre+axis*r*.193f;
				Orb(head,new(r*.349f,r*.29f,r*.35f),Ochre,Finish.Pollen,far?5:8,far?3:4,axis:axis);
				if (far) continue;
				for (int k=0;k<8;k++)
				{
					Vector3 a=Perp(axis).Rotated(axis,Tau*k/8);
					Gem(head+(a*.263f+axis*.223f)*r,new(.012f,.019f,.012f),Window,Finish.Pollen);
				}
			}
		}
		_part=0;
	}
}
