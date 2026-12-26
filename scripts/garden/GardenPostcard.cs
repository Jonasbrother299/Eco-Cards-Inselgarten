using Godot;
using System;
using System.Buffers.Binary;
using System.IO;
using System.Text;
using FileAccess = System.IO.FileAccess;

// Write a regular PNG with a single optional tEXt chunk immediately after
// IHDR. The payload is exactly the same printable code as the garden editor.
// Reading a plan never decodes pixels, follows links in metadata or inflates
// compressed input. Unknown layouts fall back to a plain photograph.
internal static class GardenPostcard
{
	public const string Suffix = "-Garten.png";
	private static ReadOnlySpan<byte> Label => "tEXtEcoCards-Garten\0"u8;
	private const int Header = 33;
	private static int Block(int length) => Label.Length + length + 8;

	public static GardenPlan FromBoard(BoardData board, Season season, bool evening, bool wheel)
	{
		var plan = new GardenPlan { Season = season, Evening = evening, Wheel = wheel };
		foreach (var cell in GardenPlan.Fields)
		{
			var tool = board.GetTile(cell)?.Plant?.Definition.Type switch
			{
				PlantType.Moss => GardenTool.Moss, PlantType.Flower => GardenTool.Flower,
				PlantType.Mushroom => GardenTool.Mushroom, PlantType.Birch => GardenTool.Birch,
				_ => GardenTool.Erase
			};
			if (tool != GardenTool.Erase) plan = plan.Place(cell,new(tool,0));
		}
		return plan;
	}

	private static uint PngCrc(ReadOnlySpan<byte> data)
	{
		// ISO 3309 CRC-32 over chunk type and payload (PNG specification).
		uint crc = uint.MaxValue;
		foreach (byte value in data)
		{
			crc ^= value;
			for (int i=0;i<8;i++)
				crc = (crc&1)!=0 ? (crc>>1)^0xedb88320u : crc>>1;
		}
		return ~crc;
	}

	public static bool Save(Image image,string path,GardenPlan plan,GardenView? view = null,FlightView? flight = null)
	{
		if (image == null || image.IsEmpty() || plan == null) return false;
		byte[] png = image.SavePngToBuffer();
		string code = plan.Code;
		if (png.Length < Header || code.Length is not (GardenPlan.LegacyLength or GardenPlan.ExtendedLength or GardenPlan.LayeredLength or GardenPlan.MixedLength)) return false;
		Span<byte> chunk = stackalloc byte[Block(code.Length)];
		BinaryPrimitives.WriteInt32BigEndian(chunk,chunk.Length-12);
		Label.CopyTo(chunk[4..]);
		Encoding.ASCII.GetBytes(code,chunk[(4+Label.Length)..^4]);
		BinaryPrimitives.WriteUInt32BigEndian(chunk[^4..],PngCrc(chunk[4..^4]));
		try
		{
			using var file = new FileStream(path,FileMode.CreateNew,FileAccess.Write);
			file.Write(png.AsSpan(0,Header));
			file.Write(chunk);
			if (flight is { InRange:true } fly) WriteFlight(file,fly);
			else if (view is { InRange:true } point) WriteView(file,point);
			file.Write(png.AsSpan(Header));
			return true;
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			GD.PushWarning($"Postkarte nicht gespeichert: {e.Message}");
			return false;
		}
	}

	// ecVp is a private, ancillary PNG chunk. The layout remains readable
	// by itself. Readers can skip this versioned, fixed-size viewpoint.
	private const int ViewBlock = 12+2+5*sizeof(float);

	private static void WriteView(FileStream stream,GardenView view)
	{
		Span<byte> bytes = stackalloc byte[ViewBlock];
		BinaryPrimitives.WriteInt32BigEndian(bytes,ViewBlock-12);
		"ecVp"u8.CopyTo(bytes[4..]);
		if (view.Pass==default)
		{
			bytes[8] = 1;
			bytes[9] = (byte)(view.Seated?1:0);
			BinaryPrimitives.WriteSingleBigEndian(bytes[10..],view.Ground.X);
			BinaryPrimitives.WriteSingleBigEndian(bytes[14..],view.Ground.Y);
		}
		else
		{
			// Version 4 stores an actual berth and a fraction of its
			// route. A free position on the water is never deserialised.
			bytes[8]=4;
			bytes[9]=(byte)view.Pass.Mode;
			BinaryPrimitives.WriteInt16BigEndian(bytes[10..],(short)view.Pass.Berth.Q);
			BinaryPrimitives.WriteInt16BigEndian(bytes[12..],(short)view.Pass.Berth.R);
			BinaryPrimitives.WriteSingleBigEndian(bytes[14..],view.Pass.Progress);
		}
		BinaryPrimitives.WriteSingleBigEndian(bytes[18..],view.Yaw);
		BinaryPrimitives.WriteSingleBigEndian(bytes[22..],view.Pitch);
		BinaryPrimitives.WriteSingleBigEndian(bytes[26..],view.Fov);
		BinaryPrimitives.WriteUInt32BigEndian(bytes[^4..],PngCrc(bytes[4..^4]));
		stream.Write(bytes);
	}

	// ecVp v2 (flight) and v3 (year) retain the fixed byte count. Older readers
	// can still recover the complete garden from the tEXt chunk.
	private static void WriteFlight(FileStream stream,FlightView flight)
	{
		Span<byte> bytes=stackalloc byte[ViewBlock];
		BinaryPrimitives.WriteInt32BigEndian(bytes,ViewBlock-12);
		"ecVp"u8.CopyTo(bytes[4..]);
		bytes[8]=(byte)(flight.Year?3:2);
		bytes[9]=(byte)flight.Shot;
		BinaryPrimitives.WriteInt32BigEndian(bytes[10..],flight.Selection.Q);
		BinaryPrimitives.WriteInt32BigEndian(bytes[14..],flight.Selection.R);
		BinaryPrimitives.WriteSingleBigEndian(bytes[18..],flight.Progress);
		BinaryPrimitives.WriteSingleBigEndian(bytes[22..],flight.Zoom);
		BinaryPrimitives.WriteInt32BigEndian(bytes[26..],flight.Rate);
		BinaryPrimitives.WriteUInt32BigEndian(bytes[^4..],PngCrc(bytes[4..^4]));
		stream.Write(bytes);
	}

	private static GardenView? ReadView(FileStream stream,out FlightView? flight)
	{
		flight=null;
		if (stream.Length-stream.Position<ViewBlock+12) return null;
		Span<byte> bytes = stackalloc byte[ViewBlock];
		stream.ReadExactly(bytes);
		if (BinaryPrimitives.ReadInt32BigEndian(bytes)!=ViewBlock-12 ||
			!bytes[4..8].SequenceEqual("ecVp"u8) ||
			BinaryPrimitives.ReadUInt32BigEndian(bytes[^4..])!=PngCrc(bytes[4..^4])) return null;
		if (bytes[8] is 2 or 3)
		{
			FlightView point=new(bytes[9],new(BinaryPrimitives.ReadInt32BigEndian(bytes[10..]),
				BinaryPrimitives.ReadInt32BigEndian(bytes[14..])),
				BinaryPrimitives.ReadSingleBigEndian(bytes[18..]),
				BinaryPrimitives.ReadSingleBigEndian(bytes[22..]),
				BinaryPrimitives.ReadInt32BigEndian(bytes[26..]),bytes[8]==3);
			if (point.InRange) flight=point;
			return null;
		}
		GardenPass pass=default;
		Vector2 at=Vector2.Zero;
		if (bytes[8]==4)
		{
			pass=new((GardenOuting)bytes[9],new(BinaryPrimitives.ReadInt16BigEndian(bytes[10..]),
				BinaryPrimitives.ReadInt16BigEndian(bytes[12..])),BinaryPrimitives.ReadSingleBigEndian(bytes[14..]));
			if (!pass.InRange) return null;
		}
		else if (bytes[8]==1 && bytes[9]<=1)
			at=new(BinaryPrimitives.ReadSingleBigEndian(bytes[10..]),BinaryPrimitives.ReadSingleBigEndian(bytes[14..]));
		else return null;
		GardenView view = new(at,
			BinaryPrimitives.ReadSingleBigEndian(bytes[18..]),
			BinaryPrimitives.ReadSingleBigEndian(bytes[22..]),
			BinaryPrimitives.ReadSingleBigEndian(bytes[26..]),bytes[8]==1 && bytes[9]!=0,pass);
		return view.InRange ? view : null;
	}

	public static GardenPlan Read(string path) => Read(path,out _);

	public static GardenPlan Read(string path,out GardenView? view) => Read(path,out view,out _);

	public static GardenPlan Read(string path,out GardenView? view,out FlightView? flight)
	{
		view = null;
		flight = null;
		if (string.IsNullOrEmpty(path) || !path.EndsWith(".png",StringComparison.OrdinalIgnoreCase)) return null;
		try
		{
			using var stream = new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
			if (!stream.CanSeek || stream.Length<Header+Block(GardenPlan.LegacyLength)+24 || stream.Length>134217728) return null;
			Span<byte> prefix = stackalloc byte[Header+4];
			stream.ReadExactly(prefix);
			if (BinaryPrimitives.ReadUInt64BigEndian(prefix)!=0x89504E470D0A1A0A ||
				BinaryPrimitives.ReadUInt32BigEndian(prefix[8..])!=13 ||
				!prefix[12..16].SequenceEqual("IHDR"u8) ||
				BinaryPrimitives.ReadUInt32BigEndian(prefix[29..])!=PngCrc(prefix[12..29])) return null;
			// Only the four known lengths may reach the stack allocation. The
			// viewpoint begins immediately after the validated tEXt block.
			int size = BinaryPrimitives.ReadInt32BigEndian(prefix[Header..]);
			if (size!=Block(GardenPlan.LegacyLength)-12 && size!=Block(GardenPlan.ExtendedLength)-12 &&
				size!=Block(GardenPlan.LayeredLength)-12 && size!=Block(GardenPlan.MixedLength)-12) return null;
			if (stream.Length<Header+size+12+24) return null;
			Span<byte> chunk = stackalloc byte[size+8];
			stream.ReadExactly(chunk);
			if (!chunk.StartsWith(Label) ||
				BinaryPrimitives.ReadUInt32BigEndian(chunk[^4..])!=PngCrc(chunk[..^4])) return null;
			var spot = ReadView(stream,out var route);
			stream.Seek(-12,SeekOrigin.End);
			Span<byte> end = stackalloc byte[12];
			stream.ReadExactly(end);
			if (BinaryPrimitives.ReadUInt32BigEndian(end)!=0 || !end[4..8].SequenceEqual("IEND"u8) ||
				BinaryPrimitives.ReadUInt32BigEndian(end[8..])!=0xae426082) return null;
			var plan = GardenPlan.Parse(Encoding.ASCII.GetString(chunk[Label.Length..^4]));
			if (plan!=null)
			{
				if (spot is { Pass:var pass } && pass!=default && !pass.Accepts(plan.At(pass.Berth).Tool)) spot=null;
				view=spot;
				flight=route;
			}
			return plan;
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
		{
			return null;
		}
	}
}
