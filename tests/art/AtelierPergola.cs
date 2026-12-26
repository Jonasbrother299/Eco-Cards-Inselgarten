using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private static readonly Color Wisteria=new("9272dd"), Lilac=new("dcc7fa"), InkBloom=new("693aa3");

	private void Pergola()
	{
		// An open slatted roof and four climbing stems keep the centre
		// walkable. Leave clear sight at eye height under the flowers.
		for (int i=0;i<8;i++)
		{
			var board=Z*((i-3.5f)*.194f)+Y*.042f;
			Rail(board-X*.811f,board+X*.811f,.186f,.099f,OiledPlank(i),Y,soft:false);
		}
		for (int k=-3;k<=3;k++)
		{
			var rafter=Z*(k*.261f)+Y*2.293f;
			Rail(rafter-X*.971f,rafter+X*.971f,.123f,.092f,Tint(OakGold));
			if (!far)
				foreach (int s in new[]{-1,1})
					Rod(rafter+X*(s*.969f),rafter+X*(s*.987f),.028f,Brass,Finish.Brass,6);
		}
		foreach (int s in new[]{-1,1})
		{
			var x=X*(s*GardenFootpath.PostX);
			Rail(x-Z*.934f+Y*2.174f,x+Z*.934f+Y*2.174f,.153f,.123f,Hazel,X);
			foreach (int j in new[]{-1,1})
			{
				Vector3 foot=x+Z*(j*GardenFootpath.PostZ);
				Rock(foot+Y*.151f,new(.292f,.346f,.296f),WarmStone);
				Rail(foot+Y*.211f,foot+Y*2.166f,.16f,.16f,Chestnut);
				Rail(foot+Y*1.737f,foot+Y*2.179f-Z*(j*.38f),.081f,.115f,Beam,X);
				Rail(foot+Y*1.846f,foot+Y*2.264f-X*(s*.357f),.103f,.116f,Beam,Z);
				Block(foot+Y*.327f,new(.187f,.089f,.196f),Brass,Finish.Brass);
				Block(foot+Y*2.017f,new(.202f,.114f,.218f),Hazel);
				if (!far)
				{
					Ivy(foot+Y*.223f,foot+Y*2.281f,.124f,15);
					FlowerTrail(foot+X*s*.106f+Z*j*.1f+Y*1.586f,.319f,j);
				}
			}
			for (int i=0;i<5;i++)
			{
				float z=(i-2)*.379f;
				var crown=x+Z*z+Y*2.36f;
				Orb(crown,new(.34f,.158f,.289f),Tint(Green,.132f),Finish.Leaf,far?5:8,far?3:4,.161f);
				Rosette(crown+Y*.067f,.329f,far?4:9,Tint(Herb),Finish.Leaf);
				FlowerTrail(crown+X*s*.284f,.417f+.317f*Wave(i+2*s),i);
				if (!far) FlowerTrail(crown-X*s*.119f+Z*.137f,.296f+.138f*Wave(i),i+7);
			}
			for (int i=-1;i<=1;i++)
			{
				var crown=Z*(s*.781f)+X*(i*.31f)+Y*2.364f;
				Orb(crown,new(.21f,.134f,.204f),Tint(Herb,.156f),Finish.Leaf,far?5:8,far?3:4,.158f);
				FlowerTrail(crown+Z*(s*.075f),.379f+.144f*Wave(i,s),i+5);
			}
		}
	}

	private void FlowerTrail(Vector3 p,float length,int seed)
	{
		var end=p-Y*length;
		Twig(p,end,.089f,.009f,InkBloom,Finish.Raceme,far?5:7);
		if (far)
		{
			Gem(p-Y*length*.216f,new(.146f,.211f,.141f),Tint(Wisteria),Finish.Raceme);
			Gem(p-Y*length*.609f,new(.098f,length*.391f,.092f),Tint(Lilac),Finish.Raceme);
			return;
		}
		// A tapered helical raceme. Deep violet at the stem, pale new
		// petals on the lower lip. Each flower is a folded fan.
		for (int i=0;i<33;i++)
		{
			float f=i/33f;
			var o=p.Lerp(end,f);
			var d=Radial(seed+i*Spiral);
			float w=.087f*(1-.683f*f);
			var a=d.Cross(Y)*w;
			var b=o+(d*1.131f-Y*.677f)*w;
			var c=b+(d*.471f-Y*.761f)*w;
			var paper=Tint(Wisteria.Lerp(Lilac,f*.791f),.221f);
			Polygon(new[]{o,b+a,c,b-a},d,paper,Finish.Raceme);
			Polygon(new[]{b+a,b-a,c-Y*w*.208f},d,InkBloom.Lerp(paper,.5f),Finish.Raceme);
		}
	}
}
