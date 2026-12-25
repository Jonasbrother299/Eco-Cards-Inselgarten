using Godot;
using System;
using System.Collections.Generic;
using static ForestUI;

// Flat-top axial coordinates in the starting camera's orientation.
// This view does not change the 3D camera or hide any actual foliage.
public partial class LightMap : Control
{
	private readonly Dictionary<HexTileData, Vector2> _centers = new();
	private readonly Vector2[] _hex = new Vector2[6];
	private HexTileData _selected;
	private Texture2D _art;
	public HexTileData Current => _selected;
	internal LightPath Path { get; set; }
	public Func<HexTileData, bool> Legal { get; set; }
	public event Action<HexTileData> Activated;
	private float _radius;
	public event Action<HexTileData> Selected;

	public void Populate(BoardData board)
	{
		_centers.Clear();
		_selected = null;
		_art = FieldArt;
		TextureFilter = TextureFilterEnum.LinearWithMipmaps;
		MouseDefaultCursorShape = CursorShape.PointingHand;
		MouseFilter = MouseFilterEnum.Stop;
		var bounds = new Rect2();
		foreach (var cell in board.Tiles.Values)
		{
			var axial = cell.Coord;
			var point = new Vector2(1.5f * axial.Q, Mathf.Sqrt(3) * (axial.R + .5f * axial.Q));
			_centers[cell] = point;
			bounds = bounds.Expand(point);
		}
		_radius = Mathf.Min(Size.X / (bounds.Size.X + 2.2f), Size.Y / (bounds.Size.Y + 2.2f));
		foreach (var cell in board.Tiles.Values)
			_centers[cell] = Size * .5f + (_centers[cell] - bounds.GetCenter()) * _radius;
		Select(board.GetTile(default));
	}

	private void Select(HexTileData tile)
	{
		if (tile == null || tile == _selected)
			return;
		_selected = tile;
		Selected?.Invoke(tile);
		QueueRedraw();
	}

	public override void _GuiInput(InputEvent inputEvent)
	{
		if (inputEvent is InputEventMouseMotion motion && Activated != null)
		{
			Select(Hit(motion.Position));
			return;
		}
		if (inputEvent is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mouse)
			return;
		var tapped = Hit(mouse.Position);
		Select(tapped);
		if (tapped != null)
			Activated?.Invoke(tapped);
		AcceptEvent();
	}

	private HexTileData Hit(Vector2 position)
	{
		float distance = _radius;
		HexTileData tile = null;
		foreach (var pair in _centers)
		{
			float d = pair.Value.DistanceTo(position);
			if (d < distance)
			{
				distance = d;
				tile = pair.Key;
			}
		}
		return tile;
	}

	public void Step(Vector2 direction)
	{
		if (_selected == null)
			return;
		float best = float.MaxValue;
		HexTileData tile = null;
		foreach (var pair in _centers)
		{
			var offset = pair.Value - _centers[_selected];
			float ahead = offset.Dot(direction);
			if (ahead < .1f)
				continue;
			float score = ahead + Mathf.Abs(offset.Cross(direction)) * 1.4f;
			if (score < best)
			{
				best = score;
				tile = pair.Key;
			}
		}
		Select(tile);
	}

	public override void _Draw()
	{
		if (_art == null)
			return;
		foreach (var (cell, point) in _centers)
		{
			Color tint = cell.LightLevel switch
			{
				LightLevel.Sun => new("eed29b"),
				LightLevel.PartialShade => new("87c4a0"),
				_ => new("799fbf")
			};
			if (cell.IsBlocked)
				tint = new("dd9981");
			bool selected = _selected == cell;
			bool legal = Legal?.Invoke(cell) == true;
			if (Legal != null && !cell.IsOccupied && !legal)
				tint = tint.Lerp(Spruce, .67f);
			if (selected || legal)
				Hex(point, .97f, selected ? Gold : Paper);
			Hex(point, selected || legal ? .85f : .91f, selected ? Ink : tint);
			Color mark = selected ? Paper : Ink;
			if (cell.Plant is { } plant)
			{
				float radius = _radius * (plant.IsMature ? .66f : .54f);
				var center = plant.IsMature ? point : point + Vector2.Up * 3;
				DrawTextureRectRegion(_art,
					new Rect2(center - Vector2.One * radius, Vector2.One * radius * 2),
					IconRegion(plant.Definition.Type));
				if (!plant.IsMature)
					DrawCircle(point + Vector2.Down * 15, 2.6f, mark);
			}
			else if (cell.IsBlocked)
				DrawString(Bold, point + new Vector2(-25, 7), "×", HorizontalAlignment.Center, 50, 20, mark);
			else
			{
				// The phase of the disc encodes shade even when colors are hard to distinguish.
				DrawCircle(point, 7, mark, false, 1.6f, true);
				if (cell.LightLevel == LightLevel.Sun)
					DrawCircle(point, 4.7f, mark, true, -1, true);
				else if (cell.LightLevel == LightLevel.PartialShade)
					DrawArc(point, 2.9f, Mathf.Pi * .5f, Mathf.Pi * 1.5f, 9, mark, 5.8f, true);
			}
		}
		if (Path != null) DrawPath();
	}

	private void DrawPath()
	{
		var steps = Path.Steps;
		for (int i=1;i<steps.Count;i++)
		{
			Vector2 from = _centers[steps[i-1]], to = _centers[steps[i]];
			Color tint = steps[i].Plant is { IsMature:true } ? Mint : Gold;
			for (int j=-1;j<=1;j++)
			{
				Vector2 dot = from.Lerp(to,.5f+j*.14f);
				DrawCircle(dot,4.7f,Ink,true,-1,true);
				DrawCircle(dot,3.2f,tint,true,-1,true);
			}
		}

		// Two rails and five planks mark the real crossing at the edge,
		// leaving the light and plant symbols inside the field unobstructed.
		Vector2 point = _centers[Path.Landing];
		Vector2 axis = (point-_centers[steps[0]]).Normalized();
		Vector2 side = axis.Orthogonal()*9;
		Vector2 start = point + axis*(_radius*.57f);
		for (int i=0;i<5;i++)
		{
			var plank = start + axis*(i*5.2f);
			DrawLine(plank-side,plank+side,Ink,6,true);
			DrawLine(plank-side*.88f,plank+side*.88f,Path.Connected ? Mint : Gold,3.2f,true);
		}
	}

	private void Hex(Vector2 center, float size, Color tint)
	{
		for (int i = 0; i < _hex.Length; i++)
			_hex[i] = center + Vector2.FromAngle(Mathf.Tau * i / 6) * (_radius * size);
		DrawColoredPolygon(_hex, tint);
	}
}
