using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private const float Span=2.165064f;
	private static readonly Color Chestnut=new("854629"), OakGold=new("d7944d"),
		Copper=new("ac542d"), Spruce=new("28574f"), Patina=new("459481"),
		Lemon=new("ffe481"), Petals=new("f66462");

	// Sun and river reflections brighten the timber considerably. Use
	// the mill's darker oak and vary the stain between individual boards.
	private Color OiledPlank(int i) => Tint(Honey.Lerp(Beam,.209f+Wave(i,4)*.36f),.085f);

	private void TimberPath(bool link)
	{
		int count=link?7:6;
		for (int i=0;i<count;i++)
		{
			float z=link?Span*.5f+(i-3)*.199f:(i-2.5f)*.194f;
			float w=link?.46f: .672f-Abs(z)*.54f;
			float h=(link?.041f+.014f*Sin(Pi*i/6):.067f)+Wave(i,2)*.003f;
			var o=Z*z+Y*h;
			Rail(o-X*(w+Range(-.03f,.03f)),o+X*(w+Range(-.03f,.03f)),
				.182f,.083f,OiledPlank(i),Y);
			if (far) continue;
			foreach (int s in new[]{-1,1})
			{
				var at=o+X*s*(w-.094f);
				Rod(at+Y*.037f,at+Y*.049f,.021f,Oxide,Finish.Iron,6);
			}
		}
		foreach (int s in new[]{-1,1})
		{
			var o=X*s*.285f+Y*.012f;
			Rail(o+Z*(link?.335f:-.571f),o+Z*(link?Span-.335f:.571f),.106f,.086f,Beam,Y);
		}
	}

	// A flush oak insert at a three-way seam, with six small pieces
	// of marquetry. Reuse the same grain and stain as the joined boards.
	private void DeckJoint()
	{
		const float height=.112f;
		Rod(Y*.021f,Y*height,.439f,far?Wood:Beam,Finish.Oak,6);
		for (int i=0;i<6;i++)
		{
			var tip=X.Rotated(Y,i*Pi/3);
			var next=X.Rotated(Y,(i+1)*Pi/3);
			var centre=Y*(height+.004f);
			var outwards=(tip+next).Normalized();
			if (far)
			{
				Polygon(new[]{centre,centre+.255f*tip,centre+.255f*next},Y,
					i%2==0?Honey:Beam);
				continue;
			}
			var start=Y*height;
			var up=centre;
			Face(start+tip*.439f,start+next*.439f,up+next*.409f,up+tip*.409f,
				outwards+Y,Tint(Wood));
			Polygon(new[]{up,up+tip*.409f,up+next*.409f},Y,OiledPlank(i));
			// Joined rhombi form a rosette with the grain along each ray.
			var o=up+.0025f*Y;
			var left=o+tip*.14f;
			var right=o+next*.14f;
			var leaf=o+outwards*.285f;
			Polygon(new[]{o,leaf,left},Y,Honey.Lightened(.11f));
			Polygon(new[]{o,leaf,right},Y,Honey.Darkened(.12f));
			if (i%2==0)
			{
				var nail=tip*.335f;
				Rod(nail+Y*.114f,nail+Y*.121f,.022f,Oxide,Finish.Iron,6);
			}
		}
	}

	private void Picket(bool link)
	{
		if (!link)
		{
			Rock(new(0,.079f,0),new(.373f,.281f,.384f),Slate);
			Rail(-Y*.045f,Y*1.126f,.207f,.211f,Hazel);
			Block(Y*1.098f,new(.265f,.044f,.257f),Chestnut);
			Block(Y*1.149f,new(.273f,.071f,.279f),OakGold);
			Gem(Y*1.19f,new(.172f,.135f,.172f),Pine,Finish.Oak);
			if (!far)
			{
				foreach (float h in new[]{.198f,.928f})
					Block(Y*h,new(.221f,.056f,.222f),Iron,Finish.Iron);
				Rosette(X*.173f,.288f,6,Herb,Finish.Leaf);
				Rosette(-X*.129f,.267f,7,GrassBlade,Finish.Leaf);
			}
			return;
		}
		foreach (float h in new[]{.32f,.734f})
			Rail(Y*h,Y*h+Z*Span,.092f,.105f,Chestnut,X);
		for (int i=1;i<=7;i++)
		{
			var root=X*.074f+Z*(i*Span/8);
			var top=root+Y*(.906f+.059f*Wave(i));
			var tint=Tint(OakGold,.193f);
			Rail(root+Y*.14f,top,.168f,.072f,tint,X);
			var edge=Z*.084f;
			foreach (int s in new[]{-1,1})
			{
				Vector3 d=X*s*.036f;
				Polygon(new[]{top+edge+d,top-edge+d,top+d+Y*.113f},X*s,tint,Finish.Oak);
				Face(top+edge*s+d,top+edge*s-d,top+Y*.113f-d,top+Y*.113f+d,Y,Pine);
			}
			if (far) continue;
			foreach (float h in new[]{.32f,.734f})
				Rod(root+Y*h,root+Y*h+X*.043f,.021f,Oxide,Finish.Iron,6);
		}
	}

	private void Topiary(bool link)
	{
		var tone=new Color("447c39");
		if (!link)
		{
			Rod(-Y*.045f,Y*1.448f,.091f,Beam,Finish.Oak,far?4:9);
			Cloud(Y*.463f,new(.532f,.539f,.497f),tone,Finish.Leaf,3);
			Cloud(Y*.86f,new(.496f,.421f,.469f),Herb,Finish.Leaf,1);
			Cloud(Y*1.256f,new(.453f,.414f,.454f),GrassBlade,Finish.Leaf,2);
		}
		else
		{
			for (int i=0;i<4;i++)
			{
				var o=Z*(.544f+i*.361f);
				var green=tone.Lerp(Herb,Wave(i)*.526f);
				Cloud(o+Y*.493f,new(.356f,.571f,.451f),green,Finish.Leaf,5+i);
				Cloud(o+Y*.909f,new(.34f,.384f,.367f),green.Lightened(.089f),Finish.Leaf,1+i);
			}
		}
		if (far) return;
		for (int i=0;i<14;i++)
		{
			var d=link ? (i%2==0?X:-X) : Radial(i*Spiral);
			var bud=link ? d*.385f+Z*(.467f+.101f*i) : d*.536f;
			bud+=Y*(.491f+.573f*Wave(i));
			Corolla(bud,d+Y*.44f,5,.074f,.033f,.021f,Pearl,i,Finish.Petal);
			Gem(bud+d*.018f,Vector3.One*.025f,PeachGold,Finish.Bloom);
		}
	}

	private void FairyLights(bool link)
	{
		if (!link)
		{
			Rock(Y*.102f,new(.382f,.295f,.36f),Slate);
			Rod(Y*.159f,Y*2.166f,.074f,Hazel,Finish.Oak,far?6:11);
			foreach (float h in new[]{.262f,1.959f,2.117f})
				Rod(Y*h,Y*(h+.061f),.094f,Oxide,Finish.Iron,far?5:12);
			Orb(Y*2.226f,new(.147f,.157f,.147f),Window,Finish.Bulb,far?6:12,far?3:6);
			Rod(Y*2.354f,Y*2.391f,.095f,Brass,Finish.Brass,far?6:12);
			Gem(Y*2.391f,new(.082f,.11f,.082f),Copper,Finish.Brass);
			if (far) return;
			Ivy(Y*.219f,Y*1.854f,.087f,15);
			Rosette(-Z*.148f,.458f,8,Green,Finish.Leaf);
			return;
		}
		Vector3 Rope(float t) => Z*(Span*t)+Y*(2.013f-.226f*Sin(t*Pi));
		int steps=far?10:20;
		for (int i=0;i<steps;i++)
		{
			float t=i/(float)steps;
			Twig(Rope(t),Rope((i+1f)/steps),.014f,.014f,Oxide,Finish.Cable,far?3:6);
		}
		var glass=new Color[]{Window,new("ff966e"),new("88e2bd"),Lemon};
		for (int i=1;i<=9;i++)
		{
			var a=Rope(i*.1f);
			var b=a-Y*(i%2==0?.098f:.067f);
			Twig(a,b,.021f,.031f,Iron,Finish.Cable,far?3:6);
			Orb(b-Y*.057f,new(.08f,.095f,.08f),glass[i%4],Finish.Bulb,far?6:9,far?3:5);
			if (!far)
			{
				Blade(a,X*.078f-Y*.063f+Z*.047f,.035f,X+Y,Herb,Finish.Cable,.017f);
				Blade(a,-X*.073f-Y*.068f-Z*.083f,.044f,-X+Y,GrassBlade,Finish.Cable,.017f);
			}
		}
	}

	// Wrap a stem around a column and turn leaves towards the sun. Ivy and
	// bulbs are part of the same mesh as their support and move in the shader.
	private void Ivy(Vector3 from,Vector3 to,float radius,int steps)
	{
		Vector3 Point(int i)=>from.Lerp(to,i/(float)steps)+Radial(i*.844f)*radius;
		for (int i=0;i<steps;i++)
		{
			var p=Point(i);
			Twig(p,Point(i+1),.012f,.011f,Jade,Finish.Leaf,4);
			var d=Radial(i*.844f);
			for (int j=-1;j<=1;j+=2)
				Blade(p,d.Rotated(Y,j*.473f)*.159f-Y*.163f,.077f,d+Y,Tint(Herb,.27f),Finish.Leaf,.046f);
			if (i%4==0)
				Corolla(p+d*.099f,d+Y*.32f,5,.096f,.051f,.029f,Tint(Petals),i,Finish.Petal);
		}
	}
}
