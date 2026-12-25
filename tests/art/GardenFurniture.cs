using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private static readonly Color Slate = new("77776d"), Limestone = new("bdb59f"),
		Hazel = new("ad6737"), Pine = new("df9d5a"), Oxide = new("43433a");

	public ArrayMesh Furniture(string name)
	{
		_surface.Begin(Mesh.PrimitiveType.Triangles);
		switch (name)
		{
			case "Stones": CentreStone(); break;
			case "Link": Footpath(); break;
			case "Lantern": LampPost(); break;
			case "Bench": Seat(); break;
			case "Arbor": Arbor(); break;
			case "Well": WishingWell(); break;
			default:
				_atelier = true;
				Atelier(name);
				break;
		}
		_surface.Index();
		return _surface.Commit();
	}

	// Worn slabs have a lighter chamfer and an irregular lip. Keep seams
	// below grass height without creating a new floor above the island.
	private void Flagstone(Vector3 origin,float width,float depth,Color colour,int edges=8)
	{
		var high = new Vector3[edges];
		var edge = new Vector3[edges];
		var foot = new Vector3[edges];
		for (int i=0;i<edges;i++)
		{
			float a = Tau*(i+Range(-.21f,.21f))/edges;
			var ray = new Vector3(Cos(a)*width,0,Sin(a)*depth)*Range(.86f,1.09f);
			high[i] = origin+ray*.896f+Y*Range(.011f,.02f);
			edge[i] = origin+ray-Y*.015f;
			foot[i] = origin+ray*.975f-Y*.135f;
		}
		Polygon(high,Y,colour,Finish.Stone);
		for (int i=0;i<edges;i++)
		{
			int j = (i+1)%edges;
			var n = edge[i]-origin;
			Face(foot[i],foot[j],edge[j],edge[i],n,colour.Darkened(.27f),Finish.Stone);
			Face(edge[i],edge[j],high[j],high[i],n+Y,Tint(colour.Lightened(.11f)),Finish.Stone);
		}
	}

	private void CentreStone()
	{
		Flagstone(new(.03f,.061f,.019f),.425f,.39f,Tint(Limestone),far?7:10);
		if (far) return;
		Flagstone(new(-.369f,.046f,.134f),.11f,.175f,Slate,5);
		Flagstone(new(-.258f,.042f,-.292f),.108f,.093f,Tint(Limestone),6);
	}

	private void Footpath()
	{
		for (int i=0;i<3;i++)
		{
			float z = .635f + i*.452f;
			float x = new[] { -.033f,.06f,-.064f }[i];
			Flagstone(new(x,.058f+.007f*i,z),i==1?.36f:.277f,.218f,Tint(Limestone,.135f),far?6:9);
			if (!far)
				Flagstone(new(-Sign(x)*.318f,.038f,z+.102f),.092f,.116f,Tint(Slate,.235f),6);
		}
	}

	private void Seat()
	{
		var slat = new Color("cb8344");
		foreach (int side in new[] {-1,1})
		{
			float x = side*.722f;
			Rail(new(x,-.058f,.27f),new(x,.751f,.235f),.099f,.102f,Wood);
			Rail(new(x,-.058f,-.219f),new(x,1.159f,-.38f),.116f,.114f,Wood);
			Rail(new(x,.43f,-.342f),new(x,.43f,.322f),.097f,.122f,Hazel,X);
			Rail(new(x,.768f,-.337f),new(x,.768f,.377f),.089f,.136f,Pine,X);
			if (far) continue;
			Rail(new(x,.518f,-.067f),new(x,.743f,.243f),.052f,.068f,Beam,X);
			Rod(new Vector3(x,.763f,.374f)-X*.062f,new Vector3(x,.763f,.374f)+X*.062f,.044f,Pine);
			foreach (var knot in new[] {new Vector3(x,.429f,.226f),new(x,.429f,-.286f),new(x,1.08f,-.346f)})
				Rod(knot+X*.063f*side,knot+X*.081f*side,.026f,Brass,Finish.Brass,8);
		}
		Rail(new(-.73f,.255f,-.26f),new(.73f,.255f,-.26f),.066f,.065f,Beam);
		for (int j=0;j<4;j++)
		{
			float z = .245f-j*.154f;
			Rail(new(-.841f,.514f,z),new(.841f,.514f,z),.072f,.142f,Tint(slat));
			if (!far)
				foreach (int s in new[] {-1,1})
					Rod(new(s*.717f,.545f,z),new(s*.717f,.556f,z),.013f,Brass,Finish.Brass,6);
		}
		Rail(new(-.784f,.622f,-.293f),new(.784f,.622f,-.293f),.075f,.098f,Wood);
		for (int i=-4;i<=4;i++)
		{
			float t = i*.144f;
			float h = 1.15f-.174f*t*t;
			Rail(new(t,.604f,-.298f),new(t,h,-.384f),.107f,.056f,Tint(slat));
		}
		Vector3 Arch(float t) => new(t,1.191f-.187f*t*t,-.386f);
		for (int i=-4;i<4;i++)
			Rail(Arch(.2f*i),Arch(.2f*(i+1)),.108f,.122f,Tint(Pine,.04f),soft:false);
		if (far) return;
		for (int i=-2;i<=2;i++)
		{
			Vector3 p = Arch(i*.116f)+Z*.062f;
			Polygon(new[] { p-X*.029f,p+Y*.037f,p+X*.029f,p-Y*.037f },Z,Beam,Finish.Dark);
		}
	}
}
