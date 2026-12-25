using Godot;

public partial class BakeGarden : Node
{
	public override void _Ready()
	{
		foreach (bool far in new[] { false, true })
		foreach (string item in new[] { "Stones",GardenProps.Link,"Lantern","Bench","Arbor","Well" })
		{
			using var joinery = new MillJoinery(far);
			using var mesh = joinery.Furniture(item);
			var path = GardenProps.Asset(item,far);
			GD.Print($"{path}: {mesh.SurfaceGetArrayIndexLen(0)/3} triangles");
			if (ResourceSaver.Save(mesh,path,ResourceSaver.SaverFlags.Compress) != Error.Ok)
			{
				GD.PushError("Could not save ",path);
				GetTree().Quit(1);
				return;
			}
		}
		GetTree().Quit();
	}
}
