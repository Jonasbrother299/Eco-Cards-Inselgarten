using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private static readonly Color Travertine=new("ffe0aa"), BurntClay=new("d68057"),
		Verdigris=new("398d88"), Shell=new("ffecc4"), ShadowStone=new("bc8e70");

	// The edges meet their neighbours at the exact half-span of the grid.
	// Individual stones sit above a recessed bed of mortar, so rain and
	// the low evening sun still pick out the joints from a low camera.
	private void Paving()
	{
		var mortar=new Color("a58169");
		var slab=new Vector3[6];
		for (int i=0;i<6;i++) slab[i]=Radial(Pi*i/3)*1.2498f+Y*.099f;
		Polygon(slab,Y,mortar,Finish.Stone);
		for (int face=0;face<6;face++)
		{
			var a=slab[face];
			var b=slab[(face+1)%6];
			Face(a,b,b-Y*.177f,a-Y*.177f,a+b,ShadowStone,Finish.Stone);
			var u=Radial(Pi*face/3);
			var v=Radial(Pi*(face+1)/3);
			var axis=(u+v).Normalized();
			var tangent=v-u;
			Vector3 Edge(float width,float scale) => (axis+tangent*width*.57735027f)*scale;
			int rings=far?3:5;
			for (int ring=0;ring<rings;ring++)
			{
				int n=ring+1;
				float from=.315f+.756f*ring/rings,to=.315f+.756f*(ring+1)/rings;
				for (int i=0;i<n;i++)
				{
					float s=-1f+2f*i/n,t=-1f+2f*(i+1)/n;
					bool edge=ring==rings-1;
					_part=edge?1+(6-face)%6:0;
					var col=Tint(BurntClay,.123f);
					Chip(new[]{Edge(s,from),Edge(t,from),Edge(t,to),Edge(s,to)},col,Finish.Paver);
				}
			}

			// A compass rose in six pieces, with the cream petals
			// sharing the outline of the first row of fired bricks.
			_part=7;
			Vector3 p=u*.354f, q=v*.354f;
			var inner=axis*.192f;
			Chip(new[]{Vector3.Zero,p,inner},Pearl,Finish.Plaster);
			Chip(new[]{Vector3.Zero,inner,q},Travertine,Finish.Plaster);
			Chip(new[]{p,q,inner},Verdigris,Finish.Tile);
		}
		if (!far)
		{
			Rod(Y*.116f,Y*.132f,.077f,Brass,Finish.Brass,10);
			Rod(Y*.131f,Y*.137f,.048f,Verdigris,Finish.Tile,10);
		}
		_part=0;
	}

	private void Chip(Vector3[] ground,Color tone,Finish finish)
	{
		var centre=Vector3.Zero;
		foreach (var p in ground) centre+=p/ground.Length;
		var top=new Vector3[ground.Length];
		float height=far?.119f:Range(.115f,.123f);
		for (int k=0;k<ground.Length;k++)
			top[k]=ground[k].Lerp(centre,far?.035f:.064f)+Y*height;
		Polygon(top,Y,tone,finish);
		if (far) return;
		for (int i=0;i<ground.Length;i++)
		{
			int j=(i+1)%ground.Length;
			var a=ground[i].Lerp(centre,.019f)+Y*.098f;
			var b=ground[j].Lerp(centre,.019f)+Y*.098f;
			Face(top[i],top[j],b,a,(a+b)*.5f-centre+Y*.48f,tone.Darkened(.144f),finish);
		}
	}

	private void Portico()
	{
		Paving();
		foreach (int s in new[]{-1,1})
		{
			var foot=X*(s*.821f);
			Block(foot+Y*.244f,new(.388f,.313f,.832f),ShadowStone,Finish.Stone);
			Block(foot+Y*.375f,new(.401f,.094f,.857f),Travertine,Finish.Plaster);
			Block(foot+Y*.941f,new(.283f,1.091f,.686f),Shell,Finish.Plaster);
			Block(foot+Y*1.478f,new(.355f,.124f,.816f),Travertine,Finish.Plaster);
			if (far) continue;
			foreach (int k in new[]{-1,1})
			{
				Rail(foot+Z*(.344f*k)+Y*.453f,foot+Z*(.344f*k)+Y*1.383f,.108f,.026f,Travertine,Z,Finish.Plaster);
				Box(foot+Y*1.147f+Z*(.369f*k),(X+Y)*.053f,(X-Y)*.053f,Z*.019f,Verdigris,Finish.Tile);
			}
			Block(foot+Y*1.389f,new(.321f,.074f,.726f),ShadowStone,Finish.Stone);
			Block(foot+Y*.442f,new(.356f,.05f,.796f),Trim,Finish.Plaster);
		}

		// Keystone and voussoirs share an inner radius. Close the spandrel
		// above the curved opening with plaster, keeping the path free.
		int stones=far?9:15;
		const float crown=2.478f;
		Vector3 Bow(float a,float size,float z) => new(size*Cos(a),1.517f+size*Sin(a),z);
		for (int i=0;i<stones;i++)
		{
			float start=i*Pi/stones,end=(i+1)*Pi/stones;
			bool key=i==stones/2;
			float h=key?.459f:.387f;
			var tone=key?new Color("d69256"):Tint(i%2==0?Shell:Travertine);
			float radius=key?.603f:.658f;
			var a=Bow(start,radius,h);
			var b=Bow(end,radius,h);
			var c=Bow(end,.931f,h);
			var d=Bow(start,.931f,h);
			foreach (int s in new[]{-1,1})
			{
				var z=Z*s;
				var front=Z*(s-1)*h;
				Face(a+front,b+front,c+front,d+front,z,tone,Finish.Plaster);
				var p=Bow(start,.91f,s*.343f);
				var q=Bow(end,.91f,s*.343f);
				Face(p,q,new(q.X,crown,q.Z),new(p.X,crown,p.Z),z,Shell,Finish.Plaster);
				if (!far && !key)
					Rod(c+front+z*.003f,b+front+z*.003f,.0095f,ShadowStone,Finish.Stone,4);
			}
			Face(a,b,b-Z*(2*h),a-Z*(2*h),-Y*1.9f-a-b,tone.Darkened(.145f),Finish.Plaster);
			Face(d,c,c-Z*(2*h),d-Z*(2*h),Y,tone,Finish.Plaster);
			if (key)
			{
				Face(a,d,d-Z*(2*h),a-Z*(2*h),X,tone,Finish.Plaster);
				Face(b,c,c-Z*(2*h),b-Z*(2*h),-X,tone,Finish.Plaster);
			}
		}
		foreach (int s in new[]{-1,1})
		{
			Face(new(s*.913f,1.505f,.343f),new(s*.913f,1.505f,-.343f),
				new(s*.913f,crown,-.343f),new(s*.913f,crown,.343f),s*X,Shell,Finish.Plaster);
			Box(new(0,2.273f,s*.464f),(X+Y)*.049f,(Y-X)*.049f,Z*.014f,Verdigris,Finish.Tile);
			Rail(new(-1.053f,2.485f,s*.412f),new(1.053f,2.485f,s*.412f),.088f,.131f,Honey);
			var tilt=Z*s*.258f-Y*.133f;
			Box(new(0,2.685f,s*.241f),X*1.097f,tilt.Normalized().Cross(X)*.054f,tilt,Tile,Finish.Tile);
			if (far) continue;
			for (int j=-7;j<=7;j++)
			{
				var p=new Vector3(j*.149f,2.74f,s*.251f);
				Rod(p-tilt,p+tilt,.042f,Tint(Tile),Finish.Tile,7);
			}
			for (int j=-2;j<=2;j++)
			{
				var p=new Vector3(j*.403f,2.422f,s*.352f);
				Rail(p-Y*.105f-Z*(s*.074f),p+Y*.072f+Z*(s*.117f),.084f,.089f,Beam,X);
			}
		}
		Rod(new(-1.12f,2.861f,0),new(1.12f,2.861f,0),.078f,Honey,Finish.Tile,far?6:11);
		// The hanger, cap, glass and foot swing from a single pivot.
		Rod(Y*2.016f,Y*2.14f,.014f,Iron,Finish.LanternFrame,6);
		Rod(Y*1.941f,Y*2.037f,.086f,Window,Finish.LanternGlass,far?6:8);
		Rod(Y*1.925f,Y*1.95f,.103f,Brass,Finish.LanternFrame,far?6:8);
		Rod(Y*2.028f,Y*2.063f,.109f,Deep,Finish.LanternFrame,far?6:8);
		if (far) return;
		for (int i=0;i<4;i++)
		{
			var offset=Radial(Pi*(.25f+i*.5f))*.081f;
			Rod(offset+Y*1.928f,offset+Y*2.064f,.012f,Brass,Finish.LanternFrame,5);
		}
		Ivy(new(-.847f,.404f,.233f),new(-.823f,2.343f,.33f),.165f,18);
		Ivy(new(.844f,.4f,-.22f),new(.845f,1.723f,-.332f),.137f,13);
	}
}
