using Godot;

public partial class BakeWildlife : Node
{
	public override void _Ready()
	{
		using var moss = new UnderstorySculpt().BakeMoss();
		using var cap = new UnderstorySculpt().BakeMushroom();
		if (!SaveStatic(moss,"Moss/Waldmoos") || !SaveStatic(cap,"mushroom/Violettling"))
			return;
		foreach (bool mature in new[] { false, true })
		{
			using var lily = new LilySculpt().Bake(mature);
			if (!SaveStatic(lily, "SpiderliliFlower/" + (mature ? "Spinnenlilie" : "Knospe")))
				return;
		}
		foreach (bool distant in new[] { false, true })
		{
			var fox = new CoatMesh(distant);
			FoxSculpt.Build(fox);
			var owl = new CoatMesh(distant);
			OwlSculpt.Build(owl);
			var butterfly = new CoatMesh(distant);
			ButterflySculpt.Build(butterfly);
			var mother = new CoatMesh(distant);
			var chick = new CoatMesh(distant);
			new DuckSculpt(mother,false).Build();
			new DuckSculpt(chick,true).Build();
			if (!Save(mother,"Stockente",distant) || !Save(chick,"Entenkueken",distant) ||
				!Save(fox, "Rotfuchs", distant) || !Save(owl, "Waldkauz", distant) ||
				!Save(butterfly, "Schwalbenschwanz", distant))
				return;
		}
		var den = new CoatMesh(false);
		HollowSculpt.Build(den);
		if (Save(den, "Wurzelbau", false, skinned: false))
			GetTree().Quit();
	}

	private bool SaveStatic(ArrayMesh mesh, string name)
	{
		string path = $"res://assets/models/plants/{name}.res";
		if (ResourceSaver.Save(mesh, path, ResourceSaver.SaverFlags.Compress) == Error.Ok)
			return true;
		GD.PushError("Fehler beim Speichern von ", path);
		GetTree().Quit(1);
		return false;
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
