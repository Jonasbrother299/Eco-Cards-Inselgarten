using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private void Swing()
	{
		// Seat and ropes are rigid children of the virtual axle at (0,2.085,0).
		// One rotation in the vertex shader drives all of them and the knots.
		var rope=new Color("e9be78");
		var axle=Y*2.085f;
		const Finish swing=Finish.Swing;
		Rail(axle-X*1.04f,axle+X*1.04f,.172f,.164f,Chestnut);
		Rail(axle-X*1.058f+Y*.094f,axle+X*1.058f+Y*.094f,.059f,.191f,OakGold);
		foreach (int s in new[]{-1,1})
		{
			var leg=X*s*.797f;
			var at=leg+axle;
			Rail(leg+Y*.69f-Z*.343f,leg+Y*.69f+Z*.343f,.119f,.105f,Hazel,X);
			foreach (int j in new[]{-1,1})
			{
				Vector3 foot=leg+Z*j*.505f;
				Rock(foot+Y*.067f,new(.215f,.248f,.227f),Slate);
				Rail(foot+Y*.084f,at,.124f,.144f,Tint(Hazel),X);
				if (!far)
				{
					Ivy(foot,at,.095f,12);
					Rosette(foot+X*.082f*s,.287f,6,Green,Finish.Leaf);
				}
			}
			Rod(at-X*.141f,at+X*.141f,.059f,Brass,Finish.Brass,far?5:12);
			var hook=axle+X*s*.401f;
			Rod(hook-X*.049f,hook+X*.049f,.117f,Oxide,Finish.Iron,far?5:14);
			var join=hook-Y*1.121f;
			Rod(hook,join,.021f,rope,swing,far?4:9);
			foreach (int j in new[]{-1,1})
			{
				var corner=new Vector3(s*.416f,.53f,j*.173f);
				Rod(join,corner,.019f,rope,swing,far?4:8);
				if (!far)
					Orb(corner+Y*.029f,new(.033f,.045f,.033f),Chestnut,swing);
			}
			Rail(new(s*.416f,.461f,-.243f),new(s*.416f,.461f,.243f),.096f,.089f,Chestnut,X,swing);
			if (!far)
			{
				for (int k=-1;k<=1;k++)
					Rod(join+Y*(.022f*k),join+Y*(.022f*k+.024f),.037f,Tint(Beam),swing,7);
				Orb(hook-Y*.134f,new(.053f,.058f,.053f),Brass,swing);
			}
		}
		for (int j=-1;j<=1;j++)
		{
			var o=Z*(j*.165f)+Y*.532f;
			Rail(o-X*.536f,o+X*.536f,.156f,.068f,Tint(Pine),Y,swing);
		}
	}

	private void Windmill()
	{
		Rock(Y*.126f,new(.495f,.45f,.417f),Slate);
		Rail(Y*.238f,Y*1.873f,.146f,.158f,Chestnut);
		Block(Y*.343f,new(.187f,.114f,.195f),Oxide,Finish.Iron);
		Block(Y*1.834f,new(.226f,.123f,.225f),Pine);
		var pivot=Y*1.661f;
		var hub=pivot+Z*.243f;
		Rod(pivot-Z*.164f,hub+Z*.157f,.069f,Iron,Finish.Iron,far?6:11);
		// Six stitched fabric sails. Convex leading edge, golden trim and
		// slightly scooped trailing corner; the reverse remains visible.
		var palette=new Color[]{new("de4832"),new("ed9432"),new("eac758"),
			new("50a485"),new("40999f"),new("946dbc")};
		for (int i=0;i<6;i++)
		{
			var d=X.Rotated(Z,i*Pi/3);
			var side=Z.Cross(d);
			var tip=hub+d*.936f;
			var clew=hub+d*.686f+side*.481f-Z*.128f;
			var sheet=hub+d*.289f+side*.248f-Z*.062f;
			var rib=hub+d*.624f+side*.152f+Z*.054f;
			Rail(hub,tip,.037f,.043f,OakGold,Z,Finish.Rotor);
			var cloth=palette[i];
			var vertices=new[]{hub+d*.15f,tip,clew,sheet};
			for (int j=0;j<4;j++)
			{
				var a=vertices[j];
				var b=vertices[(j+1)%4];
				Polygon(new[]{a,b,rib},Z,j<2?cloth:cloth.Darkened(.196f),Finish.Sail);
				if (!far)
				{
					Face(a+Z*.006f,b+Z*.006f,b.Lerp(rib,.113f)+Z*.007f,
						a.Lerp(rib,.113f)+Z*.007f,Z,Cream,Finish.Sail);
					if (j!=1) continue;
					for (int k=1;k<=4;k++)
					{
						var p=a.Lerp(b,k*.2f).Lerp(rib,.29f)+Z*.012f;
						Gem(p,new(.022f,.023f,.015f),Pearl,Finish.Sail);
					}
				}
			}
		}
		Rod(hub-Z*.072f,hub+Z*.082f,.158f,Beam,Finish.Rotor,far?8:15);
		Orb(hub+Z*.114f,new(.134f,.134f,.083f),Brass,Finish.Rotor,far?6:10,far?3:6);
		if (far) return;
		Ivy(Y*.332f,Y*1.307f,.118f,11);
		Rosette(X*.18f,.496f,9,GrassBlade,Finish.Leaf);
		Rosette(-X*.218f,.429f,7,Green,Finish.Leaf);
	}

	private void Firepit()
	{
		// Cast iron bowl with a hammered lip and three splayed legs.
		int n=far?10:21;
		const Finish iron=Finish.Iron;
		Flagstone(Y*.011f,.664f,.634f,Slate,far?6:11);
		for (int i=0;i<3;i++)
		{
			var dir=Radial(i*Tau/3+.376f);
			Rod(dir*.43f+Y*.031f,dir*.319f+Y*.368f,.044f,Iron,iron,far?5:9);
		}
		for (int i=0;i<n;i++)
		{
			var d=Radial(Tau*i/n);
			var e=Radial(Tau*(i+1)/n);
			var a=d*.371f+Y*.189f;
			var b=e*.371f+Y*.189f;
			var u=d*.555f+Y*.447f;
			var v=e*.555f+Y*.447f;
			Face(a,b,v,u,d,Tint(Oxide),iron);
			Face(u,v,v-Y*.052f,u-Y*.052f,d,Tint(Copper),Finish.Brass);
			Face(u,v,v-e*.045f,u-d*.045f,Y,Brass,Finish.Brass);
			Polygon(new[]{a,b,Y*.102f},-Y,Iron,iron);
			if (far) continue;
			Gem(a.Lerp(u,.687f),Vector3.One*.026f,Brass,Finish.Brass);
		}
		Rod(Y*.203f,Y*.306f,.424f,Shade,Finish.Dark,far?8:18);
		for (int i=0;i<7;i++)
		{
			var dir=Radial(i*Spiral);
			var a=dir*.429f+Y*.38f;
			var b=-dir*.227f+Y*Range(.452f,.599f);
			Rod(a,b,.064f,Tint(Deep),Finish.Oak,far?4:7);
			if (!far) Rod(a,a+dir*.014f,.056f,OakGold,Finish.Oak,6);
		}
		for (int i=0;i<12;i++)
		{
			var o=Bed(i,12,.321f)+Y*.329f;
			float h=.842f-i*.043f+.07f*Wave(i);
			_part=i*.762f;
			Vector3 shoulder=o+Y*(h*.441f);
			var tip=o+Y*h+Radial(i*1.23f)*.104f;
			var c=Window.Lerp(new("ff5f16"),i/13f);
			int steps=far?4:8;
			for (int j=0;j<steps;j++)
			{
				var d=Radial(j*Tau/steps)*.109f;
				var e=Radial((j+1)*Tau/steps)*.109f;
				Face(o+d,o+e,shoulder+e,shoulder+d,d,c,Finish.Fire);
				Polygon(new[]{shoulder+e,shoulder+d,tip},d,Tint(c),Finish.Fire);
			}
		}
		if (!far)
		{
			for (int i=0;i<19;i++)
			{
				_part=Wave(i);
				Gem(Bed(i,19,.387f)+Y*.46f,new(.013f,.024f,.013f),Lemon,Finish.Spark);
			}
		}
		_part=0;
	}
}
