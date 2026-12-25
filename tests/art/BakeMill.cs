using Godot;

public partial class BakeMill : Node
{
	public override void _Ready()
	{
		foreach (bool far in new[] { false, true })
		foreach (bool wheel in new[] { false, true })
		{
			using var joinery = new MillJoinery(far);
			using var mesh = joinery.Bake(wheel);
			var path = WaterMill.MeshPath(wheel,far);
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
