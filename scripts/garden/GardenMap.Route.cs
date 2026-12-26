using Godot;
using static ForestUI;
using static Godot.Mathf;

internal partial class GardenMap
{
	private GardenPlan _routeSource;
	private HexCoord[] _routeMarks;
	private GardenRoute _track;
	private bool _rejected;
	private static readonly Color Crossing=new("ff9762");

	internal void ShowRoute(GardenPlan source,GardenRoute draft,HexCoord active,HexCoord[] marks,
		bool rejected,GardenWater water)
	{
		_stock.Hide();
		_detail.Hide();
		_routeSource=source;
		_track=draft;
		_active=active;
		_routeMarks=marks;
		_rejected=rejected;
		_plan=draft?.Plan??source;
		_flow=water;
		_brush=default;
		_pattern=GardenPattern.Single;
		_paths=_water=false;
		_origin=null;
		QueueRedraw();
	}

	private Color? MarkRoute(HexCoord p)
	{
		if (_routeSource==null) return null;
		if (_rejected && _active.Equals(p)) return Danger;
		if (_track==null || !_track.Cells.Contains(p)) return null;
		var old=_routeSource.At(p);
		var now=_plan.At(p);
		if (old.Tool!=GardenTool.Erase && old.Tool!=now.Tool) return Crossing;
		return old==now ? Paper : Water;
	}

	private void DrawRoute()
	{
		if (_track?.Valid!=true) return;
		var cells=_track.Cells;
		for (int i=1;i<cells.Count;i++)
		{
			var from=Point(cells[i-1]);
			var to=Point(cells[i]);
			var a=from.Lerp(to,.361f);
			var b=from.Lerp(to,.639f);
			_shapes.Strip(a,b,.292f*Unit,Ink);
			_shapes.Strip(a,b,.153f*Unit,Gold);
		}
	}

	private void DrawStops()
	{
		DrawArc(Point(_active),Unit*.766f,0,Tau,36,_rejected?Danger:Ink,2.4f,true);
		int size=RoundToInt(Unit*.405f);
		for (int i=0;i<_routeMarks.Length;i++)
		{
			bool last=i==_routeMarks.Length-1 && i>0;
			var place=Point(_routeMarks[i])+new Vector2(-.52f,-.41f)*Unit;
			DrawCircle(place,Unit*.408f,Ink,true,-1,true);
			DrawCircle(place,Unit*.315f,last?Gold:i==0?Mint:Paper,true,-1,true);
			var label=i==0?"A":last?"B":i.ToString();
			float width=Bold.GetStringSize(label,fontSize:size).X;
			DrawString(Bold,place+new Vector2(-width*.5f,.152f*Unit),label,fontSize:size,modulate:Ink);
		}
	}
}
