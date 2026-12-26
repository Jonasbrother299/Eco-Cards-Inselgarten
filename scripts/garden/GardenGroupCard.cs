using Godot;
using static Godot.Mathf;
using static ForestUI;

// Shared by the clipboard and all three saved groups. The highlighted
// centre is the pivot. Free tiles are gaps in the stamp, including the oak.
internal partial class GardenGroupCard : Control
{
	private GardenGroup _group;
	private int _radius;
	internal GardenPaint Art;
	private readonly MapShapes _tiles=new();

	internal void ShowGroup(GardenGroup group,int radius=0)
	{
		if (_group==group && _radius==radius) return;
		_group=group;
		_radius=radius;
		QueueRedraw();
	}

	public override void _Draw()
	{
		int radius=Max(1,Max(_group?.Radius??1,_radius));
		float r=Min(Size.X,Size.Y)/(Sqrt(3)*2*radius+2);
		Vector2 Point(int q,int z) => Size*.5f+new Vector2(1.5f*q,Sqrt(3)*(z+q*.5f))*r;
		for (int q=-radius;q<=radius;q++)
		for (int z=-radius;z<=radius;z++)
		{
			if (Abs(q+z)>radius) continue;
			var at=Point(q,z);
			var part=_group?.At(new(q,z)) ?? default;
			if (q==0 && z==0) _tiles.Hex(at,.993f*r,Gold);
			bool blank=part.Empty;
			var tone=blank ? new Color("29544a") : new Color("93b97e");
			_tiles.Hex(at,(q==0 && z==0?.774f:.921f)*r,tone);
			if (part.Rim!=0) GardenMap.DrawRim(_tiles,at,r,part.Rim,63);
			if (blank) _tiles.Dot(at,.079f*r,q==0 && z==0?Gold:new("61816a"));
		}
		_tiles.Draw(GetCanvasItem());
		if (_group==null) return;
		for (int q=-radius;q<=radius;q++)
		for (int z=-radius;z<=radius;z++)
		{
			var part=_group.At(new(q,z));
			if (part.Empty) continue;
			var size=Vector2.One*((part.Rim!=0 ? 1.24f : 1.51f)*r);
			DrawTextureRectRegion(Art.Sheet,new(Point(q,z)-size*.5f,size),GardenPaint.Region(GardenPaint.Index(part)));
		}
	}
}
