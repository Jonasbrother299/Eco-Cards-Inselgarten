using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// All landings start on the same six boards as a timber path. The
	// centre attaches to every neighbouring path and triangular infill.
	// Only the continuation over the stone rim is aligned to the river.
	private void Wharf(GardenTool type)
	{
		TimberPath(false);
		bool slip=type is GardenTool.Skiff or GardenTool.Boathouse;
		float start=slip?1.365f:1.591f;
		float end=type switch
		{
			GardenTool.Seabench=>3.265f,
			GardenTool.Pier=>3.424f,
			_=>3.697f
		};
		float left=slip?-.907f:-.923f, right=slip?-.094f:.923f;
		Planks(.576f,start,-.514f,.514f,slip?.87f:.538f);
		Planks(start,end,left,right,-left);
		// Dark beams extend under both the planks and the first stone lip.
		Rail(new(-.315f,.003f,.411f),new(-.315f,.003f,1.788f),.14f,.106f,Deep,Y);
		Rail(new(.315f,.003f,.411f),new(.315f,.003f,start+.021f),.14f,.106f,Deep,Y);
		Rail(new(left,-.046f,start+.126f),new(slip?.916f:.825f,-.046f,start+.126f),.112f,.158f,Beam,Y);
		foreach (float x in new[]{left+.126f,right-.126f})
			Rail(new(x,.002f,start),new(x,.002f,end),.119f,.13f,Deep,Y);
		float inlet=slip?1.56f:1.785f;
		foreach (int side in new[]{-1,1})
		{
			var at=X*side*.481f+Z*1.181f;
			var post=X*(slip && side>0?.918f:.826f*side);
			var next=post+Z*inlet;
			var last=post+Z*(end-.151f);
			Pile(at,.486f);
			Pile(next,.584f);
			Pile(last,.534f);
			if (!far)
				Rope(at+Y*.385f,next+Y*.478f,.071f);
			if (type is not (GardenTool.Skiff or GardenTool.Boathouse) || side<0)
				Rope(next+Y*.478f,last+Y*.411f,.165f);
		}
		switch (type)
		{
			case GardenTool.Seabench: SeaSeat(); break;
			case GardenTool.Pier:
				Marker(new(-.826f,.546f,end-.151f));
				if (!far)
				{
					// Ladder to the river with three brass rungs and bent grips.
					for (int i=0;i<3;i++)
						Rod(new(-.193f,-.346f+i*.145f,end+.094f),new(.193f,-.346f+i*.145f,end+.094f),
							.022f,Brass,Finish.Brass,7);
					foreach (int side in new[]{-1,1})
					{
						var p=X*side*.193f+Z*(end-.059f);
						Rod(p,p+Y*.371f,.028f,Oxide,Finish.Iron,7);
						Rod(p+Y*.378f,p+Y*.381f+Z*.153f,.029f,Oxide,Finish.Iron,7);
						Rod(p+Z*.153f-Y*.453f,p+Z*.153f+Y*.381f,.028f,Oxide,Finish.Iron,7);
					}
				}
				break;
			case GardenTool.Skiff:
			case GardenTool.Boathouse:
				Rowboat();
				if (type==GardenTool.Boathouse) BoatShed();
				else Marker(new(-.826f,.546f,end-.151f));
				break;
			case GardenTool.Beacon: Lighthouse(); break;
		}
	}

	private void Planks(float start,float end,float left,float right,float flare)
	{
		int n=CeilToInt((end-start)/(far?.352f:.182f));
		float step=(end-start)/n;
		for (int i=0;i<n;i++)
		{
			float z=start+(i+.5f)*step;
			float a=Lerp(left,-flare,(float)i/n)+Range(-.017f,.008f);
			float b=(right<0?right:-a)+Range(-.014f,.019f);
			float y=.066f+.003f*Wave(i,3);
			Rail(new(a,y,z),new(b,y,z),step-.009f,.083f,OiledPlank(i),Y);
			if (far) continue;
			foreach (float x in new[]{a+.126f,b-.126f})
				Rod(new(x,y+.04f,z),new(x,y+.048f,z),.017f,Oxide,Finish.Iron,5);
		}
	}

	private void Pile(Vector3 p,float height)
	{
		var head=p+Y*height;
		Rod(p-Y*.688f,head,.086f,Tint(Beam),Finish.Oak,far?5:9);
		Rod(head-Y*.057f,head+Y*.026f,.097f,Tint(OakGold),Finish.Oak,far?5:9);
		if (far) return;
		Rod(head-Y*.095f,head-Y*.052f,.094f,Oxide,Finish.Iron,9);
		Rod(p-Y*.093f,p-Y*.012f,.094f,Deep,Finish.Oak,9);
		for (int i=0;i<3;i++)
		{
			Vector3 at=head-Y*(.128f+i*.032f);
			Rod(at,at+Y*.025f,.096f,Tint(Brass),Finish.Twine,9);
		}
		Rod(head+Y*.024f,head+Y*.03f,.06f,Wood,Finish.Oak,8);
	}

	private void Rope(Vector3 a,Vector3 b,float slack)
	{
		var last=a;
		int n=far?3:12;
		for (int i=1;i<=n;i++)
		{
			float t=(float)i/n;
			var p=a.Lerp(b,t)-Y*(4*t*(1-t)*slack);
			Twig(last,p,.022f,.022f,i%2==1?OakGold:Honey,Finish.Twine,far?3:5);
			last=p;
		}
	}

	private void Marker(Vector3 foot)
	{
		Rod(foot,foot+Y*.085f,.133f,SlateBlue,Finish.Iron,far?5:8);
		Rod(foot+Y*.081f,foot+Y*.35f,.111f,Window,Finish.Lamp,far?5:8);
		Course(foot,.332f,.148f,.459f,.037f,Patina,Finish.Iron,8);
		if (far) return;
		for (int i=0;i<4;i++)
		{
			var d=Radial(i*Pi*.5f)*.109f;
			Rod(foot+d+Y*.054f,foot+d+Y*.36f,.019f,Oxide,Finish.Iron,5);
		}
		Rod(foot+Y*.317f,foot+Y*.343f,.151f,Brass,Finish.Brass,8);
		Orb(foot+Y*.459f,new(.035f,.051f,.035f),Brass,Finish.Brass,6,3);
	}

	private void SeaSeat()
	{
		SeaSeat(Z*2.355f,Z);
	}

	private void SeaSeat(Vector3 o, Vector3 forward)
	{
		foreach (int side in new[]{-1,1})
		{
			var p=o+X*side*.612f;
			Rail(p-forward*.224f,p-forward*.341f+Y*1.136f,.099f,.095f,SlateBlue,forward,Finish.Iron);
			Rail(p+forward*.186f,p+forward*.204f+Y*.734f,.088f,.094f,SlateBlue,forward,Finish.Iron);
			Rail(p-forward*.306f+Y*.491f,p+forward*.276f+Y*.491f,.114f,.126f,Beam,X);
			Rail(p-forward*.324f+Y*.757f,p+forward*.265f+Y*.767f,.092f,.117f,OakGold,X);
			if (far) continue;
			Orb(p-forward*.341f+Y*1.135f,new(.071f,.086f,.071f),Brass,Finish.Brass);
			foreach (float z in new[]{-.21f,.171f})
			{
				Block(p+Y*.132f+forward*z,new(.151f,.046f,.141f),Oxide,Finish.Iron);
				Rod(p+Y*.579f+forward*z,p+Y*.618f+forward*z,.023f,Brass,Finish.Brass,6);
			}
		}
		for (int i=-1;i<=1;i++)
		{
			var p=o+forward*i*.174f+Y*.567f;
			Rail(p-X*.684f,p+X*.684f,.165f,.083f,Tint(Honey),Y);
		}
		for (int i=0;i<3;i++)
		{
			var p=o+Y*(.807f+i*.138f)-forward*(.267f+i*.018f);
			Rail(p-X*.607f,p+X*.607f,.123f,.071f,Tint(Pine));
		}
		if (!far)
			foreach (int s in new[]{-1,1})
				for (int j=0;j<4;j++)
				{
					var d=Radial(j*Pi*.5f).Rotated(X,Pi*.5f);
					Blade(o-forward*.244f+Y*.941f+X*s*.245f,d*.139f,.037f,forward,Brass,Finish.Brass,.013f);
				}
	}
}
