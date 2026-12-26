using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// A copper-lined timber trough. Origin is the soil, Z points away
	// from the wall. The two straps run under it and back into the sill.
	private void WindowBox(GardenRim rim)
	{
		var glaze=new Color("426e60");
		Block(-Y*.068f,new(.652f,.111f,.168f),glaze);
		Block(-Y*.008f,new(.704f,.034f,.201f),OakGold);
		var soil=Y*.01f;
		var w=X*.323f;
		var d=Z*.081f;
		Face(soil-w-d,soil+w-d,soil+w+d,soil-w+d,Y,Deep,Finish.Dark);
		if (!far)
		{
			Block(-Y*.118f,new(.671f,.022f,.183f),Beam);
			for (int i=0;i<7;i++)
				Block(new(.0918f*(i-3),-.07f,.085f),new(.09f,.084f,.014f),Tint(glaze,.081f));
			foreach (int s in new[]{-1,1})
			{
				Vector3 arm=X*(.232f*s);
				Block(arm-Z*.036f-Y*.133f,new(.033f,.02f,.263f),Iron,Finish.Iron);
				Block(arm-Z*.148f-Y*.093f,new(.036f,.152f,.032f),Iron,Finish.Iron);
				Block(arm+Z*.096f-Y*.081f,new(.034f,.123f,.019f),Iron,Finish.Iron);
				Gem(arm+Z*.11f-Y*.056f,new(.012f,.012f,.009f),Brass,Finish.Brass);
			}
			Gem(Z*.091f-Y*.071f,new(.038f,.032f,.012f),Brass,Finish.Brass);
		}
		// Different plant families share the same planting positions.
		// Keep silhouettes in step across both levels of detail.
		bool small=rim is GardenRim.Star or GardenRim.Feather or GardenRim.Clover;
		for (int i=0;i<5;i++)
		{
			_part=i*.37f;
			var at=X*((i-2)*.131f)+Y*.008f+Z*((i%2==0?.015f:-.036f));
			var tilt=i switch {0=>-.517f,1=>.095f,2=>-.113f,3=>.392f,_=>.527f};
			var sprig=at+new Vector3(tilt*.088f,(i%2==0?.155f:.206f)+Sin(i*3.86f)*.021f,.076f);
			var axis=new Vector3(tilt,i%2==0?.53f:1.021f,1).Normalized();
			var r=small?.059f:rim==GardenRim.Crocus?.089f:.097f;
			if (far)
			{
				Polygon(new[]{at-X*.016f,at+X*.016f,sprig},Z,Jade,Finish.Blade);
				for (int j=-1;j<=1;j+=2)
					Blade(at,new(.104f*j,.159f,.064f),.092f,Y+Z,Tint(Herb));
			}
			else
			{
				Twig(at,sprig,.009f,.004f,Jade);
				for (int j=0;j<8;j++)
				{
					float t=i+j*Spiral;
					var branch=at.Lerp(sprig,j*.066f);
					var ray=new Vector3(.112f*Cos(t),Range(.031f,.083f),.026f+.086f*Sin(t));
					bool slim=rim==GardenRim.Feather;
					Blade(branch,ray,slim?.02f:rim==GardenRim.Clover?.069f:.049f,
						Y+Z*.821f,Tint((j+i)%2==0?Green:Herb,.188f),bow:.029f);
				}
			}
			BoxFloret(rim,sprig,axis,r,i);
			if (small && !far)
			{
				int flowers=rim==GardenRim.Clover?4:2;
				for (int j=0;j<flowers;j++)
				{
					var side=Perp(axis).Rotated(axis,j*Tau/flowers+.62f+i*.575f);
					var next=sprig+side*(rim==GardenRim.Clover?.05f:.071f)-axis*.023f;
					Twig(sprig.Lerp(at,.42f),next,.004f,.003f,Jade,n:3);
					BoxFloret(rim,next,(axis+side*.724f).Normalized(),r*.834f,i+j+2);
				}
			}
			if (i%2==0) Tendril(at,rim,r,i);
		}
		_part=0;
	}

	private void Tendril(Vector3 at,GardenRim rim,float r,int i)
	{
		float side=i==0?-1:1;
		var crest=at+Z*.101f+Y*.05f;
		var hook=crest+X*side*.042f-Y*.067f+Z*.03f;
		bool longStems=rim is GardenRim.Clover or GardenRim.Star;
		float length=(i==0?.166f:i==2?.096f:.138f)+(longStems?.064f:0);
		var toe=hook+X*(i==2?-.077f:.012f*side)-Y*length+Z*.043f;
		if (far)
		{
			Blade(at,hook-at,.067f,Y,Green);
			Blade(hook,toe-hook,.069f,Z,Jade,bow:.018f);
		}
		else
		{
			Twig(at,crest,.007f,.006f,Jade,n:4);
			Twig(crest,hook,.006f,.005f,Herb,n:4);
			Twig(hook,toe,.005f,.003f,Jade,n:4);
			// Start at actual nodes on the stem, leaving the terminal
			// blossom in front of the leaves even on the shortest shoot.
			int pairs=length>.18f?4:3;
			for (int j=0;j<pairs*2;j++)
			{
				var leaf=j<2 ? crest.Lerp(hook,j*.41f) : hook.Lerp(toe,(j-1f)/(pairs*2+1));
				var ray=new Vector3((j%2==0?1:-1)*Range(.036f,.084f),Range(-.054f,-.016f),Range(.002f,.025f));
				Blade(leaf,ray,rim==GardenRim.Feather?.018f:.031f,Z+Y*.271f,
					Tint(j%3==0?Jade:Herb,.164f),bow:.011f);
			}
			if (longStems)
			{
				var bud=hook+new Vector3(-side*.087f,-length*.48f,.043f);
				Twig(hook,bud,.003f,.002f,Jade,n:3);
				BoxFloret(rim,bud,(Z+X*side*.37f).Normalized(),r*.721f,i);
			}
		}
		BoxFloret(rim,toe,new Vector3(-side*.215f,.146f,1).Normalized(),r*.765f,i+1);
	}

	// Petunias have a fluted trumpet. Lobelias have two short upper
	// lobes and three long lower ones. The darker face of a viola is
	// painted into its two overlapping pairs of upper petals.
	private void BoxFloret(GardenRim rim,Vector3 centre,Vector3 axis,float r,int i)
	{
		var right=Y.Cross(axis).Normalized();
		var up=axis.Cross(right);
		float twist=.246f*Sin(i*3.71f);
		Color tint=rim switch
		{
			GardenRim.Chickweed=>i%3==0?new("f79796"):new("ffecd5"),
			GardenRim.Star=>i%2==0?new("489eff"):new("4959ec"),
			GardenRim.Crocus=>i%2==0?new("8150cf"):new("aa65e7"),
			GardenRim.Feather=>i%2==0?new("ff9621"):new("ffbc27"),
			_=>i%2==0?new("f13353"):new("ff6548")
		};
		Color eye=rim==GardenRim.Star ? Pearl : rim==GardenRim.Feather ? Ochre : Window;
		if (far)
		{
			int count=rim==GardenRim.Feather?8:6;
			Corolla(centre,axis,count,r*(r<.062f?1.54f:1.138f),r*.722f,r*.243f,tint,twist);
			Face(centre-right*r*.28f+axis*r*.2f,centre+up*r*.281f+axis*r*.2f,
				centre+right*r*.28f+axis*r*.2f,centre-up*r*.281f+axis*r*.2f,axis,eye,Finish.Pollen);
			return;
		}
		if (rim==GardenRim.Chickweed)
		{
			var throat=centre-axis*(r*.293f);
			Twig(throat,centre,.013f,r*.373f,new("d87e63"),Finish.Flower,8);
			const int steps=20;
			for (int n=0;n<steps;n++)
			{
				Vector3 Edge(int index) => up.Rotated(axis,twist+index*Tau/steps);
				var u=Edge(n);
				var v=Edge(n+1);
				Vector3 Lip(Vector3 d,int k) =>
					centre+d*r*(.872f+.111f*Cos(k*Pi/2))+axis*r*(.484f+.076f*Sin(k*Pi/2));
				Vector3 a=centre+u*(r*.371f),b=centre+v*(r*.371f);
				Polygon(new[]{throat,a,b},axis-u*.47f,n%4==0?new("a22b44"):new("d24e57"),Finish.Flower);
				var edge=Lip(u,n);
				var end=Lip(v,n+1);
				var vein=centre.Lerp((edge+end)*.5f,.584f)-axis*.009f;
				var shadow=tint.Lerp(new Color("db455a"),n%4==2?.746f:.327f);
				Polygon(new[]{a,b,vein},axis-u*.396f,shadow,Finish.Flower);
				Polygon(new[]{a,edge,vein},axis-u*.289f,n%4==2?shadow:tint,Finish.Flower);
				Polygon(new[]{b,end,vein},axis-u*.289f,tint,Finish.Flower);
				Polygon(new[]{edge,end,vein},axis-u*.27f,tint,Finish.Flower);
			}
		}
		else if (rim==GardenRim.Crocus || rim==GardenRim.Star)
		{
			bool viola=rim==GardenRim.Crocus;
			for (int k=-2;k<=2;k++)
			{
				bool top=Abs(k)==2;
				var outwards=(-up).Rotated(axis,twist+k*1.257f);
				var side=axis.Cross(outwards);
				float length=r*(!viola && top?.598f:k==0?1.137f:1.023f);
				var tip=centre+outwards*length+axis*r*(top?.126f:.328f);
				var bend=side*r*(viola?.56f:top?.25f:.476f);
				var a=centre.Lerp(tip,.513f)-bend*.75f;
				var b=centre.Lerp(tip,.513f)+bend*.75f;
				var flank=tip-outwards*r*.282f;
				var left=flank-bend;
				var rightEdge=flank+bend;
				Color baseTone=viola ? top ? tint.Darkened(.296f) : k==0 ? Pearl : tint.Lightened(.178f) : tint;
				var middle=centre.Lerp(tip,.476f)+axis*r*.08f;
				var dot=viola?new Color("4a1f6b"):new Color("2437ac");
				Polygon(new[]{centre,a,middle},axis,dot,Finish.Flower);
				Polygon(new[]{centre,b,middle},axis,dot,Finish.Flower);
				Polygon(new[]{a,left,middle},axis,baseTone,Finish.Flower);
				Polygon(new[]{b,rightEdge,middle},axis,baseTone,Finish.Flower);
				Polygon(new[]{left,tip,middle},axis,baseTone.Lightened(.12f),Finish.Flower);
				Polygon(new[]{rightEdge,tip,middle},axis,baseTone.Lightened(.074f),Finish.Flower);
			}
		}
		else if (rim==GardenRim.Feather)
			Corolla(centre,axis,8,r*1.272f,r*.488f,r*.27f,tint,twist);
		else Corolla(centre,axis,5,r,r*.767f,r*.432f,tint,twist);
		Gem(centre+axis*(r*.134f),Vector3.One*(r*.183f),eye,Finish.Pollen);
	}
}
