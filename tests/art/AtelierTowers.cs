using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private static readonly Color Limewash=new("ffe8ba"), Vermilion=new("ca3826"),
		SlateBlue=new("335165"), Canvas=new("fff2cc");

	// Turn a single course of the tower. Wall, projecting mouldings and
	// roof have separate colours but keep the same meridians between them.
	private void Course(Vector3 o,float y,float a,float top,float b,Color c,Finish finish,int count=16)
	{
		int n=far?8:count;
		for (int i=0;i<n;i++)
		{
			var u=Radial(Tau*(i-.5f)/n);
			var v=Radial(Tau*(i+.5f)/n);
			var normal=(u+v).Normalized()*(top-y)+Y*(a-b);
			Face(o+u*a+Y*y,o+v*a+Y*y,o+v*b+Y*top,o+u*b+Y*top,normal,
				Tint(c,finish==Finish.Plaster?.035f:.078f),finish);
		}
	}

	private void RoofCap(Vector3 o,float baseY,float peak,float radius,Color colour)
	{
		Course(o,baseY-.077f,radius*.702f,baseY-.04f,radius*.999f,Deep,Finish.Oak);
		Course(o,baseY-.04f,radius*.999f,baseY,radius,Beam,Finish.Oak);
		int rows=far?2:6;
		for (int i=0;i<rows;i++)
		{
			float r=1-(float)i/rows;
			float a=radius*(.07f+.93f*r*r);
			float b=radius*(.07f+.93f*(r-1f/rows)*(r-1f/rows));
			float y=Lerp(peak,baseY,r), end=y+(peak-baseY)/rows;
			Course(o,y,a,end,b*(far?1f:.822f),colour.Lerp(Tile,.25f*r),Finish.Tile);
			if (!far)
				Course(o,end-.024f,b*.78f,end,b,colour.Darkened(.224f),Finish.Tile);
		}
		Rod(o+Y*(peak-.042f),o+Y*(peak+.109f),.055f,Oxide,Finish.Iron,far?4:9);
		Orb(o+Y*(peak+.108f),new(.073f,.091f,.073f),Brass,Finish.Brass,far?5:10,far?3:5);
	}

	private void TowerDoor(Vector3 foot,int s)
	{
		// Slightly recessed arch with sawn fanlight, lintel and strap hinges.
		var o=foot+Y*.736f;
		Block(foot+Y*.342f,new(.584f,.791f,.133f),Beam);
		Block(foot+Y*.346f+Z*s*.069f,new(.448f,.774f,.037f),Spruce);
		Rod(o-Z*s*.073f,o+Z*s*.062f,.289f,Beam,Finish.Oak,far?8:18);
		Rod(o+Z*s*.042f,o+Z*s*.094f,.222f,Window,Finish.Glass,far?7:16);
		Block(o-Y*.108f+Z*s*.103f,new(.475f,.237f,.032f),Spruce);
		Block(o+Z*s*.11f,new(.537f,.045f,.058f),Honey);
		Block(foot+Y*.013f+Z*s*.115f,new(.669f,.108f,.399f),Limestone,Finish.Stone);
		if (far) return;
		Hoop(o+Z*s*.085f,.292f,.043f,.068f,OakGold,Finish.Oak,18,0,Pi);
		foreach (int side in new[]{-1,1})
		{
			Block(foot+X*.264f*side+Y*.37f+Z*s*.094f,new(.075f,.77f,.063f),Honey);
			Rail(o+Z*s*.123f,o+Y*.179f+X*side*.124f+Z*s*.124f,.023f,.019f,Beam);
		}
		for (int i=0;i<6;i++)
		{
			var a=foot+X*(i-2.5f)*.072f+Z*s*.118f;
			Rail(a,a+Y*.708f,.069f,.024f,Tint(Spruce));
		}
		foreach (float h in new[] {.21f,.54f})
		{
			var hinge=foot+Y*h+Z*s*.137f-X*.188f*s;
			Block(hinge,new(.156f,.051f,.029f),Oxide,Finish.Iron);
			Gem(hinge+Z*s*.018f+X*.04f*s,new(.019f,.019f,.013f),Brass,Finish.Brass);
		}
		Orb(foot+Y*.371f+Z*s*.163f+X*.143f*s,new(.036f,.036f,.041f),Brass,Finish.Brass);
	}

	private void Port(Vector3 o,Vector3 d,float r)
	{
		var u=Y.Cross(d);
		Rod(o-d*.087f,o+d*.018f,r*1.247f,Beam,Finish.Oak,far?6:14);
		Rod(o+d*.013f,o+d*.035f,r,Window,Finish.Glass,far?6:14);
		if (far) return;
		foreach (var bar in new[]{Y,u})
		{
			Box(o+d*.048f,bar*r*1.062f,bar.Cross(d)*.016f,d*.02f,Chestnut);
			for (int i=-1;i<=1;i+=2)
				Gem(o+bar*i*r*1.117f+d*.026f,new(.019f,.019f,.019f),Brass,Finish.Brass);
		}
	}

	private void MillFlour()
	{
		var board=new Vector3(.82f,.324f,.161f);
		Block(board-Y*.065f,new(.327f,.118f,.622f),OakGold);
		Block(board-Y*.204f,new(.273f,.263f,.546f),Chestnut);
		if (!far)
		{
			for(int i=-1;i<=1;i++)
			{
				Block(board-Y*.049f+Z*(i*.202f),new(.373f,.092f,.193f),Tint(Honey));
				Block(board-Y*(.183f+i*.093f)+X*.137f,new(.038f,.085f,.561f),Tint(Beam));
			}
		}
		DisplayItem(0,board);
		const Finish flour=Finish.Goods;
		var canvas=new Color("d0955d");
		foreach(int s in new[]{-1,1})
		{
			var basePoint=board+Z*(s*.144f);
			var centre=basePoint+Y*.136f;
			var neck=basePoint+Y*(s<0?.36f:.319f)+X*.036f;
			Orb(centre,new(.157f,.169f,.145f),canvas,flour,far?6:11,far?3:6,.052f);
			Twig(centre,neck,.143f,.053f,canvas,flour,far?6:11);
			Twig(neck,neck+Y*.072f,.051f,.087f,CanvasWhite,flour,far?5:12);
			if (far) continue;
			Rod(neck-Y*.021f,neck+Y*.012f,.064f,Deep,flour,9);
			Orb(neck+Y*.069f,new(.089f,.024f,.088f),Cream,flour,12,3,.14f);
			var label=centre+X*.149f;
			Rod(label-X*.015f,label+X*.014f,.079f,Petals,flour,12);
			// A sprig of grain on the mill's red seal.
			var stem=label+X*.018f;
			Rod(stem-Y*.056f,stem+Y*.049f,.006f,Cream,flour,4);
			for (int i=0;i<5;i++)
			{
				var foot=stem+Y*(i*.017f-.031f);
				Blade(foot,Z*(i%2==0?.032f:-.032f)+Y*.027f,.013f,X,Lemon,flour,.006f,true);
			}
		}
		EndItem();
	}

	private void TowerMill()
	{
		var o=Vector3.Zero;
		Course(o,-.08f,.842f,.221f,.789f,Slate,Finish.Stone);
		Course(o,.217f,.817f,.312f,.756f,Limestone,Finish.Stone);
		Course(o,.29f,.723f,2.428f,.478f,Limewash,Finish.Plaster);
		Course(o,1.255f,.66f,1.329f,.66f,Honey,Finish.Oak);
		Course(o,2.305f,.552f,2.487f,.572f,Beam,Finish.Oak);
		TowerDoor(Z*.697f,1);
		MillFlour();
		Port(new(0,1.843f,-.574f),-Z,.172f);
		foreach (int s in new[]{-1,1})
		{
			Port(new(.572f*s,1.863f,0),X*s,.162f);
			if (!far)
			{
				Port(new(.706f*s,.845f,0),X*s,.126f);
				var p=Z*.638f+X*s*.352f;
				Rosette(p,.353f,10,Herb,Finish.Leaf);
				for (int i=0;i<5;i++)
				{
					var m=p+Radial(Spiral*i)*.142f+Y*.211f;
					Twig(p,m,.013f,.009f,Herb,Finish.Leaf,4);
					Orb(m,new(.073f,.096f,.078f),i%2==0?Petals:Window,Finish.Bloom);
				}
			}
		}
		if (!far)
		{
			for (int i=0;i<8;i++)
			{
				var d=Radial((i+.5f)*Pi/4);
				Rail(d*.643f+Y*1.274f,d*.523f+Y*2.345f,.081f,.082f,Honey,d);
				Rail(d*.531f+Y*2.154f,d*.664f+Y*2.449f,.063f,.097f,Beam,d);
			}
			for (int j=0;j<20;j++)
			{
				var d=Radial(j*Tau/20);
				Box(d*.776f+Y*.154f,d.Cross(Y)*.12f,Y*.085f,d*.051f,Tint(Limestone),Finish.Stone);
			}
		}
		RoofCap(o,2.482f,3.415f,.747f,Vermilion);
		// The spar and its four canvas panels turn together around the
		// bearing. The cloth billows between its ribs in the wind.
		var hub=Y*2.357f+Z*.869f;
		Rod(hub-Z*.473f,hub+Z*.077f,.094f,Deep,Finish.Oak,far?7:14);
		Rod(hub-Z*.062f,hub+Z*.096f,.155f,Chestnut,Finish.Rotor,far?7:14);
		Rod(hub+Z*.095f,hub+Z*.118f,.116f,Brass,Finish.Brass,far?7:14);
		for (int i=0;i<4;i++)
		{
			var d=X.Rotated(Z,i*Pi/2+.427f);
			var v=Z.Cross(d);
			const Finish frame=Finish.Rotor;
			Rail(hub,hub+d*1.415f,.065f,.081f,Beam,Z,frame);
			Rail(hub+d*.45f+v*.241f-Z*.069f,hub+d*1.403f+v*.381f-Z*.111f,.041f,.042f,Honey,Z,frame);
			Vector3 Edge(float t)=>hub+d*(.466f+.912f*t)+(v*.241f-Z*.069f)+(v*.14f-Z*.042f)*t;
			Vector3 Arm(float t)=>hub+d*(.466f+.912f*t);
			int steps=far?2:7;
			for (int k=0;k<=steps;k++)
			{
				float t=(float)k/steps;
				var a=Arm(t); var b=Edge(t);
				if (!far || k!=1)
					Rail(a-v*.058f,b+v*.042f,k%steps==0?.047f:.023f,.039f,Honey,Z,frame,false);
				if (k==steps) continue;
				float next=(float)(k+1)/steps;
				var tip=Arm(next); var end=Edge(next);
				Color c=k==steps-1?new Color("d7713e"):Canvas;
				if (far) Face(a,b,end,tip,Z,c,Finish.Sail);
				else
				{
					var rib=a.Lerp(b,.485f)+Z*.04f;
					var peak=tip.Lerp(end,.485f)+Z*.04f;
					Face(a,rib,peak,tip,Z,Tint(c),Finish.Sail);
					Face(b,rib,peak,end,Z,Tint(c),Finish.Sail);
				}
			}
		}
	}
}
