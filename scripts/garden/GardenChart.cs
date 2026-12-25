using Godot;
using static Godot.Mathf;

internal partial class GardenChart : Control
{
	internal GardenPlan Plan;
	private static readonly Color[] Colours = {
		new("597d59"), new("a2ce6b"), new("f2859c"), new("b35539"), new("26564c"),
		new("d2c49b"),new("ffbc50"),new("c6874d"),new("b34462"),new("48acb9")
	};

	public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

	public override void _Draw()
	{
		float radius = Size.Y / 16.4f;
		var shapes = new MapShapes();
		var center = Size * .5f;
		foreach (var cell in GardenPlan.Fields)
		{
			var piece = Plan.At(cell);
			Vector2 pos = center + new Vector2(1.5f*cell.Q,Sqrt(3)*(cell.R+.5f*cell.Q))*radius;
			shapes.Hex(pos,radius*.92f,Colours[(int)piece.Tool]);
			if (piece.Tool == GardenTool.Lantern) shapes.Dot(pos,radius*.58f,new("fff7a4"));
		}
		shapes.Dot(center,1.63f*radius,new("244332"));
		shapes.Dot(center,1.22f*radius,new("93b250"));
		shapes.Draw(GetCanvasItem());
	}
}
