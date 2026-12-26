using Godot;
using System;
using System.IO;
using File = System.IO.File;

// Disposable test profiles and the game use the same path through user://.
// If only the backup was readable, never rotate the damaged file over it.
internal sealed class GardenSlot
{
	public const int Count = 3;
	private readonly string _path;
	private bool _rotate;
	public int Number { get; }
	public GardenPlan Plan { get; private set; }
	public bool Recovered { get; private set; }
	public bool Damaged { get; private set; }

	public GardenSlot(int number) : this(number is >=1 and <=Count ?
		ProjectSettings.GlobalizePath($"user://inselgarten-{number}.txt") :
		throw new ArgumentOutOfRangeException(nameof(number)))
	{
		Number = number;
	}

	internal GardenSlot(string path,bool relative=false)
	{
		_path=path;
		Plan = Read(_path,relative);
		_rotate = Plan != null;
		if (Plan == null)
		{
			Plan = Read(_path+".bak",relative);
			Recovered = Plan != null;
			Damaged = Plan == null && (File.Exists(_path) || File.Exists(_path+".bak"));
		}
	}

	private static GardenPlan Read(string path,bool relative)
	{
		try
		{
			if (!File.Exists(path) || new FileInfo(path).Length>GardenPlan.MaxInput+3) return null;
			return GardenPlan.Parse(File.ReadAllText(path),relative);
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			GD.PushWarning($"Garten nicht lesbar: {e.Message}");
			return null;
		}
	}

	// Only after explicit confirmation in the garden shelf. Keep all original
	// bytes, even if neither file is recognisable as a garden.
	public bool PreserveDamaged()
	{
		if (!Damaged) return true;
		try
		{
			string suffix = ".defekt-" + Guid.NewGuid().ToString("N");
			foreach (string file in new[] { _path, _path+".bak" })
				if (File.Exists(file)) File.Copy(file,file+suffix,false);
			Damaged = false;
			return true;
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			GD.PushWarning($"Garten nicht gesichert: {e.Message}");
			return false;
		}
	}

	public bool Save(GardenPlan plan)
	{
		if (plan == null || Damaged) return false;
		try
		{
			File.WriteAllText(_path+".tmp",plan.Code);
			if (_rotate && File.Exists(_path))
				File.Replace(_path+".tmp",_path,_path+".bak");
			else
			{
				File.Move(_path+".tmp",_path,true);
				File.Copy(_path,_path+".bak",true);
			}
			Plan = plan;
			_rotate = true;
			Recovered = false;
			return true;
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			GD.PushWarning($"Garten nicht gespeichert: {e.Message}");
			return false;
		}
	}
}
