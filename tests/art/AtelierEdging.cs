using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// A strip follows one side of a bed. X runs along the edge, Z points
	// outwards. Keep the low fixtures below a walker's knee and the roots
	// just under the undulating ground shared with the island's grass.
	private void Edging(GardenRim rim)
	{
		switch (rim)
		{
			case GardenRim.Pebble: RiverPebbles(); break;
			case GardenRim.Wicker: Wattle(); break;
			case GardenRim.Timber: LogRoll(); break;
			case GardenRim.Light: CandleJar(); break;
			default: Wildflowers(rim); break;
		}
	}

	private void Wildflowers(GardenRim kind)
	{
		bool oat=kind==GardenRim.Feather, clover=kind==GardenRim.Clover;
		bool snow=kind==GardenRim.Chickweed, cup=kind==GardenRim.Crocus;
		int n=far ? 4 : oat ? 8 : 6;
		for (int i=0;i<n;i++)
		{
			float u=i/(n-1f), angle=i*Spiral+.723f;
			_part=u;
			var root=X*Lerp(-.494f,.494f,u)+Z*(.053f*Sin(angle*1.72f))-Y*.032f;
			float h=(oat ? .407f : cup ? .258f : snow ? .224f : .261f)*(.762f+.296f*Wave(i,1));
			var axis=(Y+Radial(angle)*.207f).Normalized();
			var tip=root+axis*h;
			Twig(root,tip,.014f,.0093f,Herb,n:far?3:4);
			int leaves=far ? 4 : 7;
			for (int k=0;k<leaves;k++)
			{
				var side=Radial(angle+k*Spiral);
				Color tone=Jade.Lerp(oat?new("c9be5b"):SpringLeaf,.23f+Wave(k+i)*.59f);
				if (clover)
				{
					var start=root+Y*(.089f+.036f*Wave(i+k));
					var at=start+side*.068f;
					if (!far)
					{
						Twig(root,at,.008f,.006f,Herb,n:3);
						for (int j=0;j<3;j++)
						{
							var outwards=side.Rotated(Y,j*Tau/3);
							Blade(at,outwards*.061f+Y*.037f,.031f,Y,tone,bow:.013f,simple:true);
						}
					}
					else Blade(start,side*.138f+Y*.033f,.052f,Y,tone,bow:.027f);
				}
				else
				{
					float width=oat || cup ? .021f : .041f;
					float rise=(oat ? .293f : cup ? .215f : .14f)*(.65f+.45f*Wave(k));
					Blade(root,side*(.087f+.052f*Wave(k+2))+Y*rise,width,Y-side*.27f,tone,
						bow:.013f+(oat?.029f:.007f));
				}
			}
			if (oat)
			{
				var top=tip+axis*.107f;
				if (far)
				{
					Gem(tip+axis*.033f,new(.035f,.09f,.033f),new("efc56c"),Finish.Flower);
				}
				else
				{
					Twig(tip,top,.011f,.004f,new("d1aa55"),Finish.Flower,3);
					for (int k=0;k<8;k++)
					{
						var p=tip-axis*.031f+axis*(k*.0173f);
						var side=Radial(k*Spiral);
						Blade(p,axis*.055f+side*(.037f-.0026f*k),.0165f,side,
							Tint(k<4 ? new("d2984b") : new("ffdb83")),Finish.Flower,.006f);
					}
				}
			}
			else if (clover)
			{
				var bud=tip+Y*.025f;
				var pink=Tint(new("d95787"));
				if (far) Gem(bud,new(.079f,.091f,.074f),pink,Finish.Flower);
				else
				{
					Orb(bud,new(.058f,.067f,.058f),pink,Finish.Flower,6,3);
					for (int k=0;k<8;k++)
						Gem(bud+Radial(k*Spiral)*.043f+Y*(.052f-k*.01f),
							new(.024f,.031f,.024f),Tint(k<5 ? CherryBlush : pink),Finish.Flower);
				}
			}
			else
			{
				Color colour=snow ? Pearl : cup ? new(i%3==0?"dba1f9":"a264d6") : new(i%2==0?"488cff":"7ebffd");
				Corolla(tip,axis,snow?5:6, .091f,cup?.041f:.027f,cup?.108f:.024f,
					colour,angle,notch:snow?.264f:0);
				var core=tip+axis*(cup?.064f:.012f);
				if (far) Gem(core,new(.027f,.033f,.027f),Window,Finish.Pollen);
				else
				{
					Orb(core,new(.023f,cup?.031f:.024f,.023f),cup?new("ffad3d"):new("ffcc4f"),Finish.Pollen,5,3);
					if (cup)
						Corolla(tip,axis,3,.049f,.035f,.096f,colour.Lightened(.161f),angle+.52f);
					else
						for (int k=0;k<4;k++)
							Gem(core+Radial(k*Pi/2)*.017f+Y*.019f,Vector3.One*.008f,Trim,Finish.Pollen);
				}
			}
		}
		_part=0;
	}

	private void RiverPebbles()
	{
		for (int i=0;i<6;i++)
		{
			_part=i*.2f;
			var o=X*(i*.191f-.4775f)+Y*.037f+Z*Sin(i*3.57f)*.037f;
			var shade=new Color("76848a").Lerp(new("daccad"),Wave(i));
			float h=.084f+Wave(i+2)*.07f;
			Orb(o,new(.113f,h,.077f+.019f*Wave(i+1)),shade,Finish.Stone,far?5:7,far?3:5,.072f);
			if (far) continue;
			Orb(o+Z*.069f+X*.087f,new(.049f,.052f,.059f),Tint(Limestone),Finish.Stone,5,3);
			if (i!=2 && i!=4) continue;
			for (int k=0;k<4;k++)
			{
				var side=Radial(k*Spiral);
				Blade(o-Z*.065f,side*.083f+Y*.151f,.018f,Y,Tint(Herb),bow:.012f);
			}
		}
		_part=0;
	}

	private void Wattle()
	{
		// Willow branches alternate in front of and behind the uprights.
		const float span=1.162f;
		for (int i=0;i<4;i++)
		{
			float x=span*((i+.5f)*.25f-.5f);
			_part=.5f+x/span;
			var o=X*x+Z*(i%2==0?.02f:-.02f);
			Rod(o-Y*.063f,o+Y*(.269f+Wave(i)*.047f),.048f,Tint(Hazel),Finish.Oak,far?4:8);
			if (!far)
			{
				var tip=o+Y*(.269f+Wave(i)*.047f);
				Rod(tip,tip+Y*.004f,.041f,Tint(Trim),Finish.Oak,7);
				Binding(o+Y*.223f);
			}
		}
		if (far)
		{
			foreach (int r in new[]{0,1,2}) Block(Y*(.045f+.071f*r),new(span,.056f,.092f),r==1?Honey:Pine);
			return;
		}
		for (int row=0;row<5;row++)
		{
			Color wood=row%2==0 ? Pine : Honey;
			Vector3 Edge(int i)
			{
				float t=i/16f;
				return X*span*(t-.5f)+Z*((row%2==0?1:-1)*.067f*Sin(t*Tau*2))+
					Y*(.032f+row*.046f+.008f*Sin(t*Pi*3+row*.79f));
			}
			for (int i=0;i<16;i++)
			{
				_part=(i+.5f)/16;
				Twig(Edge(i)-X*.006f,Edge(i+1)+X*.006f,.021f,.02f,Tint(wood),Finish.Oak,4);
			}
		}
		_part=0;
	}

	private void Binding(Vector3 o)
	{
		for (int i=0;i<2;i++)
			Rod(o+Y*(i*.019f),o+Y*(i*.019f+.014f),.052f,Tint(Cream),Finish.Twine,6);
	}

	private void LogRoll()
	{
		for (int i=0;i<7;i++)
		{
			_part=i/6f;
			var p=X*((i-3)*.164f)+Z*(.021f*Sin(i*3.98f));
			var end=p+Y*(.194f+.085f*Wave(i));
			var shade=Tint(i%2==0 ? Honey : Wood);
			Rod(p-Y*.065f,end,.087f,shade,Finish.Oak,far?5:10);
			if (far) continue;
			Rod(end,end+Y*.004f,.074f,Tint(Trim),Finish.Oak,9);
			Rod(end+Y*.004f,end+Y*.007f,.046f,Tint(Pine),Finish.Oak,7);
			Rod(end+Y*.007f,end+Y*.01f,.033f,Tint(Trim),Finish.Oak,7);
			Gem(end-Y*.064f+Z*.084f,new(.017f,.017f,.009f),Iron,Finish.Iron);
		}
		_part=0;
	}

	private void CandleJar()
	{
		var p=Y*.107f;
		_part=.5f;
		// The warm glass rests on a little hammered saucer.
		Rod(-Y*.048f,p,.118f,Slate,Finish.Stone,far?5:9);
		Rod(p,p+Y*.031f,.132f,Oxide,Finish.Iron,far?5:10);
		Rod(p+Y*.031f,p+Y*.186f,.093f,new("ffc666"),Finish.Lamp,far?6:11);
		Rod(p+Y*.182f,p+Y*.204f,.106f,Brass,Finish.Iron,far?6:10);
		Gem(p+Y*.21f,new(.051f,.071f,.051f),Cream,Finish.Flame);
		if (!far) for (int j=0;j<4;j++)
		{
			var pin=p+Radial(j*Pi*.5f+.31f)*.094f;
			Twig(pin+Y*.024f,pin+Y*.194f,.009f,.009f,Brass,Finish.Iron,4);
		}
		foreach (int s in new[]{-1,1})
		{
			for (int j=0;j<2;j++)
			{
				_part=.5f+s*(.216f+.215f*j);
				var o=X*(s*(.226f+j*.225f))+Y*.026f+Z*(.042f-j*.046f);
				var size=new Vector3(.136f,j==0?.103f:.079f,.084f);
				if (far) Gem(o,size,Tint(Limestone),Finish.Stone);
				else
				{
					Orb(o,size,Tint(Limestone),Finish.Stone,7,4);
					for (int k=0;k<4;k++)
						Blade(o+X*.089f,Radial(k*Spiral)*.066f+Y*(.102f+.047f*Wave(k)),
							.022f,Y,Tint(Jade.Lerp(SpringLeaf,.35f)),bow:.017f);
				}
			}
		}
		_part=0;
	}
}
