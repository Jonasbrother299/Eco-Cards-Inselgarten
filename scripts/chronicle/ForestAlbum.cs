using Godot;
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using File = Godot.FileAccess;

internal sealed record ForestPhoto(Chapter Species, WildlifeMoment Moment,
	string Code, string Title, string Hint, string Note)
{
	public string Suffix => "-" + Code + ".png";
}

// The pictures themselves form the collection. The latest photograph goes
// on the page, older takes are kept in Postkarten. There is no second save
// file to fall out of sync when the player moves or deletes a picture.
internal sealed class ForestAlbum
{
	private const string Stamp = "yyyy-MM-dd-HHmmss-fff";
	private const string Prefix = "EcoCards-";
	public static string Folder => ProjectSettings.GlobalizePath("user://Postkarten");
	public static readonly ForestPhoto[] Subjects =
	{
		new(Chapter.Fox,WildlifeMoment.Home,"Fuchs-Bau","Am Wurzelbau",
			"Folge dem Fuchs vom Bau bis zur ersten Schnupperpause.",
			"Füchse ziehen ihre Jungen in geschützten Bauen auf. Manchmal übernehmen sie die Röhren anderer Tiere."),
		new(Chapter.Fox,WildlifeMoment.Crossing,"Fuchs-Steg","Leise Pfoten",
			"Erwische den Fuchs beim Traben auf den Holzbohlen.",
			"Beim Traben setzen Füchse die diagonal gegenüberliegenden Pfoten fast gleichzeitig auf."),
		new(Chapter.Fox,WildlifeMoment.Trust,"Fuchs-Ohren","Ganz Ohr",
			"Drücke am Ufer E und achte auf den schiefen Kopf.",
			"Ein Fuchs kann seine Ohren unabhängig voneinander drehen. So ortet er leises Rascheln im Gras."),

		new(Chapter.Butterfly,WildlifeMoment.Home,"Falter-Wiese","Die erste Blüte",
			"Fange den Start über der Blumenwiese am Waldrand ein.",
			"Schwalbenschwänze besuchen viele verschiedene Blüten. Ihre Raupen fressen zum Beispiel an Wilder Möhre und Fenchel."),
		new(Chapter.Butterfly,WildlifeMoment.Crossing,"Falter-Flug","Über dem Bach",
			"Warte auf die geschwungene Flugbahn über dem Wasser.",
			"Ein Falter bewegt Vorder- und Hinterflügel gemeinsam. Beim Gleiten kann er die Flügel ausgebreitet halten."),
		new(Chapter.Butterfly,WildlifeMoment.Trust,"Falter-Fluegel","Sonnenbad",
			"Drücke nach der Landung E, wenn sich die Flügel öffnen.",
			"Ausgebreitete Flügel helfen dem Falter, Sonnenwärme aufzunehmen. Die feinen Schuppen bilden sein Muster."),

		new(Chapter.Owl,WildlifeMoment.Home,"Kauz-Kronen","Zwischen Kronen",
			"Halte den Kauz kurz nach dem Abflug am Waldrand fest.",
			"Alte Bäume mit geräumigen Höhlen sind wertvolle Brutplätze für den Waldkauz."),
		new(Chapter.Owl,WildlifeMoment.Crossing,"Kauz-Flug","Lautlos",
			"Fotografiere den Gleitflug vor der Landung auf dem Ast.",
			"Die weichen Federn des Waldkauzes dämpfen Fluggeräusche. Kleine Zähnchen an den Flügelkanten brechen den Luftstrom auf."),
		new(Chapter.Owl,WildlifeMoment.Trust,"Kauz-Blick","Auf Empfang",
			"Lenke mit E den Blick des sitzenden Kauzes zu dir.",
			"Die Augen des Kauzes sind kaum beweglich. Um dich im Blick zu behalten, dreht er den Kopf."),

		new(Chapter.Duck,WildlifeMoment.Home,"Enten-Schilf","Aus dem Schilf",
			"Halte die Entenfamilie am äußeren Ufer fest.",
			"Stockenten bauen ihr Nest gut versteckt. Ihre Küken können schon kurz nach dem Schlüpfen schwimmen."),
		new(Chapter.Duck,WildlifeMoment.Crossing,"Enten-Spur","Im Kielwasser",
			"Fotografiere die Küken auf dem Weg zur Insel.",
			"Dicht hinter der Mutter nutzen die Küken ihre Wellen. So sparen sie beim Schwimmen Energie."),
		new(Chapter.Duck,WildlifeMoment.Trust,"Enten-Ruf","Alle beisammen",
			"Rufe am Steg mit E und beobachte die Küken.",
			"Entenküken erkennen den Ruf ihrer Mutter und suchen bei ihr Schutz, wenn Gefahr droht.")
	};

	// Keep one small thumbnail per subject in memory only. Managed bytes
	// live across scene changes without retaining a texture or a viewport.
	internal const int ThumbnailWidth = 512;
	private sealed record Thumb(string Path, DateTime WriteTime, int W, int H, byte[] Pixels);
	private static readonly Dictionary<ForestPhoto,Thumb> Previews = new();
	private readonly Dictionary<ForestPhoto,string> _pictures = new();
	public int Count => _pictures.Count;
	public int CountFor(Chapter species)
	{
		int total = 0;
		foreach (var subject in _pictures.Keys)
			if (subject.Species == species) total++;
		return total;
	}

	public static ForestPhoto Find(Chapter species, WildlifeMoment moment)
	{
		foreach (var subject in Subjects)
			if (subject.Species == species && subject.Moment == moment)
				return subject;
		return null;
	}

	public static string FileName(DateTime time, ForestPhoto subject) =>
		Prefix + time.ToString(Stamp,CultureInfo.InvariantCulture) + (subject?.Suffix ?? ".png");

	public static ForestPhoto Identify(string file)
	{
		if (!file.StartsWith(Prefix,StringComparison.Ordinal) || file.Length <= Prefix.Length+Stamp.Length)
			return null;
		var suffix = file.AsSpan(Prefix.Length+Stamp.Length);
		foreach (var subject in Subjects)
			if (suffix.SequenceEqual(subject.Suffix) &&
				DateTime.TryParseExact(file.AsSpan(Prefix.Length,Stamp.Length), Stamp,
					CultureInfo.InvariantCulture,DateTimeStyles.None,out _))
				return subject;
		return null;
	}

	public void Read() => ReadFrom(Folder);

	internal void ReadFrom(string folder)
	{
		_pictures.Clear();
		if (!DirAccess.DirExistsAbsolute(folder))
		{
			Previews.Clear();
			return;
		}
		using var directory = DirAccess.Open(folder);
		if (directory == null) return;
		string[] files = directory.GetFiles();
		Array.Sort(files,StringComparer.Ordinal);
		for (int i=files.Length-1; i>=0 && Count<Subjects.Length; i--)
		{
			var subject = Identify(files[i]);
			if (subject == null || Has(subject)) continue;
			string path = folder.PathJoin(files[i]);
			if (HasPngHeader(path))
				_pictures.Add(subject,path);
		}
		foreach (var subject in Subjects)
			if (!Has(subject)) Previews.Remove(subject);
	}

	public bool Has(ForestPhoto subject) => subject != null && _pictures.ContainsKey(subject);

	// Restrict preview decoding to bounded PNG files in the local album.
	private static bool HasPngHeader(string path)
	{
		using var file = File.Open(path,File.ModeFlags.Read);
		if (file == null || file.GetLength() is < 45 or > 134217728) return false;
		byte[] header = file.GetBuffer(24);
		if (header.Length != 24 || BinaryPrimitives.ReadUInt64BigEndian(header) != 0x89504E470D0A1A0A ||
			BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(12)) != 0x49484452) return false;
		uint w = BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(16));
		uint h = BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(20));
		return w is > 0 and <= 16384 && h is > 0 and <= 16384 && (ulong)w*h <= 35840000;
	}

	private static void Fit(Image image,int maxWidth)
	{
		int longest = Math.Max(image.GetWidth(),image.GetHeight());
		if (longest > maxWidth)
			image.Resize(Math.Max(1,image.GetWidth()*maxWidth/longest),
				Math.Max(1,image.GetHeight()*maxWidth/longest),Image.Interpolation.Bilinear);
		if (image.GetFormat() != Image.Format.Rgba8)
			image.Convert(Image.Format.Rgba8);
	}

	private static DateTime Modified(string path)
	{
		try { return System.IO.File.GetLastWriteTimeUtc(path); }
		catch (System.IO.IOException) { return default; }
		catch (UnauthorizedAccessException) { return default; }
	}

	// The viewport copy is no longer needed once the full PNG has been saved.
	internal static void Remember(ForestPhoto subject, string path, Image image)
	{
		if (subject == null) return;
		Fit(image, ThumbnailWidth);
		Previews[subject] = new(path, Modified(path), image.GetWidth(), image.GetHeight(), image.GetData());
	}

	internal static Texture2D Preview(string path)
	{
		if (!HasPngHeader(path)) return null;
		using var image = Image.LoadFromFile(path);
		if (image == null || image.IsEmpty()) return null;
		Fit(image,ThumbnailWidth);
		return ImageTexture.CreateFromImage(image);
	}

	public Texture2D Picture(ForestPhoto subject, int maxWidth)
	{
		if (!_pictures.TryGetValue(subject,out string path) || !HasPngHeader(path)) return null;
		bool thumbnail = maxWidth == ThumbnailWidth;
		if (thumbnail && Previews.TryGetValue(subject,out var saved) && saved.Path == path &&
			saved.WriteTime != default && saved.WriteTime == Modified(path))
		{
			using var thumb = Image.CreateFromData(saved.W,saved.H,false,Image.Format.Rgba8,saved.Pixels);
			return ImageTexture.CreateFromImage(thumb);
		}
		using var image = Image.LoadFromFile(path);
		if (image == null || image.IsEmpty()) return null;
		if (thumbnail) Remember(subject,path,image);
		else Fit(image,maxWidth);
		return ImageTexture.CreateFromImage(image);
	}
}
