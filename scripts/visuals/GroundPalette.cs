using Godot;
using System.Collections.Generic;

// Shared only by the static surfaces of this board. A growing tree may
// briefly use intermediate tints. Those stay local to its individual tiles.
internal sealed class GroundPalette
{
	internal IslandFloor Floor { get; init; }
	private readonly Dictionary<(BaseMaterial3D Source,Color Colour),BaseMaterial3D> _colours=new();

	internal BaseMaterial3D Get(BaseMaterial3D source,Color colour)
	{
		if (source.AlbedoColor==colour) return source;
		var key=(source,colour);
		if (_colours.TryGetValue(key,out var existing)) return existing;
		var result=(BaseMaterial3D)source.Duplicate();
		result.AlbedoColor=colour;
		Floor?.Share(result);
		_colours.Add(key,result);
		return result;
	}
}
