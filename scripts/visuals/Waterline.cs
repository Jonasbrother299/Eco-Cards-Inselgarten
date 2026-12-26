using Godot;
using System;
using static Godot.Mathf;
using Bytes=System.Numerics.Vector<byte>;

// One metre of unsigned distance around the actual waterline, independent
// of the viewing angle. No frame or screen texture needs to be read back.
// Orthogonal texel centres and negative world coordinates share one map.
internal sealed class Waterline
{
	internal const int Side=1024;
	private const int Radius=15, Width=32;
	private static readonly byte[][] Brushes=MakeBrushes();
	private readonly float _level;
	internal readonly byte[] Pixels=new byte[Side*Side];
	internal readonly Vector4 Space;
	internal bool Any { get; private set; }

	internal Waterline(Vector3 centre,float extent)
	{
		float scale=1f/(2*Max(extent+2,16));
		Space=new(centre.X,centre.Z,scale,Radius/(Side*scale));
		_level=centre.Y;
		Array.Fill(Pixels,(byte)255);
	}

	internal void Trace(ReadOnlySpan<Vector3> faces,Transform3D pose)
	{
		Vector2 Point(Vector3 a,Vector3 b)
		{
			var at=a.Lerp(b,(_level-a.Y)/(b.Y-a.Y));
			return new((at.X-Space.X)*(Space.Z*Side)+(Side-1)*.5f,
				(at.Z-Space.Y)*(Space.Z*Side)+(Side-1)*.5f);
		}
		for (int i=0;i<faces.Length;i+=3)
		{
			var a=pose*faces[i];
			var b=pose*faces[i+1];
			var c=pose*faces[i+2];
			bool lowA=a.Y<_level, lowB=b.Y<_level, lowC=c.Y<_level;
			if (lowA==lowB && lowA==lowC) continue;
			// Put the lone corner across the water surface first.
			if (lowA==lowB) (a,c)=(c,a);
			else if (lowA==lowC) (a,b)=(b,a);
			var from=Point(a,b);
			var to=Point(a,c);
			int steps=Max(1,CeilToInt(from.DistanceTo(to)*1.48f));
			for (int k=0;k<=steps;k++) Mark(from.Lerp(to,(float)k/steps));
		}
	}

	// Sixteen sub-pixel kernels avoid a stair-step on angled banks.
	// The shortest distance wins at a seam, irrespective of draw order.
	private static byte[][] MakeBrushes()
	{
		var table=new byte[16][];
		for (int i=0;i<table.Length;i++)
		{
			var bytes=table[i]=new byte[Width*Width];
			var centre=new Vector2(Radius+i%4*.25f,Radius+i/4*.25f);
			for (int y=0;y<Width;y++)
			for (int x=0;x<Width;x++)
				bytes[y*Width+x]=(byte)Min(255,RoundToInt(centre.DistanceTo(new(x,y))*(255f/Radius)));
		}
		return table;
	}

	private void Mark(Vector2 point)
	{
		int u=RoundToInt(point.X*4), v=RoundToInt(point.Y*4);
		int x=(u>>2)-Radius,y=(v>>2)-Radius;
		if ((uint)x>Side-Width || (uint)y>Side-Width) return;
		Any=true;
		var kernel=Brushes[(v&3)*4+(u&3)];
		int dst=y*Side+x;
		for (int row=0;row<Width;row++,dst+=Side)
		{
			int k=0;
			for (;k<=Width-Bytes.Count;k+=Bytes.Count)
			{
				var local=System.Numerics.Vector.Min(new Bytes(Pixels,dst+k),new Bytes(kernel,row*Width+k));
				local.CopyTo(Pixels,dst+k);
			}
			for (;k<Width;k++) Pixels[dst+k]=Math.Min(Pixels[dst+k],kernel[row*Width+k]);
		}
	}

	internal ImageTexture Texture()
	{
		using var image=Image.CreateFromData(Side,Side,false,Image.Format.R8,Pixels);
		return ImageTexture.CreateFromImage(image);
	}
}
