using Godot;

public partial class BakeWildlife : Node
{
	public override void _Ready()
	{
		foreach (bool mature in new[] { false, true })
		{
			string path = "res://assets/models/plants/SpiderliliFlower/" +
				(mature ? "Spinnenlilie.res" : "Knospe.res");
			using var lily = new LilySculpt().Bake(mature);
			if (ResourceSaver.Save(lily, path, ResourceSaver.SaverFlags.Compress) != Error.Ok)
			{
				GD.PushError("Spinnenlilie konnte nicht gespeichert werden.");
				GetTree().Quit(1);
				return;
			}
		}
		foreach (bool distant in new[] { false, true })
		{
			var fox = new CoatMesh(distant);
			FoxSculpt.Build(fox);
			var owl = new CoatMesh(distant);
			OwlSculpt.Build(owl);
			var butterfly = new CoatMesh(distant);
			ButterflySculpt.Build(butterfly);
			if (!Save(fox, "Rotfuchs", distant) || !Save(owl, "Waldkauz", distant) ||
				!Save(butterfly, "Schwalbenschwanz", distant))
				return;
		}
		var den = new CoatMesh(false);
		HollowSculpt.Build(den);
		if (Save(den, "Wurzelbau", false, skinned: false))
			GetTree().Quit();
	}

	private bool Save(CoatMesh geometry, string name, bool distant, bool skinned = true)
	{
		string path = WildlifeRig.Path(name, distant);
		GD.Print(path);
		using var mesh = geometry.Bake(skinned);
		var error = ResourceSaver.Save(mesh, path, ResourceSaver.SaverFlags.Compress);
		if (error == Error.Ok)
			return true;
		GD.PushError(path, " ", error);
		GetTree().Quit(1);
		return false;
	}
}
