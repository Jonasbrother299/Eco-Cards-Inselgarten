using Godot;
using static Godot.Mathf;

// Raised emblems are drawn above the moving channel. Only the changing
// flower or focus mark needs redrawing, the water moves in the shader.
internal partial class RillCap : Node2D
{
	internal bool Spring, Flower;
	internal Season Season;
	internal float Bloom, Spark;
	internal int Hint, Relative;
	internal float Cursor;
	private static readonly Color Line = new("362318"), Dark = new("103633"), Brass = new("df9d41");

	public override void _Draw()
	{
		if (Spring) Fountain();
		if (Flower) Petals();
		if (Spark>0)
		{
			for (int k=0;k<6;k++)
			{
				Vector2 v = Vector2.Up.Rotated(k*Tau/6+.22f*Spark);
				Vector2 at = v*(82-34*Spark);
				var ink = new Color(ForestUI.Paper,Sin(Pi*Spark));
				DrawLine(at-v*7,at+v*7,ink,3,true);
				DrawLine(at-v.Orthogonal()*4,at+v.Orthogonal()*4,ink,2,true);
			}
		}
		if (Hint!=0) Arrow(Hint,Cursor>.9f ? ForestUI.Water : ForestUI.Mint);
		else if (Cursor>.9f) Arrow(1,ForestUI.Gold);
		else if (Cursor>.1f) Arrow(Relative,ForestUI.Mint);
	}

	private void Disk(Vector2 point,float size,Color tone) => DrawCircle(point,size,tone,true,-1,true);

	private void Arrow(int direction, Color tint)
	{
		float start = direction>0 ? -2.52f : -1.32f;
		float finish = start+1.23f;
		var tip = Vector2.Right.Rotated(direction>0 ? finish : start);
		var forward = tip.Rotated(direction*Pi/2);
		DrawArc(Vector2.Zero,76,start,finish,26,Line,14,true);
		DrawArc(Vector2.Zero,76,start,finish,26,tint,7,true);
		DrawColoredPolygon(new[] {tip*62-forward*6,tip*91-forward*6,tip*76+forward*17},Line);
		DrawColoredPolygon(new[] {tip*66-forward*4,tip*87-forward*4,tip*76+forward*13},tint);
	}

	private void Fountain()
	{
		Disk(new(0,4),49,Line);
		Disk(Vector2.Zero,48,Brass);
		Disk(Vector2.Zero,45,ForestUI.Gold);
		Disk(Vector2.Zero,42,Dark);
		var shape = new Vector2[25];
		shape[0] = new(0,-34);
		for (int k=1;k<=24;k++)
			shape[k] = new Vector2(0,9)+Vector2.Right.Rotated(-.58f+(k-1)/23f*(Pi+1.16f))*22;
		DrawColoredPolygon(shape,ForestUI.Water);
		for (int i=0;i<shape.Length;i++) shape[i] *= .86f;
		DrawColoredPolygon(shape,new Color("0cb2c4"));
		DrawArc(new(0,8),14,.41f,1.64f,12,Colors.White,4,true);
		Disk(new(4,-9),3.3f,ForestUI.Mint);
	}

	private void Petals()
	{
		Color petal = Season switch
		{
			Season.Spring => new("ff95ad"),
			Season.Summer => new("ffcb51"),
			Season.Autumn => new("ff8152"),
			_ => new("d1ebff")
		};
		float open = Bloom;
		Disk(new(0,4),32,Line);
		Disk(Vector2.Zero,32,Brass);
		Disk(Vector2.Zero,29,Dark);
		for (int i=0;i<5;i++)
		{
			float angle = i*Tau/5+.54f;
			var tip = Vector2.Right.Rotated(angle)*(43+open*12);
			Blade(tip,14,new Color("234e34"),new Color("639946"));
			DrawLine(Vector2.Zero,tip*.83f,new Color("bad17b"),2,true);
		}
		if (open<.08f)
		{
			Disk(Vector2.Zero,21,Line);
			Disk(Vector2.Zero,18,petal.Darkened(.25f));
			Disk(new(-5,-4),10,petal);
			DrawArc(new(0,-3),13,.02f,1.92f,14,petal.Lightened(.32f),3,true);
			return;
		}
		for (int i=0;i<6;i++)
		{
			float angle = i*Tau/6-.1f+open*.19f;
			var tip = Vector2.Right.Rotated(angle)*(21+open*(25+i%2*4));
			Blade(tip,10+open*10,petal.Darkened(.54f),petal);
		}
		Disk(Vector2.Zero,15,petal.Darkened(.48f));
		Disk(Vector2.Zero,12,Brass);
		Disk(new(-1,-1),8,ForestUI.Gold);
		for (int i=0;i<7;i++)
			Disk(Vector2.Right.Rotated(i*Tau/7)*11,2.1f,ForestUI.Paper);
	}

	private void Blade(Vector2 tip,float width,Color dark,Color fill)
	{
		Vector2 side = tip.Orthogonal().Normalized()*width;
		var polygon = new Vector2[20];
		for (int i=0;i<20;i++)
		{
			float a = Tau*i/20;
			polygon[i] = tip*(.5f+.5f*Cos(a))+side*(Sin(a)*(.79f+.22f*Cos(a)));
		}
		DrawColoredPolygon(polygon,dark);
		for (int i=0;i<polygon.Length;i++) polygon[i] = polygon[i]*.87f+tip*.06f;
		DrawColoredPolygon(polygon,fill);
		DrawLine(tip*.38f,tip*.84f,fill.Lightened(.39f),2,true);
	}
}
