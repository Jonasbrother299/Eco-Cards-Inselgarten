using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private void Lighthouse()
	{
		var o=Z*2.794f;
		Course(o,.026f,.68f,.308f,.642f,Slate,Finish.Stone);
		Course(o,.307f,.677f,.416f,.628f,Limestone,Finish.Stone);
		for (int i=0;i<5;i++)
		{
			float y=.401f+i*.485f;
			float r=.593f-i*.041f;
			Course(o,y,r,y+.485f,r-.041f,i%2==0?Canvas:Vermilion,i%2==0?Finish.Plaster:Finish.Awning);
		}
		TowerDoor(o+Y*.136f-Z*.588f,-1);
		Port(o+Y*1.599f+Z*.498f,Z,.142f);
		if (!far)
		{
			Port(o+Y*2.422f-Z*.421f,-Z,.121f);
			foreach (int s in new[]{-1,1})
				Port(o+X*s*.498f+Y*1.547f,X*s,.117f);
		}
		Course(o,2.617f,.398f,2.83f,.649f,SlateBlue,Finish.Iron);
		Course(o,2.825f,.651f,2.926f,.655f,SlateBlue,Finish.Iron);
		Course(o,2.926f,.655f,2.926f,.32f,Limestone,Finish.Stone);
		Course(o,2.91f,.381f,3.291f,.367f,Vermilion,Finish.Awning);
		Course(o,3.245f,.402f,3.326f,.403f,Brass,Finish.Brass);
		// Gallery and glazed lantern room. The warden's viewpoint sits
		// outside the glass, above the handrail.
		int n=far?6:14;
		for (int i=0;i<n;i++)
		{
			var ray=Radial(Tau*i/n);
			var next=Radial(Tau*(i+1)/n);
			var post=o+ray*.609f;
			Twig(post+Y*2.915f,post+Y*3.298f,.022f,.022f,SlateBlue,Finish.Iron,far?3:6);
			Twig(post+Y*3.285f,o+next*.609f+Y*3.285f,.028f,.028f,Brass,Finish.Brass,far?3:6);
			if (far) continue;
			Twig(post+Y*3.094f,o+next*.609f+Y*3.094f,.014f,.014f,SlateBlue,Finish.Iron,5);
			Rail(post+Y*2.792f,o+ray*.36f+Y*2.402f,.047f,.082f,SlateBlue,ray,Finish.Iron,false);
		}
		for (int i=0;i<(far?4:8);i++)
		{
			var strut=o+Radial(Tau*i/(far?4:8))*.362f;
			Twig(strut+Y*3.29f,strut+Y*3.943f,.03f,.031f,SlateBlue,Finish.Iron,far?3:7);
		}
		// A back reflector and concentric golden rings revolve around a
		// stationary filament. The local +Z normal is the bright face.
		var lens=o+Y*3.59f;
		Orb(lens,new(.185f,.255f,.185f),Window,Finish.Lamp,far?6:14,far?3:7);
		Rod(lens-Z*.213f,lens-Z*.146f,.218f,Brass,Finish.Lens,far?6:14);
		_part=1;
		Rod(lens+Z*.167f,lens+Z*.206f,.222f,Lemon,Finish.Lens,far?6:14);
		if (!far)
		{
			for (int i=0;i<3;i++)
				Hoop(lens+Z*.206f,.082f+.059f*i,.013f,.033f,Lemon.Lightened(.342f),Finish.Lens,16);
			Hoop(lens+Z*.178f,.242f,.023f,.086f,Brass,Finish.Lens,16);
		}
		_part=0;
		RoofCap(o,3.959f,4.315f,.503f,Vermilion);
	}
}
