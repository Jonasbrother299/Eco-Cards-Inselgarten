using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private void BreadBasket(Vector3 centre)
	{
		Block(centre-Y*.015f,new(.66f,.046f,.314f),Honey);
		Block(centre+Y*.037f,new(.642f,.086f,.29f),Chestnut);
		if (!far)
		{
			for(int i=0;i<4;i++) Block(centre+Y*(.022f+i*.022f)+Z*.145f,new(.661f,.017f,.018f),Tint(OakGold));
			for(int i=-4;i<=4;i++) Block(centre+Y*.05f+X*(.075f*i)+Z*.152f,new(.014f,.102f,.011f),Cream,Finish.Cloth);
		}
		var anchor=centre+Y*.082f;
		DisplayItem(0,anchor);
		const Finish bread=Finish.Goods;
		// Three oblong loaves leaning against the shop front. Small pale
		// lozenges along each crust suggest the baker's scoring knife.
		for(int j=-1;j<=1;j++)
		{
			var basePoint=anchor+X*(j*.159f)-Z*.026f-Y*.022f;
			var longAxis=(Y+X*(.222f*j)-Z*.215f).Normalized();
			var side=longAxis.Cross(Z).Normalized();
			var face=side.Cross(longAxis).Normalized();
			var length=j==0?.207f:.182f;
			var o=basePoint+longAxis*length;
			Orb(o,new(.085f,length,.081f),new("cf6728"),bread,far?6:11,far?3:7,0,longAxis);
			if (far) continue;
			for(int k=-1;k<=1;k++)
			{
				var cut=o+face*(k==0?.081f:.074f)+longAxis*(k*.081f);
				var axis=(side+longAxis*.462f).Normalized();
				Orb(cut,new(.012f,.056f,.015f),Lemon,bread,6,3,0,axis);
			}
		}
		if (!far)
		{
			for(int k=-1;k<=1;k++)
			{
				var bun=anchor+Z*.074f+X*(k*.181f)+Y*.035f;
				Orb(bun,new(.103f,.072f,.096f),OakGold,bread,10,5,.078f);
				Twig(bun-X*.047f+Y*.062f,bun+X*.047f+Y*.062f,.009f,.009f,Cream,bread,5);
			}
		}
		EndItem();
	}

	private void StoneOven()
	{
		// Arched, firebrick-lined opening on the street side, cut into
		// a real recess. The lower cornice doubles as a hearthstone.
		var o=new Vector3(-.391f,.598f,.748f);
		var brick=new Color("c55731");
		var soot=new Color("361f29");
		Block(o-Y*.375f,new(.889f,.345f,.416f),WarmStone,Finish.Stone);
		Block(o-Y*.216f,new(.948f,.089f,.561f),BlueStone,Finish.Stone);
		Block(o-Y*.04f-Z*.094f,new(.696f,.309f,.123f),soot,Finish.Dark);
		Rod(o-Z*.122f,o-Z*.024f,.334f,soot,Finish.Dark,far?9:19);
		Hoop(o,.449f,.137f,.341f,far?brick:WarmStone,Finish.Stone,far?9:18,0,Pi);
		foreach(int s in new[]{-1,1})
		{
			var flank=o+X*(s*.38f);
			Block(flank-Y*.095f,new(.14f,.194f,.337f),brick,Finish.Stone);
			if (!far)
			{
				for(int j=0;j<2;j++)
					Block(flank-Y*(.046f+j*.094f)+Z*.081f,new(.139f,.083f,.231f),Tint(brick),Finish.Stone);
				Block(flank+Z*.072f,new(.175f,.048f,.273f),Limestone,Finish.Stone);
			}
		}
		if (!far)
		{
			Hoop(o,.321f,.023f,.295f,Dark,Finish.Iron,16,0,Pi);
			for (int k=0;k<15;k++)
			{
				float a=Pi*k/15+.013f;
				float b=Pi*(k+1)/15-.013f;
				Hoop(o+Z*.173f,k==7?.479f:.452f,k==7?.189f:.135f,k==7?.104f:.067f,
					k==7?Limestone:Tint(brick,.142f),Finish.Stone,1,a,b);
			}
			for (int k=0;k<3;k++)
				Block(o-Y*.361f+Z*.219f+X*((k-1)*.281f),new(.269f,.168f,.071f),Tint(PinkStone),Finish.Stone);
		}
		// Dark logs remain when the flour runs out and the fire goes out.
		var bed=o-Y*.172f;
		for (int i=-1;i<=1;i++)
		{
			var log=bed+X*(i*.122f)+Y*.027f;
			Rod(log-Z*.023f,log+Z*.141f,.049f,Deep,Finish.Oak,far?4:8);
			if (!far) Rod(log+Z*.132f,log+Z*.142f,.034f,OakGold,Finish.Oak,8);
		}
		for (int i=-2;i<=2;i++)
		{
			var tip=bed+X*(i*.09f)+Z*.056f;
			float h=i==0?.337f:Abs(i)==2?.162f:.246f;
			Gem(tip+Y*h*.494f,new(.082f,h*.513f,.059f),new("fa4620"),Finish.Embers);
			if (!far) Gem(tip+Y*h*.453f+Z*.031f,new(.062f,h*.323f,.052f),Window,Finish.Embers);
		}
	}

	private void BakerPlaque(Vector3 o)
	{
		// A plaited pretzel in relief. Draw both loops into a single
		// twist with a diamond of coarse salt on the crossing.
		Rod(o-Z*.12f,o,.259f,Beam,Finish.Oak,far?9:21);
		Rod(o-Z*.006f,o+Z*.017f,.225f,Copper,Finish.Tile,far?9:21);
		foreach(int s in new[]{-1,1})
		{
			var loop=o+X*(s*.088f)+Y*.024f+Z*.043f;
			Hoop(loop,.109f,.034f,.046f,Window,Finish.Glass,far?6:14,-Pi*.5f,Pi*1.5f);
			Rod(loop-Y*.094f,loop-X*(s*.201f)-Y*.166f,.021f,Lemon,Finish.Glass,far?4:8);
		}
		if (!far)
		{
			Gem(o-Y*.096f+Z*.076f,new(.031f,.033f,.021f),Pearl,Finish.Plaster);
			Hoop(o+Z*.018f,.258f,.02f,.026f,Brass,Finish.Brass,24);
			foreach (int s in new[]{-1,1})
			{
				var d=(Y+X*(s*.723f)).Normalized();
				var foot=o+X*(s*.286f)-Y*.238f-Z*.017f;
				Rod(foot,foot+d*.45f,.019f,Brass,Finish.Brass,6);
				for(int k=0;k<7;k++)
				{
					var start=foot+d*(.13f+k*.045f);
					Blade(start,d*.082f+new Vector3(.054f,-s*.039f,0)*(k%2==0?1:-1),.033f,Z,
						k%2==0?Lemon:Trim,Finish.Brass,.013f,true);
				}
			}
		}
	}

	private void Bakery()
	{
		var dough=new Color("ffdb98");
		Block(Y*.103f,new(1.776f,.248f,1.316f),PinkStone,Finish.Stone);
		Block(Y*.883f,new(1.631f,1.403f,1.256f),dough,Finish.Plaster);
		Block(Y*.218f,new(1.694f,.091f,1.283f),Chestnut);
		Block(Y*1.484f,new(1.801f,.117f,1.377f),Deep);
		Block(Y*1.582f,new(1.872f,.107f,1.464f),Honey);
		foreach(int s in new[]{-1,1})
		{
			var front=Z*(s*.63f);
			Polygon(new[]{front+Y*1.572f-X*.863f,front+Y*1.572f+X*.863f,front+Y*2.444f},front,dough,Finish.Plaster);
			Casement(X*(s*.819f)+Y*.911f-Z*.069f,X*s,.51f,.541f,false);
			foreach(int k in new[]{-1,1})
			{
				var beam=X*(k*.791f)+Z*(s*.59f);
				Rail(beam+Y*.189f,beam+Y*1.536f,.124f,.16f,Beam);
				if (far) continue;
				Rail(beam+Y*1.214f,beam+Y*1.471f-Z*s*.248f,.07f,.093f,Honey,X);
				var corner=front+X*(k*.816f)+Y*1.599f+Z*s*.033f;
				Rail(corner,corner-X*k*.82f+Y*.829f,.077f,.074f,Chestnut);
			}
		}
		VillageRoof(1.579f,.923f,.932f,.823f,new("b44c32"),false,5);
		TowerDoor(-Z*.641f+Y*.122f-X*.335f,-1);
		if (!far)
		{
			Port(new(.376f,.878f,-.656f),-Z,.212f);
			Port(new(0,1.859f,-.656f),-Z,.174f);
			Ivy(new(.812f,.239f,-.558f),new(.834f,1.437f,-.572f),.067f,9);
		}
		BakerPlaque(new(0,1.905f,.752f));
		var shop=X*.401f+Z*.636f;
		Casement(shop+Y*.941f,Z,.619f,.62f);
		Block(shop+Y*.426f+Z*.071f,new(.693f,.41f,.194f),Patina);
		Block(shop+Y*.582f+Z*.191f,new(.741f,.076f,.399f),OakGold);
		if (!far) for(int i=-3;i<=3;i++)
			Block(shop+X*(i*.094f)+Y*.392f+Z*.171f,new(.078f,.288f,.048f),Tint(Chestnut));
		BreadBasket(shop+Y*.659f+Z*.214f);
		StoneOven();
		Canopy(new(.391f,1.496f,.642f),.839f,.384f,.172f,new("cc6133"),5);
		Canopy(new(-.465f,1.496f,.642f),.858f,.384f,.172f,new("cc6133"),5);
		var chimney=new Vector3(-.48f,2.84f,-.17f);
		Block(chimney-Y*.495f,new(.313f,.965f,.314f),PinkStone,Finish.Stone);
		if (!far)
		{
			for(int i=0;i<9;i++)
			{
				var row=chimney-Y*(.188f+i*.086f);
				Block(row,new(.333f,.079f,.337f),Tint(i%3==0?Copper:PinkStone),Finish.Stone);
				float shift=i%2==0?-.067f:.059f;
				Block(row+X*shift+Z*.166f,new(.171f,.073f,.018f),Tint(Copper),Finish.Stone);
			}
		}
		Block(chimney-Y*.08f,new(.412f,.131f,.412f),WarmStone,Finish.Stone);
		Block(chimney-Y*.009f,new(.249f,.029f,.248f),Shade,Finish.Dark);
		FlueSmoke(chimney);
	}
}
