using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// Shop and handcart both receive the nearest three different kinds
	// of cut flowers. Only the petals get a secondary colour from the
	// grower. Stems, pollen and leaves share their motion and shelf.
	private void FlowerStand(Vector3 board)
	{
		for (int k=0;k<3;k++)
		{
			var basePoint=board+X*((k-1)*.477f);
			var top=basePoint+Y*(k==1?.352f:.233f);
			var tin=k==1?Patina:SeaGlaze;
			Twig(basePoint,top,.134f,.176f,tin,Finish.Iron,far?7:14);
			Rod(top-Y*.014f,top,.173f,Spruce,Finish.Dark,far?7:12);
			if (!far)
			{
				Twig(top-Y*.031f,top+Y*.006f,.177f,.181f,Brass,Finish.Brass,14);
				Twig(basePoint,basePoint+Y*.026f,.141f,.144f,Copper,Finish.Brass,14);
				var plate=(basePoint+top)*.5f+Z*.155f;
				Rod(plate-Z*.016f,plate+Z*.013f,.065f,Brass,Finish.Brass,10);
				Corolla(plate+Z*.021f,Z,5,.055f,.029f,.006f,Cream,0,Finish.Cloth);
			}
			DisplayItem(k,top);
			var colour=k==0?CherryBlush:k==1?new Color("ac89f4"):new Color("ffce45");
			int stems=far?4:8;
			int n=far?3:6;
			for (int j=0;j<stems;j++)
			{
				bool centre=j==0;
				var side=Radial(j*Tau/n+.57f*k);
				var p=top+side*(centre?0:.094f)-Y*.011f;
				var end=p+side*(centre?0:.079f)+Y*(centre?.327f:.138f+.068f*(j%3));
				if (j==stems-1) end=p-side*.072f+Y*.224f;
				if (far && !centre) end+=Y*.023f;
				Twig(p,end,.013f,.009f,Herb,Finish.Binding,far?3:5);
				var normal=(Y*(centre?1:.738f)+side*(centre?0:.785f)+Z*.492f).Normalized();
				var radius=centre?.136f:far?.119f:.093f;
				if (!far)
				{
					Blade(p+Y*.039f,side*.158f+Y*.114f,.073f,Y,Tint(Jade),Finish.Binding,.057f);
					Blade(p+Y*.078f,side.Rotated(Y,.71f)*.159f+Y*.109f,.053f,Y,Tint(Herb),Finish.Binding,.036f);
					if (k==1)
						Corolla(end,normal,6,radius*.803f,radius*.412f,.062f,Tint(colour),j*.235f+.556f,Finish.Bouquet);
				}
				int petals=k==0?8:k==1?6:5;
				Corolla(end,normal,petals,radius,radius*(k==0?.359f:.572f),k==1?.018f:.039f,
					Tint(colour),j*.235f,Finish.Bouquet);
				if (far) Gem(end+normal*.026f,new(.041f,.037f,.041f),Lemon,Finish.Binding);
				else Orb(end+normal*.026f,new(.034f,.028f,.034f),k==2?Copper:Window,Finish.Binding,6,3,.094f,normal);
			}
			if (far) Rosette(top,.259f,6,Herb,Finish.Binding);
			EndItem();
		}
	}

	private void FlowerCart()
	{
		var paint=new Color("459286");
		// One through axle and two spoked, iron-shod wheels. The small
		// kickstand behind the handles lets the loaded cart stand level.
		var axle=new Vector3(-.263f,.376f,0);
		Rod(axle-Z*.578f,axle+Z*.578f,.071f,Beam,Finish.Iron,far?5:9);
		foreach(int s in new[]{-1,1})
		{
			var o=axle+Z*(.513f*s);
			Hoop(o,.386f,.071f,.073f,OakGold,Finish.Oak,far?9:24);
			if (!far) Hoop(o,.395f,.019f,.084f,Dark,Finish.Iron,24);
			Rod(o-Z*(.083f*s),o+Z*(.097f*s),.093f,Chestnut,Finish.Oak,far?6:13);
			int rays=far?5:11;
			for(int i=0;i<rays;i++)
			{
				var d=X.Rotated(Z,Tau*i/rays+.267f);
				Rail(o,o+d*.338f,.033f,.042f,Honey,Z,Finish.Oak,!far);
				if (!far) Gem(o+d*.347f+Z*(.043f*s),new(.018f,.018f,.021f),Brass,Finish.Brass);
			}
			var longBeam=new Vector3(0,.485f,.324f*s);
			var end=longBeam+X*1.08f;
			Rail(longBeam-X*.858f,end,.076f,.097f,Chestnut);
			Rail(longBeam+X*.608f,longBeam+X*.709f-Y*.502f,.087f,.08f,Honey);
			Block(longBeam+Z*(s*.081f)+Y*.125f,new(1.525f,.251f,.066f),paint);
			if (far) continue;
			Rod(o+Z*(.074f*s),o+Z*(.111f*s),.066f,Brass,Finish.Brass,9);
			Rod(end-X*.149f,end+X*.018f,.061f,Honey,Finish.Oak,9);
			Rod(end-X*.158f,end-X*.14f,.062f,Brass,Finish.Brass,9);
			for(int i=0;i<3;i++)
			{
				var edge=longBeam+Y*(.063f+.082f*i)+Z*(.115f*s);
				Block(edge,new(1.486f,.073f,.044f),Tint(paint));
				for(int j=-1;j<=1;j++)
					Gem(edge+Z*(s*.026f)+X*(j*.659f),new(.016f,.016f,.016f),Brass,Finish.Brass);
			}
			var cord=longBeam+Z*(s*.144f)+Y*.281f;
			for(int j=0;j<9;j++)
			{
				var a=cord+X*(.156f*(j-4.5f));
				var c=(j%3==0?Petals:j%3==1?CanvasWhite:Lemon);
				Polygon(new[]{a,a+X*.146f,a+X*.073f-Y*.11f+Z*(.033f*s)},Z*s,c,Finish.Cloth);
			}
		}
		Block(Y*.545f,new(1.587f,.133f,.761f),Beam);
		Block(Y*.747f,new(1.633f,.048f,.882f),Honey);
		Block(new(.653f,.032f,0),new(.139f,.096f,.756f),Dark,Finish.Iron);
		foreach(int s in new[]{-1,1})
		{
			var edge=X*(.771f*s);
			Block(edge+Y*.659f,new(.046f,.235f,.865f),paint);
			if (far) continue;
			foreach(int j in new[]{-1,1})
			{
				var foot=edge+Z*(.413f*j);
				Rail(foot+Y*.494f,foot+Y*.837f,.083f,.091f,Copper,Z,Finish.Brass);
				Orb(foot+Y*.835f,Vector3.One*.06f,Brass,Finish.Brass,7,3);
			}
		}
		FlowerStand(Y*.773f);
	}

	private void BloomGlass()
	{
		// A jewelled ridge in the same timber palette as the greenhouse.
		// The dark gutters draw the outline at the island distance.
		var glass=new Color("75ccb9");
		foreach(int s in new[]{-1,1})
		{
			var side=X*(s*.922f);
			var front=Z*(s*.718f);
			var apex=Y*2.444f;
			var gutter=side+Y*1.744f;
			var start=Y*1.744f;
			Polygon(new[]{front+start-side,front+start+side,front+apex},front,glass,Finish.Pane);
			Rail(gutter-Z*.764f,gutter+Z*.764f,.101f,.092f,Spruce,X);
			int panes=far?1:6;
			for(int j=0;j<panes;j++)
			{
				var a=Z*((j*2f/panes-1)*.738f);
				var b=Z*(((j+1)*2f/panes-1)*.738f);
				Face(gutter+a,gutter+b,apex+b,apex+a,Y,Tint(glass,.153f),Finish.Pane);
				Rail(gutter+a,apex+a,.048f,.042f,Spruce,Z,Finish.Oak,false);
			}
			Rail(apex+Z*.738f,gutter+Z*.738f,.048f,.042f,Spruce);
			if (far) continue;
			Rail(apex+front,gutter+front,.072f,.071f,Spruce);
			for(int k=1;k<=2;k++)
			{
				var batten=gutter.Lerp(apex,k/3f);
				Rail(batten-Z*.72f,batten+Z*.72f,.051f,.048f,Brass,X,Finish.Brass,false);
			}
			for(int k=-3;k<=3;k++)
			{
				var p=front+X*(k*.208f);
				Rail(p+Y*1.743f,p+Y*(2.432f-.149f*Abs(k)),.042f,.047f,Spruce,Z,Finish.Oak,false);
			}
			var finial=front+apex;
			Orb(finial+Y*.046f,new(.079f,.111f,.079f),Brass,Finish.Brass,7,4);
			Gem(finial+Y*.152f,new(.067f,.144f,.067f),Copper,Finish.Brass);
		}
		Rod(Y*2.444f-Z*.787f,Y*2.444f+Z*.787f,.062f,Copper,Finish.Brass,far?5:9);
		var badge=new Vector3(0,2.019f,.813f);
		Rod(badge-Z*.102f,badge,.278f,Brass,Finish.Brass,far?7:18);
		Rod(badge,badge+Z*.022f,.251f,Spruce,Finish.Oak,far?7:18);
		Corolla(badge+Z*.034f,Z,8,.238f,.086f,.041f,CherryBlush,0,Finish.Bloom);
		Orb(badge+Z*.064f,new(.076f,.076f,.052f),Window,Finish.Glass,far?5:8,far?2:4);
	}

	private void Florist()
	{
		var mint=new Color("c6dfa3");
		Block(Y*.122f,new(1.707f,.318f,1.377f),PinkStone,Finish.Stone);
		Block(Y*.966f-Z*.063f,new(1.555f,1.478f,1.139f),mint,Finish.Plaster);
		Block(Y*.275f,new(1.656f,.134f,1.41f),Patina);
		Block(Y*1.649f,new(1.712f,.146f,1.377f),Spruce);
		Block(Y*1.749f,new(1.824f,.07f,1.511f),Cream,Finish.Plaster);
		foreach(int s in new[]{-1,1})
		{
			Casement(new(.781f*s,1.086f,-.062f),X*s,.643f,.572f);
			foreach(int k in new[]{-1,1})
			{
				var foot=X*(s*.751f)+Z*(k*.591f);
				Rail(foot+Y*.219f,foot+Y*1.653f,.109f,.119f,Spruce);
				if (!far)
				{
					Block(foot+Y*.33f,new(.151f,.177f,.164f),Patina);
					Block(foot+Y*1.505f,new(.171f,.156f,.164f),Brass,Finish.Brass);
				}
			}
			if (far) continue;
			Casement(new(s*.522f,1.026f,-.636f),-Z,.235f,.716f);
			Ivy(new(.782f*s,.262f,.626f),new(.79f*s,1.582f,.621f),.071f,8);
		}
		TowerDoor(-Z*.645f+Y*.141f,-1);
		BloomGlass();
		Block(new(0,.379f,.721f),new(1.457f,.602f,.412f),Patina);
		Block(new(0,.615f,.725f),new(1.67f,.073f,.562f),Spruce);
		Block(new(0,1.095f,.536f),new(1.384f,.991f,.08f),Window,Finish.Glass);
		if (!far)
		{
			for(int i=-3;i<=3;i++)
			{
				Block(new(.185f*i,.363f,.939f),new(.164f,.382f,.057f),Tint(Spruce));
				var tag=new Vector3(.185f*i,.369f,.974f);
				Gem(tag,new(.061f,.142f,.018f),Patina,Finish.Iron);
				Gem(tag+Z*.013f,new(.043f,.064f,.021f),Brass,Finish.Brass);
			}
			Block(new(0,.138f,.937f),new(1.519f,.072f,.085f),Beam);
			for(int k=-2;k<=2;k++)
				Block(new(.331f*k,1.061f,.573f),new(.036f,.963f,.049f),Spruce);
			Block(new(0,1.29f,.575f),new(1.366f,.044f,.054f),Spruce);
		}
		FlowerStand(new(0,.654f,.801f));
		Canopy(new(0,1.736f,.589f),1.72f,.496f,.184f,new("d44160"));
	}
}
