using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private void FoamAt(Vector3 centre,float radius)
	{
		for (int i=0;i<(far?5:14);i++)
		{
			var p=centre+Bed(i,14,radius);
			_part=Wave(i,centre.Z);
			var size=Range(.022f,.062f)*(far?1.39f:1f);
			Gem(p,new(size,size*.793f,size),i%2==0?Rapids:Foam,Finish.Froth);
		}
		_part=0;
	}

	private void Source()
	{
		Basin(.657f,true);
		// A shallow shelf, behind which the water emerges. Moss grows on
		// the damp, north-facing sides and a few fronds trail over the lip.
		Rock(new(0,.328f,-.265f),new(.781f,.779f,.501f),Slate);
		foreach (int s in new[]{-1,1})
		{
			var p=X*s*.36f-Z*.197f;
			float h=s==1?.66f:1.074f;
			Rock(p+Y*h*.431f,new(.451f,h,.583f),Tint(Cool));
			Rock(p+Z*.261f+Y*.116f,new(.408f,.397f,.423f),Tint(Limestone));
			Rosette(p+Z*.298f+Y*.278f,.354f,far?4:9,Herb,Finish.Leaf);
			Orb(p+Y*h*.884f,new(.243f,.126f,.277f),Reed,Finish.Leaf,far?6:9,far?3:5,.132f);
			if (!far)
			{
				Rosette(p+Y*(h*.927f),.379f,8,Green,Finish.Leaf);
				Ivy(p+Y*h*.867f+Z*.147f,p+Y*.05f+Z*.365f,.104f,8);
			}
		}
		Rock(new(0,.656f,-.183f),new(.544f,.139f,.64f),Limestone);
		Rock(new(0,.868f,-.493f),new(.713f,.456f,.302f),Cool);
		Rosette(new(-.114f,1.076f,-.447f),.368f,far?4:10,GrassBlade,Finish.Leaf);
		var spring=new Vector3(0,.733f,-.114f);
		Block(spring,new(.34f,.074f,.481f),Lake,Finish.Pool);
		Vector3 Lip(float t,float x)=>new(x,.751f-.696f*t*t,.121f+.32f*t);
		int steps=far?5:14;
		for (int i=0;i<steps;i++)
		{
			var a=Lip(i/(float)steps,-.18f);
			var b=Lip((i+1f)/steps,-.18f);
			var width=X*.36f;
			Face(a,b,b+width,a+width,Z,Rapids,Finish.Spill);
			if (far) continue;
			foreach (float p in new[]{0f,.235f,.94f})
				Twig(a+width*p,b+width*p,.013f,.013f,Foam,Finish.Spill,4);
		}
		FoamAt(Z*.394f+Y*.094f,.197f);
	}

	private void Footbridge()
	{
		Basin(.52f,false,covered:true);
		// A very shallow arch. The deck at its highest point sits 15 cm
		// above the soil; the rails leave both landings free.
		Vector3 Deck(float z)=>new(0,.147f-.088f*z*z,z);
		for (int i=-4;i<=4;i++)
		{
			var p=Deck(i*.195f);
			Rail(p-X*.576f,p+X*.576f,.18f,.067f,OiledPlank(i+4),Y);
		}
		foreach (int s in new[]{-1,1})
		{
			var side=X*s*.538f;
			for (int i=-1;i<=1;i++)
			{
				var foot=side+Deck(i*.776f);
				var top=foot+Y*.881f;
				Rail(foot-Y*.165f,top,.111f,.112f,Chestnut);
				Block(top-Y*.066f,new(.135f,.049f,.141f),Oxide,Finish.Iron);
				Orb(top,new(.084f,.09f,.085f),Brass,Finish.Brass,far?6:9,far?3:5);
			}
			int n=far?4:8;
			for (int i=0;i<n;i++)
			{
				var a=side+Deck(i*1.6f/n-.8f);
				var b=side+Deck((i+1)*1.6f/n-.8f);
				Rail(a-Y*.08f,b-Y*.08f,.095f,.089f,Hazel,X,soft:false);
				Rail(a+Y*.784f,b+Y*.784f,.076f,.084f,Hazel,X,soft:false);
				if (!far)
				{
					Rail(a+Y*.207f,b+Y*.482f,.037f,.034f,OakGold,X,soft:false);
					Rail(a+Y*.482f,b+Y*.207f,.037f,.034f,OakGold,X,soft:false);
					Twig(a+Y*.628f,b+Y*.628f,.021f,.021f,Pine,Finish.Twine,6);
				}
			}
		}
	}

	private void Fountain()
	{
		Basin(.732f,false);
		Rod(Y*.021f,Y*.176f,.279f,Slate,Finish.Stone,far?8:15);
		Rod(Y*.146f,Y*.326f,.177f,Limestone,Finish.Stone,far?6:14);
		Orb(Y*.343f,new(.151f,.159f,.151f),Brass,Finish.Brass,far?6:12,far?3:6);
		int n=far?7:20;
		for (int j=0;j<6;j++)
		{
			var dir=Radial(j*Pi/3);
			var nozzle=Y*.364f+dir*.083f;
			Rod(nozzle,nozzle+dir*.049f+Y*.072f,.051f,Chestnut,Finish.Brass,far?4:9);
			// Parabolic arcs, all ending just inside the basin.
			Vector3 Jet(float t) => nozzle+dir*(.048f+t*.478f)+Y*(.069f+2.43f*t-2.807f*t*t);
			for (int i=0;i<n;i++)
			{
				float t=i/(float)n;
				Twig(Jet(t),Jet((i+1f)/n),.028f-.013f*t,.028f-.013f*t,
					i%3==0?Rapids:Foam,Finish.SpringWater,far?3:6);
			}
			var end=dir*.591f+Y*.086f;
			FoamAt(end,.087f);
			if (far) continue;
			for (int i=0;i<8;i++)
			{
				_part=j+i*.122f;
				var root=nozzle+dir*.036f+Y*.083f;
				Gem(root,new(.017f,.034f,.017f),Foam,Finish.Drop);
			}
			_part=0;
		}
		// A narrower, foaming central plume.
		Twig(Y*.473f,Y*1.433f,.077f,.026f,Rapids,Finish.SpringWater,far?5:12);
		for (int i=0;i<(far?5:17);i++)
		{
			_part=Wave(i);
			var p=Bed(i,17,.133f)+Y*(1.398f+.164f*Wave(i));
			Gem(p,new(.043f,.088f,.043f),Foam,Finish.Froth);
		}
		_part=0;
	}

	private void PaddleWheel()
	{
		Basin(.694f,false);
		var hub=Y*.773f;
		const Finish blade=Finish.Rotor;
		foreach (int s in new[]{-1,1})
		{
			var foot=Z*s*.364f;
			Rock(foot+Y*.113f,new(.342f,.325f,.305f),Limestone);
			Rail(foot+Y*.149f,foot+Y*.878f,.154f,.137f,Hazel);
			foreach (int j in new[]{-1,1})
				Rail(foot+X*j*.39f+Y*.065f,foot+Y*.706f,.073f,.083f,Tint(Beam));
			Rod(foot+hub-Z*.091f,foot+hub+Z*.093f,.104f,Brass,Finish.Brass,far?6:11);
			var side=hub+Z*s*.183f;
			Hoop(side,.624f,.082f,.067f,Hazel,blade,far?12:32);
			Hoop(side,.545f,.031f,.076f,Brass,blade,far?12:26);
			for (int i=0;i<8;i++)
			{
				var d=X.Rotated(Z,i*Pi/4);
				Rail(side,side+d*.583f,.061f,.063f,Tint(Chestnut),Z,blade,soft:false);
				if (far) continue;
				var p=side+d*.581f+Z*s*.038f;
				Rod(p,p+Z*s*.018f,.024f,Brass,blade,7);
			}
		}
		Rod(hub-Z*.521f,hub+Z*.521f,.074f,Iron,Finish.Iron,far?7:14);
		Rod(hub-Z*.231f,hub+Z*.231f,.138f,Beam,blade,far?6:12);
		for (int i=0;i<12;i++)
		{
			var d=X.Rotated(Z,i*Pi/6);
			var p=hub+d*.641f;
			Rail(p-Z*.243f,p+Z*.243f,.064f,.149f,Tint(OakGold),d,blade);
			if (!far)
			{
				Rail(p-Z*.24f+d*.078f,p+Z*.24f+d*.078f,.066f,.024f,Tint(Iron),d,blade,soft:false);
				_part=i*.082f;
				Gem(p+Z*.241f,new(.026f,.036f,.026f),Rapids,Finish.Splash);
			}
		}
		_part=0;
		FoamAt(Y*.102f,.291f);
	}

	private void Spout()
	{
		Basin(.674f,false);
		var cane=new Color("a6ab46");
		var node=new Color("697535");
		var axle=Y*.72f;
		foreach (int s in new[]{-1,1})
		{
			var p=X*s*.156f;
			Rod(p,p+Y*.856f,.047f,cane,Finish.Oak,far?5:11);
			Rod(p+Y*.801f,p+Y*.826f,.058f,node,Finish.Oak,far?5:9);
			Rock(p+Y*.118f,new(.167f,.286f,.232f),Cool);
		}
		Rod(axle-X*.277f,axle+X*.277f,.033f,Deep,Finish.Oak,far?4:10);
		// A hollow stem, bevelled at the receiving end and bound at its pivot.
		var a=axle-Z*.473f;
		var b=axle+Z*.614f;
		int n=far?8:17;
		for (int i=0;i<n;i++)
		{
			Vector3 Rim(int j)=>Y.Rotated(Z,j*Tau/n)*.114f;
			var d=Rim(i);
			var e=Rim(i+1);
			var u=b+d-Z*d.Y;
			var v=b+e-Z*e.Y;
			Face(a+d,a+e,v,u,d,Tint(cane),Finish.Bamboo);
			Face(u,v,v-e*.19f,u-d*.19f,Z,Pine,Finish.Bamboo);
			Face(v-e*.19f,u-d*.19f,b+d*.81f-Z*.302f,b+e*.81f-Z*.302f,-d,Green,Finish.Bamboo);
			Polygon(new[]{a,a+d,a+e},-Z,cane,Finish.Bamboo);
		}
		Rod(b-Z*.34f,b-Z*.285f,.097f,Shade,Finish.Bamboo,n);
		foreach (float z in new[]{-.405f,-.097f,.101f,.36f})
		{
			var at=axle+Z*z;
			Rod(at,at+Z*.027f,.127f,node,Finish.Bamboo,n);
		}
		var back=-Z*.468f-X*.302f;
		var top=back+Y*1.461f;
		var lip=Y*1.434f+Z*.437f;
		Rod(back,top+Y*.108f,.074f,cane,Finish.Oak,n);
		Rod(top,lip,.059f,cane,Finish.Oak,n);
		foreach (float t in new[]{.21f,.54f,.897f})
			Rod(top.Lerp(lip,t),top.Lerp(lip,t+.044f),.069f,node,Finish.Oak,n);
		_part=2;
		Twig(lip,Y*.693f+Z*.437f,.027f,.018f,Rapids,Finish.SpringWater,far?4:7);
		_part=0;
		for (int i=0;i<(far?6:16);i++)
		{
			_part=i*(far?.169f:.062f);
			Gem(b,new(.031f,.061f,.028f),i%3==0?Foam:Rapids,Finish.Pour);
		}
		_part=0;
		Rock(new(.084f,.193f,-.449f),new(.391f,.469f,.33f),Slate);
		Rosette(new(-.459f,.07f,-.385f),.408f,far?4:11,Herb,Finish.Leaf);
	}
}
