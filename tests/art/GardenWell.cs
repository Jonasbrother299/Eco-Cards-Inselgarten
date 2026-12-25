using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private void WishingWell()
	{
		// Two courses of staggered masonry and lighter coping stones.
		for (int course=0;course<3;course++)
		{
			int count = course==2 ? 11 : 13;
			float outer = course==2 ? .789f : .727f;
			float bottom = course==0 ? -.079f : course*.252f;
			float top = course==2 ? .693f : (course+1)*.252f;
			for (int j=0;j<count;j++)
			{
				float a = Tau*(j+course*.5f+.009f)/count;
				float b = a + Tau*(far?1f:.985f)/count;
				var u = new Vector3(Cos(a),0,Sin(a));
				var v = new Vector3(Cos(b),0,Sin(b));
				var colour = Tint(course==2 ? Limestone : new Color("969182"),.161f);
				float r = outer + Range(-.017f,.017f);
				var p = u*r;
				var q = v*r;
				Vector3 low=Y*bottom, high=Y*(top+Range(-.005f,.005f));
				var trim = far ? Vector3.Zero : .024f*Y;
				Vector3 i = u*.495f, k = v*.495f;
				Face(p+low,q+low,q+high-trim,p+high-trim,u,colour,Finish.Stone);
				Face(k+low,i+low,i+high,k+high,-u,colour.Darkened(.25f),Finish.Stone);
				Vector3 edge = p*(far?1f:.965f), tip = q*(far?1f:.965f);
				Face(edge+high,tip+high,k+high,i+high,Y,colour.Lightened(.11f),Finish.Stone);
				if (far) continue;
				Face(p+high-trim,q+high-trim,tip+high,edge+high,Y+u,colour.Lightened(.17f),Finish.Stone);
				Face(i+low,p+low,p+high-trim,i+high,u-v,colour.Darkened(.22f),Finish.Stone);
				Face(q+low,k+low,k+high,q+high-trim,v-u,colour.Darkened(.22f),Finish.Stone);
			}
		}

		Rod(Y*.445f,Y*.478f,.529f,new("429a92"),Finish.Basin,far?12:26);
		foreach (int side in new[] {-1,1})
		{
			float x = side*.618f;
			Rail(new(x,.655f,0),new(x,2.139f,0),.128f,.125f,Hazel);
			Block(new(x,.751f,0),new(.179f,.12f,.166f),Oxide,Finish.Iron);
			Rail(new(x,1.705f,-.574f),new(x,1.705f,.574f),.103f,.116f,Wood,X);
			foreach (int s in new[] {-1,1})
			{
				Rail(new(x,1.468f,0),new(x,1.72f,s*.362f),.073f,.091f,Honey,X);
				Rail(new(x,2.138f,0),new(x,1.684f,s*.636f),.111f,.113f,Hazel,X);
			}
			Rod(new(x-.108f,1.253f,0),new(x+.108f,1.253f,0),.111f,Oxide,Finish.Iron,far?6:10);
		}
		Rod(new(-.795f,1.253f,0),new(.802f,1.253f,0),.067f,Pine);
		Rail(new(.809f,1.253f,0),new(.806f,1.007f,.085f),.057f,.069f,Brass,X,Finish.Brass);
		Rod(new(.789f,1.007f,.085f),new(.997f,1.007f,.085f),.035f,Hazel,Finish.Oak,7);
		var fibre = new Color("dbab66");
		Rod(new(-.139f,1.253f,0),new(.129f,1.253f,0),.094f,fibre,Finish.Twine,far?7:14);
		Rod(new(.097f,1.253f,.081f),new(.097f,.756f,.081f),.018f,fibre,Finish.Twine,6);
		if (!far)
			for (int i=-4;i<=4;i++)
			{
				var o = new Vector3(i*.029f,1.253f,0);
				Rod(o-X*.01f,o+X*.01f,.098f,fibre.Lightened(.176f),Finish.Twine,12);
			}

		Vector3 c = new(.097f,.581f,.081f);
		Hoop(c+Y*.093f,.122f,.016f,.017f,Oxide,Finish.Iron,far?6:12,0,Pi);
		Rod(c-Y*.088f,c+Y*.092f,.124f,Honey,Finish.Oak,8);
		Rod(c+Y*.092f,c+Y*.098f,.109f,Deep,Finish.Dark,8);
		foreach (float y in new[] {-.062f,.074f})
			Rod(c+Y*(y-.016f),c+Y*(y+.017f),.135f,Oxide,Finish.Iron,8);

		foreach (int s in new[] {-1,1})
		{
			Vector3 pitch = new(0,-.52f,s*.716f);
			Vector3 normal = new(0,.716f,s*.52f);
			Box(new Vector3(0,2.134f,0)+pitch*.5f,X*.854f,pitch*.5f,normal*.04f,Beam);
			for (int k=0;k<4;k++)
			for (int j=0;j<8;j++)
			{
				float x = (j-3.5f)*.225f;
				var origin = new Vector3(x,2.134f,0)+pitch*(k*.247f+.154f)+normal*(.082f-.007f*k);
				if (far && j%2==1) continue;
				if (far) origin += X*.1125f;
				Box(origin,X*(far?.225f:.112f),pitch*Range(.14f,.171f),normal*.039f,Tint(Tile,.113f),Finish.Tile);
			}
		}
		Rod(new(-.934f,2.193f,0),new(.934f,2.193f,0),.086f,Tile.Lightened(.113f),Finish.Tile,far?6:10);
	}
}
