using Godot;

internal partial class GardenProps
{
	private static readonly StringName Departure="departure", Ferry="ferry", Rowing="rowing";
	private MeshInstance3D _boat;

	// Only the craft which leaves its berth needs an independent bounds
	// check. All the idle boats keep sharing the two harbour materials.
	internal void Launch(HexCoord berth,GardenPiece article)
	{
		if (_boat==null)
		{
			_boat=new MeshInstance3D
			{
				Name="Ausfahrt", Mesh=GD.Load<Mesh>(Asset("Voyage")),
				MaterialOverride=_paint[(int)Coat.Harbour,0], ExtraCullMargin=3.24f
			};
			AddChild(_boat);
		}
		var anchor=_board.GetTileView(berth).GlobalPosition;
		for (int i=0;i<2;i++)
			_paint[(int)Coat.Harbour,i].SetShaderParameter(Departure,new Vector3(anchor.X,anchor.Z,1));
		int ink=article.Tool==GardenTool.Skiff?GardenPaint.Ink(article):0;
		_boat.SetInstanceShaderParameter(DyeKey,ink);
		_boat.Show();
	}

	internal void Sail(GardenVoyage.Pose pose,float time,float water)
	{
		_boat.Transform=new(new Basis(Vector3.Up,pose.Yaw),new(pose.Position.X,water,pose.Position.Y));
		_boat.SetInstanceShaderParameter(Rowing,new Vector4(time,pose.Speed,pose.Reach,1));
		if (_crossings==0) return;
		var at=_boat.GlobalPosition;
		for (int i=0;i<2;i++)
			_paint[(int)Coat.Harbour,i].SetShaderParameter(Ferry,new Vector2(at.X,at.Z));
	}

	internal void Moor()
	{
		if (_boat==null || !_boat.Visible) return;
		_boat.Hide();
		for (int i=0;i<2;i++)
		{
			var material=_paint[(int)Coat.Harbour,i];
			material.SetShaderParameter(Departure,Vector3.Zero);
			if (_crossings!=0) material.SetShaderParameter(Ferry,Vector2.Zero);
		}
	}
}
