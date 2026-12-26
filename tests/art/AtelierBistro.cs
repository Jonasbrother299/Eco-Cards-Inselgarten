using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// Three independently animated orders. Each starts at the same local
	// centre in the counter version as it does on its saucer at the table.
	private void Pastry(Vector3 o)
	{
		DisplayItem(0,o);
		const Finish food=Finish.Goods;
		var butter=new Color("f5ac51");
		var raspberry=new Color("d42949");
		Rod(o,o+Y*.018f,.161f,Pearl,food,far?7:22);
		if (far)
		{
			Orb(o+Y*.078f,new(.118f,.081f,.097f),butter,food,5,3);
			Gem(o+Y*.162f,new(.048f,.041f,.048f),raspberry,food);
			EndItem();
			return;
		}
		Twig(o+Y*.012f,o+Y*.029f,.15f,.168f,SeaGlaze,food,22);
		Twig(o+Y*.018f,o+Y*.029f,.14f,.168f,CanvasWhite,food,22);
		// Golden sponge, raspberry filling and a layer of vanilla cream.
		var left=o+new Vector3(-.119f,0,-.076f);
		var right=o+new Vector3(-.047f,0,.129f);
		var point=o+new Vector3(.134f,0,-.043f);
		void Layer(float h,float top,Color tone)
		{
			var y=Y*h;
			var v=Y*top;
			Face(left+y,right+y,right+v,left+v,-X,tone,food);
			Face(right+y,point+y,point+v,right+v,Z,tone,food);
			Face(point+y,left+y,left+v,point+v,-Z,tone,food);
			Polygon(new[]{left+v,right+v,point+v},Y,tone,food);
		}
		Layer(.018f,.061f,butter);
		Layer(.061f,.081f,raspberry);
		Layer(.081f,.097f,Pearl);
		Layer(.097f,.129f,butter);
		Layer(.129f,.143f,Pearl);
		for (int k=0;k<4;k++)
			Orb(left.Lerp(right,.122f+k*.25f)+X*.024f+Y*.147f,new(.027f,.032f,.029f),Pearl,food,8,3,.214f);
		for (int j=0;j<3;j++)
		{
			var berry=o+Y*.168f+Radial(1.634f+Tau*j/3)*.033f;
			Orb(berry,new(.034f,.036f,.033f),raspberry,food,8,4);
			Blade(berry+Y*.026f,Radial(j*2.35f)*.033f+Y*.016f,.017f,Y,Herb,food,.006f,true);
		}
		EndItem();
	}

	private void Lemonade(Vector3 o)
	{
		DisplayItem(1,o);
		const Finish food=Finish.Goods;
		var ice=new Color("cbf6e8");
		var lemon=new Color("fff060");
		var juice=new Color("ffac2b");
		var top=o+Y*.274f;
		Twig(o,top,.062f,.082f,juice,food,far?6:14);
		Rod(top-Y*.014f,top,.086f,ice,food,far?6:14);
		var wheel=top+X*.069f+Y*.028f;
		var normal=(Z-X*.42f+Y*.161f).Normalized();
		Rod(wheel-normal*.012f,wheel+normal*.012f,.065f,lemon,food,far?6:16);
		if (!far)
		{
			Rod(o,o+Y*.022f,.067f,ice,food,14);
			Rod(top,top+Y*.004f,.076f,lemon,food,14);
			for (int k=0;k<3;k++)
			{
				var chip=top+Radial(k*Tau/3)*.044f+Y*.006f;
				Box(chip,X.Rotated(Y,k)*.022f,Y*.019f,Z.Rotated(Y,k)*.022f,ice,food);
			}
			// Pith and radial wedges face out into the street.
			Rod(wheel-normal*.013f,wheel+normal*.013f,.056f,Pearl,food,16);
			var centre=wheel+normal*.014f;
			var ray=normal.Cross(X).Normalized();
			for (int k=0;k<8;k++)
			{
				var a=ray.Rotated(normal,k*Pi*.25f+.063f);
				var b=ray.Rotated(normal,(k+1)*Pi*.25f-.063f);
				Face(centre+a*.009f,centre+a*.051f,centre+b*.051f,centre+b*.009f,normal,juice,food);
			}
			Rod(top-X*.019f-Y*.023f,top-X*.053f+Y*.11f,.008f,CanvasRed,food,5);
			Rod(top-X*.053f+Y*.11f,top-X*.083f+Y*.118f,.008f,CanvasRed,food,5);
		}
		EndItem();
	}

	private void MintTea(Vector3 o)
	{
		DisplayItem(2,o);
		const Finish food=Finish.Goods;
		var top=o+Y*.151f;
		Rod(o,o+Y*.018f,.127f,SeaGlaze,food,far?6:16);
		Twig(o+Y*.013f,top,.057f,.095f,Pearl,food,far?6:16);
		Rod(top-Y*.008f,top,.096f,Honey,food,far?6:16);
		if (!far)
		{
			Twig(o+Y*.034f,o+Y*.044f,.064f,.067f,SeaGlaze,food,16);
			Twig(o+Y*.132f,top,.091f,.098f,SeaGlaze,food,16);
			Twig(top,top-Y*.004f,.098f,.088f,Pearl,food,16);
			Hoop(o+X*.09f+Y*.091f,.051f,.017f,.034f,Pearl,food,10,-1.906f,1.779f);
			for (int i=0;i<3;i++)
				Blade(top+Y*.003f,Radial(1.9f*i)*.082f+Y*.028f,.03f,Y,Herb,food,.009f);
			// Pin the first ring of each wisp to the surface of the tea.
			for (int i=0;i<2;i++)
			{
				var start=top+X*(i==0?-.029f:.033f);
				var mid=start+Y*.077f+Z*.01f;
				Twig(start,mid,.004f,.008f,CanvasWhite,Finish.Steam,4);
				Twig(mid,mid+Y*(.082f+i*.052f),.008f,.001f,Pearl,Finish.Steam,4);
			}
		}
		EndItem();
	}

	private void BistroChair(int s)
	{
		var seat=Z*(s*.729f)+Y*.439f;
		var outward=Z*s;
		var frame=new Color("344144");
		foreach(int j in new[]{-1,1})
		{
			var side=seat+X*(j*.199f);
			var joint=side-Y*.046f;
			foreach(int end in new[]{-1,1})
			{
				var foot=side-Y*.462f+Z*(.198f*end)+X*(j*.034f);
				var top=joint+Z*(.144f*end);
				Rod(foot,top,.026f,frame,Finish.Iron,far?4:7);
				if (!far) Rod(foot,foot+Y*.062f,.034f,Brass,Finish.Brass,7);
			}
			var rear=joint+outward*.152f;
			var head=side+Y*.582f+outward*.225f;
			Rod(rear,head,.027f,Honey,Finish.Oak,far?4:7);
			if (!far)
			{
				Orb(head,new(.04f,.039f,.04f),Brass,Finish.Brass,7,3);
				Rod(side-Y*.262f-Z*.173f,side-Y*.262f+Z*.173f,.017f,frame,Finish.Iron,5);
				Rod(side-Y*.262f-outward*.172f,side-Y*.054f+outward*.128f,.017f,frame,Finish.Iron,5);
			}
		}
		Rod(seat-Y*.051f,seat,.279f,Chestnut,Finish.Oak,far?8:16);
		Orb(seat+Y*.017f,new(.267f,.053f,.243f),CanvasRed,Finish.Awning,far?7:18,far?2:4);
		// The bent back wraps around the seat rather than cutting straight
		// across the frame. Narrow spindles leave the view through it open.
		Vector3 Crest(float v) => seat+X*(v*.226f)+Y*(.64f-.068f*v*v)+outward*(.271f-.058f*v*v);
		int n=far?4:9;
		for (int i=0;i<n;i++)
		{
			var a=Crest(-1+2f*i/n);
			var b=Crest(-1+2f*(i+1)/n);
			var c=(a+b)*.5f-Y*.043f;
			Box(c,(b-a)*.514f,Y*.049f,outward*.025f,Honey);
			if (far) continue;
			Rod(a,b,.017f,Brass,Finish.Brass,6);
		}
		if (far) return;
		var arc=seat+Y*.295f+outward*.223f;
		for (int i=-2;i<=2;i++)
			Rod(arc+X*(i*.076f)-Y*.04f,Crest(i*.333f)-Y*.079f,.014f,Honey,Finish.Oak,6);
		Rail(arc-X*.212f-Y*.04f,arc+X*.212f-Y*.04f,.049f,.073f,Chestnut);
	}

	private void BistroTable()
	{
		BistroChair(1);
		BistroChair(-1);
		var top=Y*.765f;
		Rod(-Y*.028f,Y*.086f,.299f,Dark,Finish.Iron,far?7:16);
		Twig(Y*.082f,Y*.187f,.233f,.078f,Dark,Finish.Iron,far?7:16);
		Rod(Y*.106f,top-Y*.031f,.075f,Dark,Finish.Iron,far?6:12);
		if (!far)
		{
			foreach(float h in new[]{.091f,.209f,.559f,.679f})
				Rod(Y*h,Y*(h+.024f),.091f,Brass,Finish.Brass,12);
			Twig(Y*.567f,top,.075f,.296f,Dark,Finish.Iron,16);
			Rod(top-Y*.076f,top-Y*.007f,.492f,Honey,Finish.Oak,23);
		}
		_part=2;
		int n=far?18:54;
		Vector3 Skirt(float a,float u)
		{
			float fold=Cos(a*9);
			return top+Radial(a)*(.498f+u*(.038f+.032f*fold))-Y*(u*(.196f+.05f*fold));
		}
		for (int i=0;i<n;i++)
		{
			float a=Tau*i/n,b=Tau*(i+1)/n;
			var p=Skirt(a,0);
			var q=Skirt(b,0);
			Polygon(new[]{top,p,q},Y,CanvasRed,Finish.Awning);
			Face(p,q,Skirt(b,.879f),Skirt(a,.879f),Radial(a),CanvasRed,Finish.Awning);
			Face(Skirt(a,.879f),Skirt(b,.879f),Skirt(b,1),Skirt(a,1),Radial(a),CanvasWhite,Finish.Cloth);
		}
		_part=0;
		var bud=top+Z*.312f;
		Orb(bud+Y*.094f,new(.074f,.097f,.074f),SeaGlaze,Finish.Brass,far?5:12,far?2:5);
		Rod(bud+Y*.103f,bud+Y*.221f,.035f,SeaGlaze,Finish.Brass,far?4:8);
		var head=bud+Y*.343f+X*.043f;
		Twig(bud+Y*.199f,head,.01f,.007f,Jade,Finish.Oak,4);
		Orb(head,new(.059f,.062f,.059f),CherryBlush,Finish.Bloom,far?5:12,far?2:4,.124f);
		if (!far)
		{
			Rod(bud+Y*.194f,bud+Y*.214f,.039f,Brass,Finish.Brass,9);
			Blade(bud+Y*.228f,-X*.108f+Y*.07f,.033f,Z,Jade,Finish.Leaf,.027f);
			var fold=top+Z*.019f-X*.349f+Y*.01f;
			Block(fold,new(.095f,.016f,.232f),Pearl,Finish.Cloth);
			Rod(fold-Z*.094f+Y*.012f,fold+Z*.035f+Y*.021f,.01f,Brass,Finish.Brass,7);
			Orb(fold+Z*.056f+Y*.023f,new(.03f,.012f,.042f),Brass,Finish.Brass,7,3);
		}
		Pastry(top-Z*.218f-X*.073f);
		Lemonade(top+Z*.082f-X*.193f);
		MintTea(top+Z*.007f+X*.226f);
	}
}
