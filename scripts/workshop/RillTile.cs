using Godot;
using static Godot.Mathf;

internal partial class RillTile : ColorRect
{
	private int _index;
	private const float TravelTime = .139f;
	private float _twist, _fill, _target, _delay, _highlight, _glint;
	private RillCap _cap;
	internal static Vector2 Point(HexCoord c) => new(Sqrt(3f)*(c.Q+.5f*c.R),1.5f*c.R);
	internal Vector2 Center => Position+Size*.5f;

	internal void SetUp(RillPuzzle game, int index, float radius, ShaderMaterial shared)
	{
		_index = index;
		Name = "Rinne"+index;
		MouseFilter = MouseFilterEnum.Ignore;
		Material = shared;
		_cap = new RillCap { Position = Size*.5f, Scale = Vector2.One*(radius/100f) };
		AddChild(_cap);
		_cap.Spring = index==0;
		_cap.Flower = game.Bed(index);
		_cap.Season = game.Season;
		_cap.Relative = game.PartnerStep(index,1);
		if (game.Mate[index]>=0)
		{
			Vector2 direction = Point(game.Cells[game.Mate[index]])-Point(game.Cells[index]);
			SetInstanceShaderParameter("partner",direction.Normalized());
		}
		Refresh(game,0,0,true);
	}

	internal void Refresh(RillPuzzle game, int step, int origin, bool instant=false)
	{
		int i = _index;
		float motif = i==0 ? 1 : game.Bed(i) ? 2 : game.BeltAt(i) ? 5 : game.Mate[i]>i ? 3 : game.Mate[i]>=0 ? 4 : 0;
		SetInstanceShaderParameter("channels",new Vector4(game.Ports(i),game.From[i],motif,i*.3181f));
		SetInstanceShaderParameter("bearing",game.TurnAt(i)*Pi/3f);
		int joined = 0;
		for (int edge=0;edge<6;edge++)
			if (game.Connected(i,edge)) joined |= 1<<edge;
		SetInstanceShaderParameter("joined",joined);
		if (step!=0) _twist-=step*Pi/3;
		float next = game.Depth[i]>=0 ? 1 : 0;
		if (instant)
		{
			_fill = next;
			_twist = 0;
			_delay = 0;
		}
		else if (_target!=next)
			_delay = next==0 ? 0 : .105f+TravelTime*Max(0,game.Depth[i]-origin);
		if (instant || next==0) _glint = 0;
		_target = next;
		ShowState();
		SetProcess(!IsZeroApprox(_twist) || _target!=_fill || _glint>0);
	}

	internal void Mark(float focus, int hint)
	{
		_highlight = _cap.Cursor = focus;
		_cap.Hint = hint;
		ShowState();
	}

	private void ShowState()
	{
		SetInstanceShaderParameter("motion",new Vector4(_twist,_fill,_highlight,_cap.Hint==0 || _highlight<.9f ? 0 : 1));
		_cap.Bloom = SmoothStep(.41f,1f,_fill);
		_cap.Spark = _glint;
		_cap.QueueRedraw();
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		// Adjacent channels fill in sequence. Carry fractional time across
		// their boundary even when a frame is longer than one tile.
		float flow = Max(0,dt-_delay);
		_delay = Max(0,_delay-dt);
		_glint = Max(0,_glint-dt*1.6f);
		float previous = _fill;
		_fill = MoveToward(_fill,_target,flow*(_target==0 ? 9f : 1f/TravelTime));
		if (_cap.Flower && _fill==1 && previous<1) _glint = 1;
		float speed = Max(2.6f,Abs(_twist)*15);
		_twist = MoveToward(_twist,0,dt*speed);
		ShowState();
		if (_twist==0 && _fill==_target && _glint==0) SetProcess(false);
	}
}
