using Godot;
using static Godot.Mathf;

internal partial class GardenChart : Control
{
	internal GardenPlan Plan;
	private static readonly Color[] Tints = {
		Colors.White, new("ed3e45"),new("ffbc39"),new("7dc271"),
		new("38aeed"),new("be6af0"),new("fff0d9")
	};
	private static readonly Color[] Colours = {
		new("597d59"), new("a2ce6b"), new("f2859c"), new("b35539"), new("26564c"),
		new("d2c49b"),new("ffbc50"),new("c6874d"),new("b34462"),new("48acb9"),
		new("ad8dd7"),new("ffc242"),new("ef4426"),new("7672df"),new("e57881"),
		new("fff7d5"),new("c788d8"),new("ff9faf"),new("639639"),
		new("f585a7"),new("6f902f"),new("d24e23"),new("21543b"),new("609849"),
		new("a5314d"),new("f48323"),new("d44544"),new("ca4426"),
		new("c99d5c"),new("9d5a31"),new("306032"),new("257c76"),new("d2a952"),
		new("8fc6ad"),new("cf4f28"),new("d08346"),new("f9ba47"),
		new("53cae5"),new("1a98ae"),new("208792"),new("96d8ac"),new("567f70"),
		new("956441"),new("9ed5eb"),new("3b7273"),new("92a847"),
		new("c97049"),new("edbd5b"),new("ab83d1"),new("8d9288"),new("996248"),
		new("7b598a"),new("71a554"),new("ee4566"),new("efc675"),
		new("8476de"),new("f297bf"),new("ffbc27"),new("ed9954"),new("c38b51"),
		new("deb383"),new("2c86be"),new("369086"),new("e84e37"),
		new("f6dd51"),new("476fd6"),new("c34483"),new("f1848d"),new("ffd6db"),
		new("f8cb23"),new("d89732"),new("ef7739"),new("579b69"),
		new("d58558"),new("edc596"),new("ed975e"),new("b85429"),new("65bbc3"),
		new("e6c095"),new("c3749e"),new("e083a3"),new("479294")
	};

	public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

	internal static Color Fill(GardenPiece piece) =>
		piece.Tool==GardenTool.Erase && piece.Rim!=0 ? GardenMap.RimTone(piece.Rim) :
		piece.Tint==0 ? Colours[(int)piece.Tool] : Tints[piece.Tint];

	public override void _Draw()
	{
		float radius = Size.Y / 16.4f;
		var shapes = new MapShapes();
		var center = Size * .5f;
		foreach (var cell in GardenPlan.Fields)
		{
			var piece = Plan.At(cell);
			Vector2 pos = center + new Vector2(1.5f*cell.Q,Sqrt(3)*(cell.R+.5f*cell.Q))*radius;
			shapes.Hex(pos,radius*.92f,Fill(piece));
			if (piece.Rim!=0)
				GardenMap.DrawRim(shapes,pos,radius,piece.Rim,GardenEdging.Mask(Plan,cell));
			if (piece.Glows) shapes.Dot(pos,radius*.58f,new("fff7a4"));
		}
		shapes.Dot(center,1.63f*radius,new("244332"));
		shapes.Dot(center,1.22f*radius,new("93b250"));
		shapes.Draw(GetCanvasItem());
	}
}
