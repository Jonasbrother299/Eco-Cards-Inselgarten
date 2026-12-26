using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private void Parasol()
	{
		// Side post and curved bracket keep the view across the table clear.
		var pole=-X*.688f+Z*.057f;
		Rock(pole+Y*.116f,new(.34f,.282f,.339f),WarmStone);
		Rod(pole,pole+Y*1.976f,.056f,Chestnut,Finish.Oak,far?7:10);
		var hook=pole+Y*1.92f;
		Rod(hook,Y*2.176f,.052f,Honey,Finish.Oak,far?6:9);
		Rod(hook-Y*.324f,hook+X*.248f+Y*.077f,.033f,Chestnut,Finish.Oak,6);
		foreach (float h in new[]{.271f,1.598f,1.897f})
			Rod(pole+Y*h,pole+Y*(h+.047f),.071f,Brass,Finish.Brass,far?6:9);
		Rod(Y*2.144f,Y*2.611f,.046f,Honey,Finish.Oak,far?6:9);
		Orb(Y*2.612f,Vector3.One*.081f,Brass,Finish.Brass,far?6:8,far?3:5);

		const int panels=10;
		float sector=Tau/panels;
		int ribs=far?3:6;
		for (int i=0;i<panels;i++)
		{
			var a=Radial(i*sector);
			var b=Radial((i+1)*sector);
			var d=(a+b).Normalized();
			var paint=i%2==0?Finish.Awning:Finish.Cloth;
			var colour=i%2==0?SeaGlaze:CanvasWhite;
			Vector3 Cap(float t,float v) => a.Lerp(b,v)*(.024f+.946f*t)+
				Y*(2.546f-.337f*t-.164f*t*t+.06f*Sin(Pi*v)*t*(1-t));
			_part=2;
			int n=far?1:3;
			for (int j=0;j<ribs;j++)
			for (int step=0;step<n;step++)
			{
				float l=step/(float)n,h=(step+1f)/n;
				float t=j/(float)ribs,v=(j+1f)/ribs;
				Face(Cap(t,l),Cap(v,l),Cap(v,h),Cap(t,h),Y,colour,paint);
			}
			Scallop(Cap(1,0),Cap(1,1),d,.167f,colour,paint);
			_part=0;
			if (far) continue;
			Rod(Y*2.423f,Cap(1,0)-Y*.027f,.014f,Hazel,Finish.Oak,5);
			Rod(Y*2.189f,Cap(.653f,0)-Y*.052f,.015f,OakGold,Finish.Oak,5);
			Orb(Cap(1,0),Vector3.One*.027f,Brass,Finish.Brass,6,3);
		}

		// Tripod stools. The negative-Z seat is shared with GardenWalk.
		foreach (int s in new[]{-1,1})
		{
			var stool=Z*(s*.618f);
			for (int i=0;i<3;i++)
			{
				var leg=stool+Radial(Tau*i/3)*.153f;
				Rod(leg-Y*.031f,stool+(leg-stool)*.718f+Y*.441f,.036f,Chestnut,Finish.Oak,far?5:7);
			}
			Rod(stool+Y*.39f,stool+Y*.463f,.216f,Honey,Finish.Oak,far?8:14);
			Orb(stool+Y*.463f,new(.203f,.067f,.203f),Patina,Finish.Plaster,far?6:12,far?3:5);
		}
		var table=Y*.765f;
		Rod(-Y*.045f,table,.097f,Chestnut,Finish.Oak,far?6:12);
		Rod(-Y*.039f,Y*.107f,.273f,Hazel,Finish.Oak,far?8:12);
		Rod(table-Y*.087f,table,.439f,OakGold,Finish.Oak,far?10:21);
		Rod(table,table+Y*.019f,.331f,CanvasWhite,Finish.Plaster,far?9:19);
		if (far)
		{
			Orb(table+Y*.126f+X*.138f,new(.146f,.128f,.135f),SeaGlaze,Finish.Brass,7,3);
			return;
		}

		// Glazed teapot, brass lid, open handles and amber tea in two cups.
		var pot=table+Y*.134f+X*.157f;
		Orb(pot,new(.141f,.144f,.137f),SeaGlaze,Finish.Brass,13,6);
		Rod(pot+Y*.102f,pot+Y*.143f,.09f,Brass,Finish.Brass,13);
		Orb(pot+Y*.157f,Vector3.One*.029f,SeaGlaze,Finish.Brass,8,4);
		Hoop(pot+X*.136f,.079f,.022f,.028f,SeaGlaze,Finish.Brass,16);
		Twig(pot-X*.084f,pot-X*.187f+Y*.048f,.07f,.033f,SeaGlaze,Finish.Brass,8);
		Twig(pot-X*.187f+Y*.048f,pot-X*.219f+Y*.112f,.033f,.026f,SeaGlaze,Finish.Brass,8);
		foreach (int s in new[]{-1,1})
		{
			var cup=table+Y*.03f-X*.136f+Z*(.166f*s);
			Rod(cup-Y*.014f,cup+Y*.01f,.108f,Patina,Finish.Brass,12);
			Twig(cup,cup+Y*.094f,.045f,.076f,Pearl,Finish.Brass,11);
			Rod(cup+Y*.083f,cup+Y*.09f,.071f,Wood,Finish.Dark,11);
			Hoop(cup+X*.069f+Y*.049f,.035f,.011f,.013f,Pearl,Finish.Brass,10);
		}
	}
}
