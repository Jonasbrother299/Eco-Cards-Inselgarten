using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// Shop windows sit on a plane facing the street. Model the outer
	// frame and panes at both distances, reserving shutters, latches
	// and individual pieces of sash for the walk camera.
	private void Casement(Vector3 centre,Vector3 outwards,float width,float height,
		bool shutters=false,Color? paint=null)
	{
		var d=outwards;
		var side=Y.Cross(d);
		float w=width*.5f, h=height*.5f;
		Box(centre+d*.023f,side*(w+.037f),Y*(h+.042f),d*.038f,Chestnut);
		Box(centre+d*.061f,side*w,Y*h,d*.015f,Window,Finish.Glass);
		Box(centre+d*.082f,side*.022f,Y*h,d*.017f,Beam);
		Box(centre+d*.083f+Y*h*.247f,side*w,Y*.021f,d*.02f,Beam);
		if (far) return;
		Box(centre+d*.071f-Y*(h+.044f),side*(w+.083f),Y*.033f,d*.089f,Honey);
		Box(centre+d*.05f+Y*(h+.057f),side*(w+.063f),Y*.026f,d*.067f,Honey);
		foreach (int s in new[]{-1,1})
		{
			Box(centre+d*.053f+side*(s*(w+.025f)),side*.018f,Y*(h+.066f),d*.032f,Deep);
			if (!shutters) continue;
			var o=centre+d*.041f+side*(s*(w+.144f));
			var green=paint??Patina;
			Box(o,side*.096f,Y*(h+.059f),d*.034f,green.Darkened(.286f));
			for (int k=-3;k<=3;k++)
			{
				var beam=o+d*.04f+Y*(h*.265f*k);
				Box(beam,side*.088f,Y*(h*.126f)+d*.011f,d*.018f,Tint(green));
			}
			foreach (int k in new[]{-1,1})
			{
				Box(o+Y*k*(h+.012f)+d*.061f,side*.096f,Y*.032f,d*.016f,green);
				Gem(o+Y*k*(h+.012f)+d*.081f+side*s*.047f,new(.015f,.015f,.015f),Brass,Finish.Brass);
			}
		}
	}

	// Overlapping clay shingles. The lower edges follow the same pitch
	// as the underside and the sawn gable trim on both ends.
	private void VillageRoof(float eave,float rise,float width,float depth,Color tiles,
		bool sideways=false,int rows=6)
	{
		Vector3 across=sideways?Z:X;
		Vector3 ridge=sideways?X:Z;
		var up=Y*eave;
		float peak=eave+rise;
		foreach (int s in new[]{-1,1})
		{
			var axis=across*s;
			var slope=axis*width-Y*rise;
			var n=(Y*width+axis*rise).Normalized();
			var line=Y*peak+slope*.5f;
			Box(line-n*.028f,slope*.5f,ridge*depth,n*.057f,far?tiles:Deep,far?Finish.Tile:Finish.Oak);
			foreach (int k in new[]{-1,1})
			{
				Rail(up+axis*width+ridge*(k*depth),Y*peak+ridge*(k*depth),.091f,.081f,
					Honey,ridge,Finish.Oak,!far);
			}
			if (far) continue;
			Box(up+axis*(width-.015f)-Y*.041f,ridge*depth,Y*.024f,axis*.036f,Chestnut);
			int cols=8;
			for (int row=0;row<rows;row++)
			for (int i=0;i<cols+(row%2);i++)
			{
				float a=Max(-1,-1+(i-(row%2)*.5f)*2/cols),b=Min(1,-1+(i+1-(row%2)*.5f)*2/cols);
				float high=row/(float)rows;
				float low=(row+1.106f)/rows;
				Vector3 Shingle(float v,float h) => Y*peak+slope*h+ridge*v*depth;
				var top=n*.037f;
				var lip=n*Range(.066f,.079f);
				var p=Shingle(a,high)+top;
				var q=Shingle(b,high)+top;
				var r=Shingle(b,low-.014f)+lip;
				var t=Shingle(a,low-.014f)+lip;
				var centre=Shingle((a+b)*.5f,low)+lip+n*.003f;
				var colour=Tint(tiles,.107f);
				Polygon(new[]{p,q,r,centre,t},n,colour,Finish.Tile);
				Face(r,centre,centre-n*.043f,r-n*.043f,axis,colour.Darkened(.208f),Finish.Tile);
				Face(centre,t,t-n*.043f,centre-n*.043f,axis,colour.Darkened(.208f),Finish.Tile);
				Face(t,p,p-n*.025f,t-n*.042f,-ridge,colour.Darkened(.119f),Finish.Tile);
			}
		}
		float cap=depth+.069f;
		if (far) Rod(Y*peak-ridge*cap,Y*peak+ridge*cap,.076f,tiles,Finish.Tile,5);
		else for (int i=0;i<8;i++)
		{
			var a=Y*(peak+.042f)+ridge*cap*(i*.25f-1);
			Rod(a,a+ridge*(cap*.25f+.008f),Range(.079f,.088f),Tint(tiles.Lightened(.056f)),Finish.Tile,9);
		}
	}

	private void TownHouse()
	{
		var ivory=new Color("ffdfa9");
		var peach=new Color("f5a46f");
		Block(Y*.097f,new(1.71f,.257f,1.411f),BlueStone,Finish.Stone);
		Block(Y*.776f,new(1.519f,1.133f,1.228f),ivory,Finish.Plaster);
		Block(Y*1.891f,new(1.632f,1.11f,1.361f),peach,Finish.Plaster);
		Block(Y*1.333f,new(1.743f,.159f,1.483f),Chestnut);
		Block(Y*2.444f,new(1.768f,.102f,1.489f),Beam);
		Block(Y*.218f,new(1.666f,.096f,1.341f),Beam);
		foreach (int s in new[]{-1,1})
		{
			var front=Z*s*.682f;
			Polygon(new[]{front+Y*2.473f-X*.842f,front+Y*2.473f+X*.842f,front+Y*3.323f},front,ivory,Finish.Plaster);
			Port(front+Y*2.76f,Z*s,.151f);
			Casement(X*(s*.76f)+Y*.814f,X*s,.47f,.586f,true);
			Casement(X*(s*.816f)+Y*1.935f,X*s,.502f,.556f,true);
			foreach (int k in new[]{-1,1})
			{
				Block(X*k*.762f+Z*s*.624f+Y*.758f,new(.113f,1.166f,.126f),Beam);
				Block(X*k*.809f+Z*s*.662f+Y*1.906f,new(.115f,1.086f,.11f),Beam);
				Casement(front+X*(k*.374f)+Y*1.922f,Z*s,.403f,.592f);
				if (far) continue;
				var gable=front+Z*s*.044f;
				Rail(gable+Y*2.497f+X*k*.808f,gable+Y*3.321f,.069f,.066f,Beam);
				Rail(gable+Y*2.513f+X*k*.311f,gable+Y*2.998f+X*k*.311f,.047f,.042f,Chestnut);
				Rail(front+Y*1.412f+X*k*.611f,front+Y*1.599f+X*k*.796f,.066f,.058f,Chestnut);
				Rail(X*k*.822f+Y*1.427f+Z*s*.397f,X*k*.822f+Y*1.602f+Z*s*.638f,.076f,.068f,Chestnut,X);
				var basePost=X*k*.749f+Z*s*.62f;
				Rail(basePost+Y*.977f,basePost+Y*1.311f+Z*s*.121f,.092f,.101f,Honey,X);
			}
			Block(front+Y*1.924f,new(.085f,1.057f,.08f),Beam);
			if (!far)
			{
				Block(front+Y*2.486f,new(1.63f,.056f,.142f),Honey);
				Rail(front+Y*2.985f,front+Y*3.347f,.067f,.077f,Chestnut);
			}
		}
		TowerDoor(new(-.352f,.168f,.641f),1);
		Casement(new(.366f,.846f,.621f),Z,.469f,.569f);
		Casement(new(0,.813f,-.622f),-Z,.742f,.59f,true);
		VillageRoof(2.346f,1.118f,.997f,.817f,new("c7573b"));
		// Narrow flower balcony with turned uprights and space for the
		// player's choice of planter under each upstairs window.
		Block(new(0,1.414f,.818f),new(1.499f,.086f,.281f),Honey);
		Block(new(0,1.703f,.937f),new(1.552f,.06f,.065f),Chestnut);
		for (int i=-4;i<=4;i++)
		{
			if (far && i%4!=0) continue;
			var o=new Vector3(i*.171f,1.552f,.932f);
			Block(o,new(.048f,.264f,.048f),Beam);
			if (!far) Gem(o,new(.049f,.073f,.049f),Honey,Finish.Oak);
		}
		Block(new(.533f,2.966f,-.416f),new(.289f,.783f,.338f),ShadowStone,Finish.Stone);
		Block(new(.533f,3.346f,-.416f),new(.373f,.104f,.411f),BlueStone,Finish.Stone);
		if (far) return;
		Block(new(.533f,3.384f,-.416f),new(.167f,.051f,.265f),Shade,Finish.Dark);
		Rod(new(.831f,.106f,-.493f),new(.831f,2.444f,-.493f),.034f,Copper,Finish.Brass,8);
		Ivy(new(-.768f,.119f,.525f),new(-.788f,1.552f,.675f),.134f,14);
	}
}
