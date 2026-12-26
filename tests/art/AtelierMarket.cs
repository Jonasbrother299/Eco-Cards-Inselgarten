using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private static readonly Color CanvasRed=new("da4639"), CanvasWhite=new("ffedc5"),
		LimeGlaze=new("86b66e"), SeaGlaze=new("29848b");

	// The scalloped hem is shared by the awning and the parasol. Keep the
	// white ribbons on a separate finish so painting leaves clear stripes.
	private void Scallop(Vector3 a,Vector3 b,Vector3 normal,float depth,Color dye,Finish kind)
	{
		int count=far?3:6;
		Vector3 Rim(float t) => a.Lerp(b,t)-Y*(depth*(.34f+.66f*Sqrt(Max(0,4*t*(1-t)))));
		for (int i=0;i<count;i++)
		{
			float t=i/(float)count,u=(i+1f)/count;
			// A smooth rim at the seam and a free edge at the bottom.
			var p=Rim(t);
			var q=Rim(u);
			Face(a.Lerp(b,t),a.Lerp(b,u),q,p,normal,dye,kind);
			if (far) continue;
			Face(p,q,q-Y*.021f,p-Y*.021f,normal,CanvasWhite,Finish.Cloth);
		}
	}

	private void MarketStall()
	{
		// Side braces, counter, lapped boards and a second display shelf.
		foreach (int s in new[]{-1,1})
		{
			var ex=X*.79f*s;
			Rail(ex-Y*.035f-Z*.361f,ex+Y*1.915f-Z*.361f,.11f,.112f,Chestnut);
			Rail(ex-Y*.035f+Z*.471f,ex+Y*1.797f+Z*.471f,.098f,.094f,Chestnut);
			Rail(ex+Y*1.876f-Z*.38f,ex+Y*1.751f+Z*.621f,.086f,.083f,Hazel,X);
			Rail(ex+Y*1.265f-Z*.373f,ex+Y*1.817f+Z*.076f,.069f,.073f,Hazel,X);
			Rock(ex+Y*.078f+Z*.472f,new(.218f,.243f,.207f),Slate);
			Rock(ex+Y*.078f-Z*.361f,new(.218f,.243f,.207f),Slate);
			Rail(ex+Y*.157f-Z*.444f,ex+Y*.157f+Z*.63f,.088f,.1f,Chestnut,X);
		}
		Block(new(0,.348f,.241f),new(1.539f,.511f,.647f),Deep);
		Block(new(0,.636f,.275f),new(1.811f,.093f,.753f),Honey);
		Block(new(0,.934f,-.322f),new(1.637f,.066f,.32f),Hazel);
		for (int i=0;i<13;i++)
			Block(new((i-6)*.116f,.352f,.581f),new(.11f,.51f,.056f),OiledPlank(i));
		Rail(new(-.868f,.166f,.619f),new(.868f,.166f,.619f),.087f,.073f,Beam);
		Rail(new(-.899f,.614f,.64f),new(.899f,.614f,.64f),.091f,.061f,Hazel);
		if (!far)
		{
			for (int i=-1;i<=1;i++)
			{
				Vector3 center=new(i*.424f,.404f,.646f);
				// Carved sprigs, painted by hand on the front of the counter.
				Rail(center-Y*.134f,center+Y*.114f,.02f,.025f,Pine);
				foreach (int k in new[]{-1,1})
					Blade(center-Y*.081f,X*(k*.118f)+Y*.132f,.042f,Z,Cream,Finish.Plaster,.013f);
				Gem(center+Y*.083f,new(.048f,.058f,.024f),PeachGold,Finish.Brass);
			}
			for (int i=-2;i<=2;i++)
			{
				var jar=new Vector3(i*.248f,.979f,-.324f);
				var glaze=i%2==0?SeaGlaze:LimeGlaze;
				Orb(jar+Y*.12f,new(.097f,.166f,.099f),glaze,Finish.Brass,8,5);
				Rod(jar+Y*.221f,jar+Y*.304f,.064f,glaze,Finish.Brass,8);
				Rod(jar+Y*.296f,jar+Y*.334f,.076f,Honey,Finish.Oak,8);
				Rod(jar+Y*.108f,jar+Y*.134f,.101f,Cream,Finish.Plaster,8);
			}
		}

		// Stitched panels pass over the ridge and fall towards the customer.
		for (int i=0;i<9;i++)
		{
			float left=-.971f+i*.216f;
			Color fabric=(i%2==0?CanvasRed:CanvasWhite);
			var cloth=i%2==0?Finish.Awning:Finish.Cloth;
			Vector3 Fold(float x,float t)
			{
				float z=-.08f+t*(t<0?.584f:.818f);
				return new(left+x*.216f,2.127f-.33f*t*t+.029f*Sin(Pi*x)*(1-t*t),z);
			}
			int strips=far?1:3;
			int ribs=far?2:5;
			for (int r=-ribs;r<ribs;r++)
			{
				_part=1;
				for (int k=0;k<strips;k++)
				{
					float l=k/(float)strips,h=(k+1f)/strips;
					float a=r/(float)ribs,b=(r+1f)/ribs;
					Face(Fold(l,a),Fold(l,b),Fold(h,b),Fold(h,a),Y,fabric,cloth);
				}
			}
			_part=1;
			Scallop(Fold(0,1),Fold(1,1),Z,.194f,fabric,cloth);
			Scallop(Fold(0,-1),Fold(1,-1),-Z,.138f,fabric,cloth);
		}
		_part=0;
		foreach (int side in new[]{-1,1})
		{
			var edge=Z*(side>0?.683f:-.618f)+Y*1.766f;
			Rail(edge-X*1.002f,edge+X*1.002f,.068f,.067f,Chestnut);
			if (!far)
				foreach (int s in new[]{-1,1})
					Orb(edge+X*s,Vector3.One*.065f,Brass,Finish.Brass);
		}
		for (int i=0;i<3;i++) ProduceBin(new((i-1)*.477f,.691f,.346f),i);
	}

	private void ProduceBin(Vector3 origin,int basket)
	{
		var p=origin;
		Block(p,new(.431f,.039f,.499f),Deep);
		foreach (int s in new[]{-1,1})
		{
			var ex=p+X*(s*.203f);
			var ez=p+Z*(s*.233f);
			Rail(ez-X*.216f+Y*.068f,ez+X*.216f+Y*.068f,.131f,.032f,OakGold,Z,soft:false);
			Rail(ex-Z*.235f+Y*.063f,ex+Z*.235f+Y*.063f,.128f,.03f,Pine,X,soft:false);
			if (far) continue;
			foreach (int j in new[]{-1,1})
				Block(ex+Y*.079f+Z*(j*.229f),new(.038f,.182f,.049f),Hazel);
			for (int j=0;j<3;j++)
				Block(ez+Y*(.022f+.047f*j)+Z*(s*.018f),new(.418f,.008f,.009f),Hazel);
			Rod(ez-X*.081f+Y*.092f+Z*s*.017f,ez+X*.081f+Y*.092f+Z*s*.017f,.014f,Deep,Finish.Oak,5);
		}
		// The contents of one crate always share their material and bit.
		// Only the matching produce is visible when that bit is supplied.
		_part=basket;
		for (int n=0;n<6;n++)
		{
			var pos=p+X*((n%2==0?-.086f:.086f)+Range(-.011f,.011f))+Y*(.137f+Range(0,.044f))+Z*(n/2-1)*.138f;
			if (basket==2)
			{
				Rosette(pos-Y*.082f,.196f,far?4:9,Tint(SpringLeaf,.148f),Finish.Goods);
				Rosette(pos-Y*.022f,.163f,far?4:9,Tint(Herb,.162f),Finish.Goods);
				if (!far)
				{
					var bud=pos+Y*Range(.14f,.232f);
					Twig(pos,bud,.009f,.006f,Jade,Finish.Goods);
					Orb(bud,new(.025f,.047f,.025f),Pearl,Finish.Goods,5,3);
				}
			}
			else
			{
				var shade=basket==0?(n==2?SpringLeaf:BerryRed):Ochre;
				var radius=basket==0?new Vector3(.087f,.097f,.086f):new Vector3(.093f,.079f,.092f);
				if (far) Gem(pos,radius*1.3f,Tint(shade),Finish.Goods);
				else
				{
					Orb(pos,radius,Tint(shade,.13f),Finish.Goods,10,5,basket==1?.126f:.036f);
					var stem=pos+Y*.078f;
					Twig(stem,stem+Y*.048f+X*.019f,.011f,.008f,Beam,Finish.Goods,5);
					Blade(stem+Y*.022f,Radial(n*Spiral)*.093f+Y*.031f,.036f,Y,Tint(Jade),Finish.Goods,.016f);
				}
			}
		}
		_part=0;
	}
}
