using Godot;
using System;

// Offset pairs for the moving Voronoi centres, shared by surface, rocks
// and river bed. One table of phases and one of seeds cover 128 cells.
// Cell (0,0) lives at texel (0,0). Negative coordinates wrap round to
// the far edge. The default river fits inside a single repeat.
internal static class RiverPhases
{
	private const int Size=128;
	private static Texture2D _motion, _seeds;
	private static float Fract(float x) => x - Mathf.Floor(x);

	internal static Vector2 Random(Vector2 cell)
	{
		float x=Fract(cell.X*.1031f), y=Fract(cell.Y*.1030f), z=Fract(cell.X*.0973f);
		float shift=x*(y+33.33f)+y*(z+33.33f)+z*(x+33.33f);
		x+=shift;
		y+=shift;
		z+=shift;
		return new(Fract((x+y)*z), Fract((x+z)*y));
	}

	internal static Vector4 Motion(Vector2 cell)
	{
		var p = Random(cell)*Mathf.Tau;
		return new(Mathf.Sin(p.X),Mathf.Sin(p.Y),Mathf.Cos(p.X),Mathf.Cos(p.Y));
	}

	internal static void Attach(params ShaderMaterial[] passes)
	{
		if (_motion==null)
		{
			var phases=new Half[Size*Size*4];
			var seeds=new Half[Size*Size*2];
			for (int y=0;y<Size;y++)
			for (int x=0;x<Size;x++)
			{
				Vector2 cell=new(x<Size/2?x:x-Size,y<Size/2?y:y-Size);
				int i=y*Size+x;
				var value=Motion(cell);
				phases[4*i]=(Half)value.X;
				phases[4*i+1]=(Half)value.Y;
				phases[4*i+2]=(Half)value.Z;
				phases[4*i+3]=(Half)value.W;
				seeds[2*i]=(Half)Random(cell).X;
				seeds[2*i+1]=(Half)Random(cell+new Vector2(19.37f,41.73f)).X;
			}
			_motion=Texture(phases,Image.Format.Rgbah);
			_seeds=Texture(seeds,Image.Format.Rgh);
		}
		foreach (var pass in passes)
		{
			pass?.SetShaderParameter("cell_phases",_motion);
			pass?.SetShaderParameter("cell_seeds",_seeds);
		}
	}

	private static Texture2D Texture(Half[] numbers,Image.Format format)
	{
		var bytes=System.Runtime.InteropServices.MemoryMarshal.AsBytes(numbers.AsSpan()).ToArray();
		using var image=Image.CreateFromData(Size,Size,false,format,bytes);
		return ImageTexture.CreateFromImage(image);
	}
}
