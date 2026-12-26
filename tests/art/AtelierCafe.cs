using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// A curved canopy over the serving hatch. Keep the anchors and braces
	// rigid and let the hem move in the same gusts as the garden furniture.
	private void Canopy(Vector3 back,float width,float depth,float fall,Color dye,int ribbons=9)
	{
		var reach=Z*depth-Y*fall;
		float w=width*.5f;
		foreach (int s in new[]{-1,1})
		{
			var from=back+X*(s*w*.954f);
			Rod(from-Y*.483f,from+reach-Y*.023f,.019f,Dark,Finish.Iron,far?4:6);
			if (!far)
			{
				Rail(from+Y*.036f,from-Y*.535f,.079f,.087f,Beam);
				Rod(from,from+reach-Y*.019f,.017f,Brass,Finish.Brass,6);
				Orb(from+reach-Y*.033f-Z*.069f+X*(s*.081f),Vector3.One*.036f,Brass,Finish.Brass,6,3);
			}
		}
		if (!far) Rod(back+reach-X*(w+.043f)-Y*.027f-Z*.069f,back+reach+X*(w+.043f)-Y*.027f-Z*.069f,.021f,OakGold,Finish.Oak,8);
		_part=1;
		for (int k=0;k<ribbons;k++)
		{
			var kind=k%2==0?Finish.Awning:Finish.Cloth;
			var colour=k%2==0?dye:Pearl;
			var left=back+X*(width*k/ribbons-w);
			var right=back+X*(width*(k+1)/ribbons-w);
			int steps=far?1:4;
			Vector3 Top(float u)=>reach*u+Y*(.293f*u*(1-u));
			for (int j=0;j<steps;j++)
			{
				var a=Top((float)j/steps);
				var b=Top((float)(j+1)/steps);
				Face(left+a,right+a,right+b,left+b,Y,colour,kind);
			}
			Scallop(left+reach,right+reach,Z,.154f,colour,kind);
		}
		_part=0;
	}

	private void CafeRoof()
	{
		// A short, almost flat crown with a bell-shaped apron of blue slate.
		var slate=new Color("37697a");
		Block(Y*2.613f,new(1.829f,.123f,1.533f),Cream,Finish.Plaster);
		Block(Y*3.189f,new(1.173f,.078f,.881f),Spruce);
		var sizes=new[]{new Vector3(.968f,2.638f,.812f),new(.808f,2.766f,.652f),new(.638f,3.159f,.482f),new(.556f,3.229f,.401f)};
		for (int k=0;k<4;k++)
		{
			var d=Radial(Pi*k*.5f);
			var x=Y.Cross(d);
			Vector3 Rafter(int i,float u)=>sizes[i]*(Y+d+x*u);
			for (int r=0;r<3;r++)
			{
				Face(Rafter(r,-1),Rafter(r,1),Rafter(r+1,1),Rafter(r+1,-1),d,slate,Finish.Tile);
				if (far) continue;
				Rod(Rafter(r,1),Rafter(r+1,1),.044f,Patina,Finish.Brass,7);
				var n=(Rafter(r+1,0)-Rafter(r,0)).Cross(x).Normalized();
				if (n.Y<0) n=-n;
				int rows=r==1?4:1;
				int cols=k%2==0?8:11;
				for (int h=0;h<rows;h++)
				for (int j=0;j<cols;j++)
				{
					float a=2f*j/cols-1,b=2f*(j+1)/cols-1;
					Vector3 TileAt(float u,float v)=>Rafter(r,u).Lerp(Rafter(r+1,u),v)+n*.023f;
					var p=TileAt(a,(float)h/rows);
					var q=TileAt(b,(float)h/rows);
					var t=TileAt(a,(h+1f)/rows)-n*.011f;
					var u=TileAt(b,(h+1f)/rows)-n*.011f;
					var tone=Tint(slate,.146f);
					Face(p,q,u,t,n,tone,Finish.Tile);
					Face(p,q,q-n*.024f,p-n*.024f,d,tone.Darkened(.206f),Finish.Tile);
				}
			}
			if (far) continue;
			var peak=Rafter(3,1);
			Rod(peak,peak+Y*.145f,.022f,Brass,Finish.Brass,6);
			Orb(peak+Y*.145f,Vector3.One*.047f,Brass,Finish.Brass,7,3);
			for (int i=0;i<2;i++)
			{
				var rod=Y*(.021f+.087f*i);
				Rod(Rafter(3,-1)+rod,peak+rod,.016f,Spruce,Finish.Iron,6);
			}
			for (int j=0;j<6;j++)
			{
				var picket=Rafter(3,j/3f-1);
				Rod(picket,picket+Y*.105f,.009f,Brass,Finish.Brass,4);
			}
		}
	}

	private void CupSign()
	{
		var o=Y*2.948f+Z*.773f;
		Rod(o-Z*.122f,o,.301f,Brass,Finish.Brass,far?9:24);
		Rod(o-Z*.029f,o+Z*.027f,.266f,Spruce,Finish.Iron,far?9:24);
		var from=o+Z*.043f-Y*.086f-X*.022f;
		Twig(from,from+Y*.149f,.075f,.134f,Pearl,Finish.Plaster,far?7:13);
		Rod(from+Y*.145f,from+Y*.161f,.133f,Cream,Finish.Glass,far?6:15);
		Block(from-Y*.023f,new(.339f,.023f,.216f),Cream,Finish.Glass);
		if (far) return;
		Hoop(o+Z*.036f,.259f,.016f,.019f,Honey,Finish.Brass,28);
		Hoop(from+X*.137f+Y*.092f,.061f,.023f,.023f,Pearl,Finish.Plaster,12,-2.047f,1.992f);
		foreach(int i in new[]{-1,0,1})
		{
			var steam=from+Y*.202f+X*(i*.053f);
			var next=steam+Y*.047f+X*.018f;
			Rod(steam,next,.01f,Brass,Finish.Brass,6);
			Rod(next,next+Y*.049f-X*.02f,.01f,Brass,Finish.Brass,6);
		}
	}

	private void CoffeeHouse()
	{
		var mint=new Color("b0cca8");
		Block(Y*.103f,new(1.774f,.246f,1.374f),Limestone,Finish.Stone);
		Block(Y*.923f-Z*.127f,new(1.629f,1.404f,1.024f),Spruce);
		Block(Y*2.083f,new(1.683f,1.008f,1.297f),mint,Finish.Plaster);
		Block(Y*1.638f,new(1.776f,.151f,1.462f),Spruce);
		Block(Y*1.739f,new(1.826f,.068f,1.502f),Cream,Finish.Plaster);
		Block(Y*2.547f,new(1.736f,.118f,1.381f),SeaGlaze);
		foreach(int s in new[]{-1,1})
		{
			var wall=X*(s*.784f);
			var front=wall+Z*.56f;
			Block(front+Y*.881f,new(.132f,1.436f,.201f),Spruce);
			Block(wall+Y*.899f+Z*.394f,new(.099f,1.355f,.31f),Spruce);
			Block(front+Y*.251f,new(.186f,.321f,.263f),Patina);
			Casement(new(.365f*s,2.215f,.651f),Z,.444f,.47f,false);
			if (far)
			{
				Box(wall+Y*2.143f+X*(.067f*s),Z*.342f,Y*.213f,X*.024f,Window,Finish.Glass);
				Box(wall+Y*.936f+X*(.042f*s),Z*.287f,Y*.381f,X*.021f,Window,Finish.Glass);
				continue;
			}
			Casement(wall+Y*2.161f+X*(.058f*s),X*s,.483f,.501f,true);
			Casement(new(.419f*s,2.158f,-.656f),-Z,.48f,.466f);
			Casement(wall+Y*.948f-Z*.095f+X*(.032f*s),X*s,.614f,.738f);
			for (int j=0;j<2;j++)
			{
				var post=wall+Z*(j==0?.615f:-.615f);
				Rail(post+Y*1.744f,post+Y*2.554f,.118f,.15f,Honey);
				Block(post+Y*2.455f,new(.149f,.135f,.182f),Brass,Finish.Brass);
			}
			Rod(front+Z*.135f+Y*.394f,front+Z*.135f+Y*1.51f,.033f,Brass,Finish.Brass,7);
			Rail(front+Y*1.219f,front+Y*1.577f-X*(.307f*s),.08f,.118f,Honey);
		}
		TowerDoor(-Z*.645f+Y*.126f,-1);
		CafeRoof();
		CupSign();
		// Warm shop interior behind a shelf and a ridged counter.
		Block(new(0,1.063f,.401f),new(1.449f,.867f,.074f),Window,Finish.Glass);
		Block(new(0,.353f,.659f),new(1.474f,.523f,.521f),Patina);
		Block(new(0,.613f,.708f),new(1.558f,.081f,.604f),OakGold);
		if (!far)
		{
			for(int i=-4;i<=4;i++)
			{
				var p=new Vector3(i*.153f,.359f,.93f);
				Block(p,new(.14f,.38f,.04f),Spruce);
				Block(p+Z*.027f,new(.098f,.323f,.023f),Tint(Patina));
				Gem(p+Z*.047f,new(.036f,.061f,.014f),Brass,Finish.Brass);
			}
			Rail(new(-.744f,.156f,.95f),new(.744f,.156f,.95f),.096f,.066f,Beam);
			for (int k=-1;k<=1;k++) Block(new(k*.438f,1.072f,.454f),new(.053f,.863f,.041f),Chestnut);
			Block(new(0,1.05f,.506f),new(1.477f,.056f,.204f),Honey);
			for (int i=-3;i<=3;i++)
			{
				var jar=new Vector3(i*.172f,1.08f,.517f);
				var high=jar+Y*Range(.107f,.179f);
				Twig(jar,high,.049f,.061f,(i+3)%3==0?SeaGlaze:Pearl,Finish.Plaster,8);
				Rod(high,high+Y*.025f,.066f,Beam,Finish.Oak,8);
				Rod(high,high+Y*.047f,.023f,Brass,Finish.Brass,6);
			}
		}
		var counter=new Vector3(0,.654f,.784f);
		Pastry(counter-X*.442f);
		Lemonade(counter);
		MintTea(counter+X*.442f);
		Canopy(new(0,1.683f,.539f),1.765f,.534f,.31f,new("309c95"));
	}
}
