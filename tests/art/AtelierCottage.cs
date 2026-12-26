using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// Small, steep gable facing the path. The asymmetric doorway leaves room
	// for a window box. The palette and beam spacing follow the mill house.
	private void Cottage()
	{
		Rock(Y*.094f,new(1.678f,.269f,1.39f),BlueStone);
		Block(Y*.854f,new(1.521f,1.351f,1.228f),Cream,Finish.Plaster);
		foreach (int s in new[]{-1,1})
		{
			var ex=X*.739f*s;
			var ez=Z*.613f*s;
			Rail(ez+Y*.212f-X*.804f,ez+Y*.212f+X*.804f,.128f,.117f,Deep);
			Rail(ez+Y*1.482f-X*.83f,ez+Y*1.482f+X*.83f,.128f,.14f,Chestnut);
			Rail(ex+Y*.211f-Z*.681f,ex+Y*.211f+Z*.681f,.135f,.14f,Chestnut,X);
			Rail(ex+Y*1.481f-Z*.686f,ex+Y*1.481f+Z*.686f,.157f,.139f,Chestnut,X);
			Polygon(new[] {ez-X*.81f+Y*1.49f,ez+X*.81f+Y*1.49f,ez+Y*2.445f},ez,Cream,Finish.Plaster);
			foreach (int k in new[]{-1,1})
			{
				var post=ez+ex*k;
				Rail(post+Y*.182f,post+Y*1.551f,.111f,.112f,Beam);
				if (far) continue;
				Rail(ez+Y*1.504f+X*(k*.594f),ez+Y*1.87f+X*(k*.183f),.078f,.089f,Chestnut);
				Rail(post+Y*1.051f,post+Y*1.439f-Z*(s*.332f),.071f,.121f,Hazel,X);
				Rail(post+Y*.226f,post+Y*.551f-Z*(s*.299f),.074f,.121f,Hazel,X);
				Rod(post+Y*1.473f-Z*.061f*s,post+Y*1.473f+Z*.088f*s,.026f,Brass,Finish.Brass,7);
			}

			// A casement window on either side under the overhanging eave.
			var window=ex+X*.049f*s+Y*.846f;
			Block(window,new(.061f,.697f,.623f),Deep);
			Block(window+X*.039f*s,new(.026f,.559f,.48f),Window,Finish.Glass);
			Block(window+X*.061f*s,new(.046f,.592f,.052f),Beam);
			Block(window+X*.056f*s,new(.043f,.071f,.568f),Beam);
			if (!far)
			{
				Block(window-Y*.366f,new(.26f,.068f,.769f),Hazel);
				foreach (int k in new[]{-1,1})
				{
					var p=window+Z*.453f*k;
					Block(p,new(.082f,.695f,.238f),Patina);
					for (int i=0;i<6;i++) Block(p+X*.038f*s+Y*(i*.098f-.273f),new(.042f,.067f,.207f),Tint(Spruce));
					for (int i=0;i<2;i++) Rock(PostFoot(s,k,i),new(.434f,.21f,.227f),Tint(WarmStone));
				}
			}
		}

		// Divided attic light, arched planked door and latch.
		var eye=Y*1.878f+Z*.627f;
		Rod(eye-Z*.022f,eye+Z*.057f,.172f,Window,Finish.Glass,far?8:18);
		Hoop(eye+Z*.087f,.21f,.052f,.092f,Deep,Finish.Oak,far?8:18);
		Block(eye+Z*.081f,new(.334f,.032f,.037f),Hazel);
		Block(eye+Z*.083f,new(.032f,.33f,.041f),Hazel);
		var arch=new Vector3(-.351f,1.051f,.683f);
		Rod(arch-Z*.071f,arch+Z*.023f,.254f,Patina,Finish.Oak,far?8:20);
		Block(arch-Y*.424f,new(.518f,.857f,.053f),Patina);
		Hoop(arch,.307f,.061f,.143f,Deep,Finish.Oak,far?6:15,0,Pi);
		foreach (int s in new[]{-1,1}) Block(arch+X*(s*.28f)-Y*.428f,new(.072f,.87f,.14f),Deep);
		if (!far)
		{
			for (int i=-2;i<=2;i++)
			{
				float h=Sqrt(.254f*.254f-i*i*.0098f);
				var seam=arch+X*(i*.097f)+Z*.037f;
				Rail(seam-Y*.847f,seam+Y*h,.093f,.029f,Tint(Patina));
			}
			foreach (float y in new[]{.392f,.972f})
				Rail(new(-.612f,y,.751f),new(-.426f,y,.751f),.047f,.033f,Iron);
			Orb(arch+X*.161f-Y*.426f+Z*.097f,Vector3.One*.047f,Brass,Finish.Brass);
			Hoop(arch+Z*.082f,.094f,.019f,.027f,Brass,Finish.Brass,14);
			Rod(arch+Z*.053f,arch+Z*.083f,.076f,Window,Finish.Glass);
		}
		Rock(new(-.34f,.126f,.754f),new(.742f,.189f,.373f),Limestone);
		var box=new Vector3(.34f,.809f,.652f);
		Block(box,new(.607f,.639f,.097f),Deep);
		Block(box+Z*.044f,new(.506f,.563f,.053f),Window,Finish.Glass);
		Block(box+Z*.084f,new(.047f,.577f,.034f),Beam);
		Block(box+Z*.087f,new(.544f,.052f,.031f),Beam);
		Block(box+Y*.357f,new(.653f,.084f,.218f),Hazel);
		Block(box-Y*.327f+Z*.12f,new(.661f,.194f,.221f),Spruce);
		Block(box-Y*.249f+Z*.12f,new(.716f,.06f,.261f),Hazel);
		for (int i=-2;i<=2;i++)
		{
			var at=box+X*(i*.119f)+Z*.127f-Y*.196f;
			Rosette(at,.183f,far?3:7,Herb,Finish.Leaf);
			if (far) Gem(at+Z*.046f+Y*.075f,Vector3.One*.091f,Petals,Finish.Petal);
			else
			{
				Corolla(at+Z*.051f+Y*.058f,Z+Y,6,.087f,.048f,.028f,i%2==0?Petals:Lemon,i,Finish.Petal);
				Gem(at+Z*.065f+Y*.071f,Vector3.One*.03f,PeachGold,Finish.Petal);
			}
		}
		CottageTiles();
		static Vector3 PostFoot(int s,int k,int i) => new(k*(.62f-.431f*i),.087f,.672f*s);
	}

	private void CottageTiles()
	{
		foreach (int s in new[]{-1,1})
		{
			Vector3 Roofline(float t,float z) =>
				new(t*.976f*s,2.529f-1.304f*t+.159f*t*t+.06f*z*z,z*.857f);
			var n=Y+X*s;
			// Projecting, staggered courses of clay tiles with a rounded lip.
			int rows=far?4:8;
			int files=far?4:9;
			for (int i=0;i<rows;i++)
			{
				float a=i/(float)rows;
				float b=(i+1.13f)/rows;
				float step=2f/files;
				for (float left=-1-(i%2)*.5f*step;left<.999f;left+=step)
				{
					float l=Max(-1,left),r=Min(1,left+step);
					var p=Roofline(a,l);
					var q=Roofline(a,r);
					var u=Roofline(b,l)+Y*.029f;
					var v=Roofline(b,r)+Y*.029f;
					var tile=Tint(Tile,.129f);
					if (far) Face(p,q,v,u,n,tile,Finish.Tile);
					else
					{
						var mid=(u+v)*.5f+X*s*.024f;
						Polygon(new[]{p,q,v,mid,u},n,tile,Finish.Tile);
						foreach (var corner in new[]{u,v})
							Face(corner,mid,mid-Y*.048f,corner-Y*.048f,n,tile.Darkened(.27f),Finish.Tile);
						Face(p,u,u-Y*.061f,p-Y*.043f,-Z,tile.Darkened(.16f),Finish.Tile);
					}
				}
			}
			Rail(Roofline(1,-1)-Y*.04f,Roofline(1,1)-Y*.04f,.131f,.102f,Deep,X);
			foreach (int k in new[]{-1,1})
			{
				Vector3 Border(float t)=>Roofline(t,k)-Y*.051f+Z*.01f*k;
				Rail(Border(-.019f),Border(.52f),.117f,.096f,Hazel);
				Rail(Border(.52f),Border(1.062f),.117f,.096f,Hazel);
				if (far) continue;
				Rail(Border(.238f)-Y*.13f,Border(.904f)-Y*.084f,.064f,.078f,Deep);
				Rod(Border(.908f),Border(.908f)+Z*k*.083f,.043f,Brass,Finish.Brass,6);
			}
			if (!far)
				Face(Roofline(0,-1)-Y*.106f,Roofline(1,-1)-Y*.08f,Roofline(1,1)-Y*.08f,Roofline(0,1)-Y*.106f,-n,Beam);
		}
		int caps=far?3:9;
		for (int i=0;i<caps;i++)
		{
			var a=new Vector3(0,2.557f+.019f*Cos(Tau*i/caps),-.93f+i*1.86f/caps);
			Rod(a,a+Z*(1.86f/caps+.018f),.079f,Tint(Ochre),Finish.Tile,far?6:9);
		}
		// With the pale smoke, the little house is recognisable even from
		// the opposite bank. The flue centre is shared with courtyard.gdshader.
		var top=new Vector3(-.469f,2.70f,-.288f);
		Block(top-Y*.394f,new(.223f,.77f,.242f),PinkStone,Finish.Stone);
		if (!far)
		{
			for (int i=0;i<6;i++) Rock(top-Y*(i*.098f+.129f),new(.261f,.115f,.27f),Tint(i%2==0?Copper:PinkStone));
			Ivy(new(.811f,.393f,.661f),new(.814f,1.421f,.674f),.065f,12);
			Ivy(new(-.79f,.192f,-.668f),new(-.8f,1.381f,-.663f),.072f,14);
		}
		Rock(top-Y*.071f,new(.319f,.123f,.323f),WarmStone);
		Block(top-Y*.005f,new(.183f,.036f,.19f),Shade,Finish.Dark);
		FlueSmoke(top);
	}

	private void FlueSmoke(Vector3 top)
	{
		int puffs=far?4:7;
		for (int i=0;i<puffs;i++)
		{
			_part=(i+.47f)/puffs;
			var o=top+new Vector3(.221f,.788f,0)*_part;
			Orb(o,new Vector3(.169f,.146f,.158f)*(.607f+_part*.474f+.216f*Wave(i)),
				new("e3e1cf"),Finish.Smoke,far?5:7,far?3:4,.161f);
		}
		_part=0;
	}
}
