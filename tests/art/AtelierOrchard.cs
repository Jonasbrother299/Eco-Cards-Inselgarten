using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// On magnolias the white-pink cups sit upright at the ENDS of bare
	// branches. Each fan of leaves opens from the twig below the cup.
	private void Magnolia()
	{
		var bark=new Color("80665a");
		var elbow=new Vector3(-.119f,.823f,.072f);
		var fork=new Vector3(.126f,1.719f,-.062f);
		var peak=new Vector3(-.074f,2.362f,.041f);
		Roots(elbow,.147f,bark);
		Branch(elbow,fork,.13f,.096f,bark);
		Branch(fork,peak,.097f,.061f,Tint(bark));
		for (int i=0;i<8;i++)
		{
			var ray=Radial(i*Spiral+.191f);
			var from=i<5?elbow.Lerp(fork,.084f+.173f*i):fork.Lerp(peak,.476f*(i-5));
			float spread=i<5?.948f:i==7?.126f:.609f;
			float h=i<5?1.498f+.079f*i:i==7?2.777f:2.271f;
			var o=ray*spread+Y*(h+.139f*Wave(i,3));
			var b=from.Lerp(o,.574f)+ray*.082f-Y*.116f;
			Branch(from,b,.073f,.048f,Tint(bark));
			Branch(b,o,.048f,.031f,bark);
			var leaf=new Color("3b7352").Lerp(new("72ae4d"),Wave(i,.348f));
			for (int j=0;j<4;j++)
			{
				int index=i*4+j;
				var dir=ray.Rotated(Y,j*Spiral);
				var basePoint=b.Lerp(o,.26f+.225f*j);
				var stalk=j==0?b:basePoint;
				var twig=stalk+dir*(.222f+.15f*Wave(index))+Y*(.174f+Wave(index,3.8f)*.258f);
				var axis=(Y+dir*(.139f+.614f*Wave(index,1.73f))).Normalized();
				var tip=twig+axis*.119f;
				if (far) Twig(stalk,tip,.027f,.009f,bark,Finish.Trunk,3);
				else
				{
					Twig(stalk,twig,.026f,.017f,Tint(bark),Finish.Trunk,5);
					Twig(twig,tip,.017f,.009f,Herb,Finish.Trunk,4);
				}
				var shoot=far?stalk.Lerp(tip,.721f):twig;
				for (int k=0;k<(far?5:10);k++)
				{
					var start=shoot.Lerp(stalk,.07f*k);
					var vein=Radial(Spiral*k+index)+Y*(.06f+.524f*Sin(2.64f*k+index));
					var length=.272f+.191f*Wave(k,index);
					_pose=new(Change.Foliage,start,Y,.866f);
					Blade(start,vein*length,.354f*length,Y,Tint(leaf,.184f),Finish.Leaves,.083f);
				}
				_pose=default;
				var blush=new Color("c25684").Lerp(new("ee86a7"),Wave(index,3.28f));
				_pose=new(Change.Blossom,tip,Y,.941f);
				MagnoliaCup(tip,axis,blush,.168f+.096f*Wave(index,.688f));
				_pose=default;
				if (far || index%2!=1) continue;
				// Slender unopened buds sit on the side shoots.
				var a=b.Lerp(o,.157f*j);
				var end=a+dir*.114f+Y*.242f;
				Twig(a,end,.018f,.007f,bark,Finish.Trunk,4);
				Orb(end,new(.043f,.099f,.043f),blush,Finish.Saucer,6,3,axis:Y+.29f*dir);
				Blade(end-Y*.091f,Y*.111f+dir*.042f,.032f,dir,Jade,Finish.Leaves,.019f);
			}
		}
	}

	private void MagnoliaCup(Vector3 start,Vector3 up,Color blush,float size)
	{
		var pink=blush.Lerp(new("ffdcde"),.486f);
		for (int k=0;k<(far?7:9);k++)
		{
			var d=Perp(up).Rotated(up,k*Spiral);
			float spread=k<3?.867f:k<6?.638f:.367f;
			float height=(k<3?.502f:k<6?.761f:1.04f)+.104f*Sin(k*1.713f+size);
			var side=up.Cross(d)*size;
			var outside=d*size;
			var axis=up*size;
			var face=up*spread-d*height;
			var tip=start+axis*height+outside*spread;
			var a=start+outside*(spread*.693f)+axis*(height*.597f);
			var light=Tint(new Color("ffe6e0"),.068f);
			float width=k>5?.213f:.339f;
			if (far)
			{
				Face(start,a-side*width,tip,a+side*width,face,k<3?pink:light,Finish.Saucer);
				continue;
			}
			var left=a-side*width;
			var right=a+side*width;
			var mid=a+outside*.112f-axis*.069f;
			var l=start.Lerp(left,.497f)+outside*.093f;
			var r=start.Lerp(right,.52f)+outside*.104f;
			Face(start,l,mid,r,face,blush,Finish.Saucer);
			Polygon(new[]{l,left,mid},face,pink,Finish.Saucer);
			Polygon(new[]{r,mid,right},face,pink,Finish.Saucer);
			var b=tip.Lerp(a,.182f);
			Face(mid,left,b-side*(width*.762f),tip,face,light,Finish.Saucer);
			Face(mid,tip,b+side*(width*.624f),right,face,light.Lightened(.056f),Finish.Saucer);
		}
		if (!far)
			Orb(start+up*size*.306f,new(.034f,.064f,.034f),GoldPollen,Finish.Fruit,6,3,axis:up);
	}

	private void LemonTree()
	{
		// Terracotta foot and rim, a separate glazed belly with a pale
		// slip pattern. The selected tint only reaches the glaze.
		int bands=far?10:21;
		var clay=new Color("bb5831");
		void Band(float bottom,float top,float r,float s,Color c,Finish finish)
		{
			for (int i=0;i<bands;i++)
			{
				var u=Radial(i*Tau/bands);
				var v=Radial((i+1)*Tau/bands);
				var n=u+v;
				Face(u*r+Y*bottom,v*r+Y*bottom,v*s+Y*top,u*s+Y*top,
					bottom==top?Y:n,c,finish);
			}
		}
		Band(-.029f,.117f,.303f,.319f,clay,Finish.Oak);
		Band(.095f,.376f,.319f,.456f,new("2f8d93"),Finish.Tile);
		Band(.376f,.5f,.456f,.469f,new("358689"),Finish.Tile);
		Band(.494f,.558f,.506f,.505f,clay,Finish.Oak);
		Band(.558f,.558f,.505f,.431f,new("eb924d"),Finish.Oak);
		Band(.508f,.558f,.42f,.431f,clay.Darkened(.417f),Finish.Dark);
		if (!far)
		{
			Band(.152f,.171f,.352f,.363f,Pearl,Finish.Oak);
			Band(.432f,.45f,.468f,.469f,Pearl,Finish.Oak);
			Band(.49f,.498f,.467f,.506f,clay.Darkened(.25f),Finish.Oak);
			for (int i=0;i<21;i++)
			{
				var d=Radial(i*Tau/21);
				var side=d.Cross(Y)*.061f;
				var mid=d*.425f+Y*.302f;
				var a=d*.048f+Y*.101f;
				Face(mid-a,mid-side,mid+a,mid+side,d,i%3==0?GoldPollen:Pearl,Finish.Oak);
			}
		}
		for (int i=0;i<bands;i++)
			Polygon(new[]{Y*.528f,Y*.519f+Radial(i*Tau/bands)*.429f,
				Y*.519f+Radial((i+1)*Tau/bands)*.429f},Y,Deep,Finish.Oak);
		if (!far)
			for (int i=0;i<6;i++) Rosette(Bed(i,6,.314f)+Y*.522f,.211f,6,Herb);
		var trunk=new Color("785539");
		var basePoint=Y*.494f;
		var first=new Vector3(.061f,1.158f,-.115f);
		var second=new Vector3(-.087f,1.721f,.114f);
		Branch(basePoint,first,.089f,.056f,trunk);
		Branch(first,second,.068f,.039f,trunk);
		for (int n=0;n<7;n++)
		{
			var dir=Radial(n*Spiral);
			var shade=new Color("1e6147").Lerp(new("619739"),Wave(n,.983f));
			var from=n<4?basePoint.Lerp(first,.719f+n*.094f):first.Lerp(second,(n-3f)/3);
			var crown=dir*(n<4?.563f:n<6?.412f:.136f)+Y*(1.304f+n*.118f);
			Branch(from,crown,.046f,.024f,trunk);
			// An open spray of broad leaves. Alternate upward and
			// drooping growth so we also see leaf edges from below.
			for (int k=0;k<6;k++)
			{
				var d=dir.Rotated(Y,Spiral*k);
				var tip=crown+d*(.16f+.166f*Wave(n,k))+Y*(.051f+.179f*Wave(n*k,3));
				Twig(crown,tip,.018f,.007f,trunk,Finish.Trunk,far?3:4);
				int pairs=far?6:15;
				for (int i=0;i<pairs;i++)
				{
					float t=(i+.28f)/pairs;
					float lift=Sin(k+i*2.612f+n*1.382f)*.936f+.182f;
					var ray=Radial(i*Spiral+1.446f*k+n)+Y*lift;
					var green=shade.Lerp(new("b7d355"),.39f*Wave(i,k));
					var start=tip.Lerp(crown,t);
					var aim=(ray+d*(1-t)*.479f).Normalized();
					float r=(.192f+.136f*Wave(i+k,n*3))*(far?1.194f:1f);
					Blade(start,aim*r,far?.162f:r*.387f,Y,Tint(green,.163f),Finish.Fir,.058f);
				}
				if (k>=2)
				{
					if (!far)
					{
						var p=tip+d*.136f+Y*.009f;
						Twig(tip,p,.006f,.003f,Green,Finish.Fir,3);
						Corolla(p,Y+d,5,.057f,.02f,.017f,Pearl,0,Finish.Fir);
						Gem(p+Y*.018f,Vector3.One*.013f,GoldPollen,Finish.Fruit);
					}
					continue;
				}
				var stem=tip+d*.087f-Y*.195f;
				Twig(tip,stem,.009f,.009f,Green,Finish.Fir,3);
				var axis=(-Y+d*.327f).Normalized();
				var o=stem+axis*.123f;
				var tint=new Color("e99805").Lerp(new("ffdc1d"),Wave(n,k));
				_pose=new(Change.Ripen,stem,Y,.487f);
				Orb(o,new(.092f,.132f,.092f),tint,Finish.Fruit,far?6:9,far?3:5,axis:axis);
				if (!far) Orb(o+axis*.119f,new(.031f,.036f,.031f),tint,Finish.Fruit,5,3,axis:axis);
				_pose=default;
			}
		}
	}
}
