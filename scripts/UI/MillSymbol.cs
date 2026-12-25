using Godot;
using static Godot.Mathf;
using static ForestUI;

// Small, resolution-independent marks. Only the wheel animates, and only on
// interaction. All pictures supplement labels, so colour is never required.
internal partial class MillSymbol : Control
{
	internal enum Mark { Bud, Sun, Leaf, Snow, Drop, Sprout, Wheel, Star }
	private Mark _mark;
	private Color _ink;
	private Tween _spin;

	public static Color Tone(Season season) => season switch
	{
		Season.Spring => Mint,
		Season.Summer => Gold,
		Season.Autumn => new("ffa374"),
		_ => Water
	};

	public static MillSymbol Put(Control parent, Mark mark, Color ink, float x, float y, float side)
	{
		var symbol = new MillSymbol
		{
			_mark = mark, _ink = ink, MouseFilter = MouseFilterEnum.Ignore,
			PivotOffset = new(side / 2,side / 2)
		};
		return Add(parent,symbol,x,y,side,side);
	}

	public void Spin()
	{
		_spin?.Kill();
		_spin = CreateTween().SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
		_spin.TweenProperty(this,"rotation",Rotation+Pi/2,.67);
	}

	public override void _Draw()
	{
		DrawSetTransform(Size/2,0,Size/64);
		void Line(Vector2 a, Vector2 b, float width = 3) => DrawLine(a,b,_ink,width,true);
		void Dot(Vector2 p, float r) => DrawCircle(p,r,_ink,true,-1,true);
		void Ring(float r,float w) => DrawCircle(Vector2.Zero,r,_ink,false,w,true);
		void Leaf(Vector2 a, Vector2 axis, float width)
		{
			Vector2 normal = axis.Normalized().Orthogonal()*width;
			DrawColoredPolygon(new[] { a, a+axis*.3f+normal*.66f, a+axis*.6f+normal*.74f,
				a+axis, a+axis*.59f-normal*.84f, a+axis*.24f-normal*.56f },_ink);
		}

		switch (_mark)
		{
			case Mark.Wheel:
				Ring(23,4);
				for (int i=0;i<8;i++)
				{
					Vector2 dir = Vector2.Up.Rotated(Tau*i/8);
					Line(dir*8,dir*22);
					Line(dir*25-dir.Orthogonal()*5,dir*28+dir.Orthogonal()*5,3);
				}
				Ring(6,4);
				break;
			case Mark.Sprout:
				Line(new(0,20),new(0,-6),4);
				Leaf(new(0,7),new(-24,-18),10);
				Leaf(new(0,-2),new(22,-21),11);
				Line(new(-14,22),new(14,22));
				break;
			case Mark.Drop:
				DrawColoredPolygon(new Vector2[] { new(-17,5),new(-13,-6),new(0,-28),
					new(13,-6),new(17,5),new(12,17),new(0,22),new(-12,17) },_ink);
				DrawArc(new(0,6),10,.78f*Pi,1.15f*Pi,8,Ink,3,true);
				Line(new(-23,26),new(23,26));
				break;
			case Mark.Bud:
				for (int i=0;i<5;i++)
				{
					Vector2 dir = Vector2.Up.Rotated(Tau*i/5);
					Leaf(dir*9,dir*19,11);
				}
				Dot(Vector2.Zero,6);
				break;
			case Mark.Sun:
				Ring(14,4);
				for (int i=0;i<12;i++)
				{
					Vector2 dir = Vector2.Up.Rotated(Tau*i/12);
					Line(dir*20,dir*(i%2 == 0 ? 29 : 25),3.7f);
				}
				break;
			case Mark.Leaf:
				var tip = new Vector2(18,-23);
				var basePoint = new Vector2(-14,17);
				Vector2 main = tip-basePoint;
				Line(basePoint-main*.24f,basePoint+main*.9f);
				for (int i=0;i<4;i++)
				{
					Vector2 v = main.Normalized();
					Vector2 point = basePoint+main*i*.17f;
					Leaf(point,v*15+v.Orthogonal()*(14-i*2),6);
					Leaf(point,v*15-v.Orthogonal()*(17-i*2),6);
				}
				Leaf(basePoint+main*.64f,main*.36f,6);
				break;
			case Mark.Snow:
				for (int i=0;i<6;i++)
				{
					Vector2 dir = Vector2.Up.Rotated(Tau*i/6);
					Line(Vector2.Zero,dir*28);
					Line(dir*15,dir*22-dir.Orthogonal()*7);
					Line(dir*15,dir*22+dir.Orthogonal()*7);
				}
				break;
			case Mark.Star:
				for (int i=0;i<4;i++)
					Leaf(Vector2.Zero,Vector2.Up.Rotated(Pi*i/2)*(i%2 == 0 ? 28 : 23),11);
				Dot(Vector2.Zero,10);
				break;
		}
	}
}
