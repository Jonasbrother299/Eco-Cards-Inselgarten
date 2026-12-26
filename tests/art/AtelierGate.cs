using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private static readonly Color BlueStone=new("79858a"), WarmStone=new("b1a99a"),
		PinkStone=new("b99982"), SageMoss=new("779643");

	// Coursed drystone with warm coping stones and moss in the pockets.
	// Adjacent runs terminate underneath a pier, including the gate pivots.
	private void StoneWall(bool link)
	{
		if (!link)
		{
			for (int i=0;i<4;i++)
			{
				float w=i==3?.54f:.472f-.026f*i;
				var c=i==3?WarmStone:BlueStone.Lerp(WarmStone,Wave(i));
				Rock(Y*(.093f+i*.211f),new(w,.242f,w),c);
			}
			Rock(Y*.899f,new(.42f,.143f,.397f),Limestone);
			foreach (int s in new[]{-1,1})
			{
				var at=new Vector3(.136f*s,.902f,.14f*s);
				Orb(at,new(.129f,.081f,.121f),Green,Finish.Leaf,5,3);
				if (!far)
				{
					Rosette(at+Y*.067f,.153f,8,Green,Finish.Leaf);
					Ivy(at+Z*.115f*s,at+Z*.094f*s-Y*.524f,.04f,9);
				}
			}
			return;
		}
		for (int row=0;row<4;row++)
		{
			int count=row%2==0?4:5;
			float a=.052f;
			for (int i=0;i<count;i++)
			{
				float b=i==count-1?Span-.052f:Span*(i+(row%2==0?.999f:.527f))/4+Range(-.066f,.067f);
				var mid=Z*((a+b)*.5f)+Y*(row*.17f+.078f);
				var c=row==3?WarmStone:BlueStone.Lerp(i%3==1?PinkStone:WarmStone,Range(.16f,.92f));
				Rock(mid,new(row==3?.367f:Range(.284f,.325f),.213f,b-a+.03f),Tint(c,.126f));
				if (!far && row==3)
				{
					var start=mid+Y*.063f+Z*Range(-.081f,.081f);
					Orb(start,new(.193f,.082f,.197f),Tint(SageMoss),Finish.Leaf,6,3,.17f);
					for (int j=0;j<4;j++)
						Blade(start+Y*.066f,Radial(j*Spiral+i)*.197f+Y*.026f,.061f,Y,Tint(Green),Finish.Leaf);
				}
				a=b;
			}
		}
	}

	private void CourtyardGate()
	{
		for (int i=-1;i<=1;i++)
			Rock(Z*(i*.181f)+Y*.029f,new(1.34f,.134f,.192f),Tint(WarmStone));
		foreach (int s in new[]{-1,1})
		{
			Vector3 axis=X*s, pier=axis*.775f;
			// A turned acorn finial and flared collars frame the latch.
			for (int j=0;j<4;j++)
				Rock(pier+Y*(.109f+.261f*j), new(.312f,.303f,.341f),Tint(j==0?BlueStone:WarmStone));
			Rock(pier+Y*1.117f,new(.409f,.173f,.403f),Limestone);
			Rod(pier+Y*1.184f,pier+Y*1.271f,.107f,Deep,Finish.Oak,8);
			Orb(pier+Y*1.32f,new(.118f,.148f,.118f),OakGold,Finish.Oak,far?6:9,far?3:5);
			if (!far)
			{
				Ivy(pier+axis*.133f+Z*.147f+Y*.129f,pier+axis*.159f+Z*.162f+Y*1.023f,.057f,11);
				Rod(pier+Y*1.349f,pier+Y*1.396f,.119f,Brass,Finish.Brass,10);
			}

			// UV2.y stores both the side of the door and the difference
			// between painted planks and the hinges, rivets and handles.
			_part=s;
			for (int i=0;i<5;i++)
			{
				var post=axis*(.076f+i*.11f);
				float h=1.11f-.237f*Sin(i*.375f);
				Rail(post+Y*.155f,post+Y*h,.103f,.061f,Tint(Patina),Z,Finish.Hinge);
				var c=post+Y*h;
				var corners=new[] { c-X*.052f,c+X*.052f,c+Y*.059f };
				Polygon(new[] {corners[0]+Z*.03f,corners[1]+Z*.03f,corners[2]+Z*.03f},Z,Spruce,Finish.Hinge);
				Polygon(new[] {corners[0]-Z*.03f,corners[1]-Z*.03f,corners[2]-Z*.03f},-Z,Spruce,Finish.Hinge);
				foreach (int k in new[]{0,1})
				{
					var p=corners[k];
					var q=corners[2];
					Face(p+Z*.03f,p-Z*.03f,q-Z*.03f,q+Z*.03f,Y,Patina,Finish.Hinge);
				}
			}
			Rail(axis*.058f+Y*.773f-Z*.072f,axis*.579f+Y*.248f-Z*.072f,.086f,.056f,Spruce,Z,Finish.Hinge);
			foreach (float h in new[]{.249f,.739f})
			{
				_part=s;
				var head=axis*.027f+Y*h+Z*.061f;
				Rail(head,head+axis*.564f,.106f,.063f,Patina,Z,Finish.Hinge);
				_part=2*s;
				var pin=pier+Y*h;
				Rail(head+axis*.32f+Z*.04f,pin+Z*.12f,.064f,.025f,Oxide,Z,Finish.Hinge);
				Rod(pin-Y*.069f+Z*.092f,pin+Y*.069f+Z*.092f,.047f,Iron,Finish.Hinge,far?5:9);
				if (!far)
					foreach (float dx in new[]{.365f,.477f,.586f})
						Gem(head+axis*dx+Z*.063f,Vector3.One*.024f,Brass,Finish.Hinge);
			}
			var grip=axis*.107f+Y*.62f+Z*.079f;
			Rod(grip-Z*.067f,grip+Z*.027f,.035f,Brass,Finish.Hinge,far?5:9);
			Hoop(grip-Y*.047f+Z*.021f,.064f,.021f,.021f,Brass,Finish.Hinge,far?6:14);
		}
		_part=0;
	}
}
