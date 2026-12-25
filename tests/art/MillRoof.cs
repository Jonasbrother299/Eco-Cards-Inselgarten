using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private void Roof()
	{
		foreach (int s in new[] {-1,1})
		{
			var high = new Vector3(0,5.51f,.431f);
			var low = new Vector3(2.893f*s,2.573f,.431f);
			Slope(high,low,5.207f,13,16);
			var trim = low-Z*.12f;
			Rail(trim,trim-Z*5.13f,.164f,.19f,Deep,Y);
			for (int k=0;k<8;k++)
			{
				Vector3 tail = low-Z*(.331f+k*.668f);
				Rail(tail-X*(s*.41f)+Y*.211f,tail-Y*.134f,.133f,.126f,Tint(Beam));
			}
		}
		for (int i=0;i<13;i++)
		{
			float z = .548f-i*.417f;
			Rod(new(0,5.542f,z),new(0,5.559f,z-.462f),.154f,Tint(Tile),Finish.Tile,far ? 5 : 10);
		}
	}

	// Overlapping, staggered clay shingles. The far roof retains the same
	// silhouette and the dark shadow of the front boards at the eaves.
	private void Slope(Vector3 high,Vector3 low,float length,int rows,int columns)
	{
		Vector3 run = low-high;
		Vector3 down = run.Normalized();
		Vector3 up = Z.Cross(down)*Sign(run.X);
		var back = -Z*length;
		var lower = low-up*.118f;
		var upper = high-up*.118f;
		Face(high,low,low+back,high+back,up,far ? Tile : Deep,Finish.Tile);
		Face(upper,lower,lower+back,upper+back,-up,Deep);
		Face(lower,lower+back,low+back,low,down,Wood);
		Rail(lower,upper,.184f,.147f,Wood);
		Rail(lower+back,upper+back,.184f,.151f,Beam);
		if (far)
		{
			for (int i=1;i<5;i++)
			{
				Vector3 edge = high+run*(i/5f);
				Rail(edge,edge+back,.05f,.046f,Tile.Darkened(.29f),up,Finish.Tile);
			}
			return;
		}
		Rail(lower+up*.067f+Z*.069f,upper+up*.067f+Z*.069f,.027f,.037f,Honey);
		var step = run/rows;
		float w = length/columns;
		for (int j=0;j<rows;j++)
		{
			float shift = (j%2)*.5f;
			for (int i=0;i<=columns;i++)
			{
				float z0 = Max(0,(i-shift)*w);
				float z1 = Min(length,(i+1-shift)*w);
				if (z1-z0<.04f) continue;
				var top = high+step*j-Z*(z0+.001f)+up*.044f;
				var bottom = top+step+down*Range(.063f,.097f)+up*Range(.039f,.059f);
				var end = -Z*(z1-z0-.003f);
				var a = bottom-down*.072f;
				var b = bottom+end*.175f;
				var c = bottom+end*.825f;
				var d = a+end;
				Color color = Tint(Tile,.142f);
				if (j>=rows-4 && Range(0,1)<.107f)
					color = color.Lerp(new Color("7d7a31"),.65f);
				Polygon(new[] { top,a,b,c,d,top+end },up,color,Finish.Tile);
				var drop = -up*.058f;
				Face(top,a,a+drop,top+drop,Z,color.Darkened(.15f),Finish.Tile);
				Face(top+end,d,d+drop,top+end+drop,-Z,color.Darkened(.179f),Finish.Tile);
				Face(a,b,b+drop,a+drop,down,color.Darkened(.172f),Finish.Tile);
				Face(c,d,d+drop,c+drop,down,color.Darkened(.152f),Finish.Tile);
				Face(b,c,c+drop,b+drop,down,color.Darkened(.15f),Finish.Tile);
			}
		}
	}

	private void Chimney()
	{
		const float x = 1.314f, z = -2.94f;
		Block(new(x,4.658f,z),new(.686f,1.932f,.655f),Dark,Finish.Stone);
		var brick = new Color("b09376");
		for (int j=0;j<7;j++)
		{
			float y = 4.12f+j*.225f;
			if (far)
			{
				Block(new(x,y,z),new(.733f,.214f,.724f),Tint(brick),Finish.Stone);
				continue;
			}
			float split = j%2==0 ? .43f : .68f;
			foreach (int side in new[] {-1,1})
			{
				Rock(new(x-.39f*(1-split),y,z+side*.261f),new(split*.793f,.232f,.271f),Tint(brick,.22f));
				Rock(new(x+.39f*split,y,z+side*.261f),new((1-split)*.795f,.238f,.274f),Tint(brick,.24f));
				Rock(new(x+side*.264f,y,z),new(.278f,.239f,.412f),Tint(brick,.2f));
			}
		}
		Block(new(x,5.616f,z),new(.856f,.161f,.812f),Cool,Finish.Stone);
		Block(new(x,5.73f,z),new(.724f,.146f,.751f),Dark,Finish.Stone);
		for (int i=-1;i<=1;i+=2)
			Block(new(x+.287f*i,5.862f,z),new(.125f,.22f,.704f),Cool,Finish.Stone);
		Rock(new(x,6.016f,z),new(1.02f,.201f,.971f),new("a19982"));
	}

	// A covered millrace steps out over the old bank. Its bearing on the
	// riverside and the outboard stone pier share the wheel's exact axis.
	private void Annex()
	{
		var p = WaterMill.Hub;
		const float height = 1.56f;
		Block(new(3.393f,.36f,-.372f),new(2.03f,1.147f,4.126f),Dark,Finish.Stone);
		Block(new(3.368f,height,-.32f),new(1.973f,1.354f,4.072f),Cream.Darkened(.1f),Finish.Plaster);
		foreach (float x in new[] {2.452f,3.54f,4.34f})
		{
			Rail(new(x,.617f,1.716f),new(x,2.67f-(x-2.452f)*.299f,1.716f),.176f,.194f,Beam);
			if (far) continue;
			int n = x<4.2f ? 3 : 1;
			for (int k=0;k<n;k++)
			{
				for (int j=0;j<3;j++)
					Rock(new(x+k*.314f,.096f+j*.298f,1.671f),
						new(.362f,.335f,.327f),Tint(Cool,.169f));
			}
		}
		foreach (float y in new[] {.88f,2.027f})
		{
			Rail(new(2.272f,y,1.721f),new(4.434f,y,1.721f),.128f,.194f,Deep);
			Rail(new(4.331f,y,1.796f),new(4.331f,y,-2.433f),.151f,.16f,Wood,X);
		}
		for (int i=0;i<4;i++)
		{
			float z = 1.627f-1.305f*i;
			Rail(new(4.343f,.192f,z),new(4.343f,2.175f,z),.152f,.149f,Beam,X);
			if (i>=3) continue;
			Rail(new(4.348f,.91f,z-.062f),new(4.348f,2.04f,z-1.275f),.126f,.148f,Wood,X);
			if (far) continue;
			for (int j=0;j<3;j++)
				for (int k=0;k<2;k++)
					Rock(new(4.379f,j*.308f+.093f,z-.357f-k*.65f),new(.262f,.336f,.669f),Tint(Cool,.15f));
		}
		Slope(new(2.193f,3.038f,2.015f),new(4.704f,2.18f,2.015f),4.687f,8,14);
		Rail(new(4.628f,2.065f,1.99f),new(4.628f,2.065f,-2.514f),.131f,.172f,Beam,X);
		Block(new(p.X,1.184f,1.763f),new(.708f,.596f,.372f),Deep);
		Block(new(p.X,p.Y,1.949f),new(.492f,.491f,.068f),Iron,Finish.Iron);
		float bearing = p.Z+.656f;
		Block(new(p.X,.331f,bearing),new(.455f,1.152f,.391f),Dark,Finish.Stone);
		for (int i=0;i<5;i++)
			Rock(new(p.X,i*.234f-.049f,bearing),new(.789f-.04f*i,.258f,.551f-.034f*i),Tint(Cool,.27f));
		Block(new(p.X,p.Y-.109f,bearing),new(.59f,.216f,.203f),Deep);
		Hoop(new(p.X,p.Y,bearing),.215f,.065f,.12f,Iron,Finish.Iron,far ? 8 : 18,from:0,to:Pi);
		foreach (int s in new[] {-1,1})
			Rod(new(p.X+.222f*s,p.Y-.057f,bearing),new(p.X+.222f*s,p.Y+.044f,bearing),
				.04f,Brass,Finish.Brass,7);
	}
}
