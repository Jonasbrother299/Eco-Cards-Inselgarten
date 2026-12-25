using Godot;
using System;

// A page keeps one independent snapshot plus its previous edition. Only
// the explicit stamp action records an entry. Reopening offers a preview.
internal sealed class GardenArchive
{
	private readonly GardenSlot _file;
	private readonly int _project;
	internal GardenPlan Stored => _file.Plan;
	internal bool Damaged => _file.Damaged;
	internal bool Recovered => _file.Recovered;

	internal GardenArchive(int project,string path=null)
	{
		if (project<0 || project>=GardenProjects.Count) throw new ArgumentOutOfRangeException(nameof(project));
		_project=project;
		_file=new GardenSlot(path??ProjectSettings.GlobalizePath($"user://gartenalbum-{project+1}.txt"));
	}

	internal bool Record(GardenPlan design,bool replace=false)
	{
		if (design==null || !GardenProjects.Survey(design)[_project].Finished) return false;
		if ((Stored!=null || Damaged) && !replace) return false;
		return _file.PreserveDamaged() && _file.Save(design);
	}
}
