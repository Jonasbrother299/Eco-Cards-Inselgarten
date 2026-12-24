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
	private float _radius;
	public event Action<HexTileData> Selected;

	public void Populate(BoardData board)
	{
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
		if (inputEvent is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mouse)
			return;
		float distance = _radius;
		HexTileData tile = null;
		foreach (var pair in _centers)
		{
			float d = pair.Value.DistanceTo(mouse.Position);
			if (d < distance)
			{
				distance = d;
				tile = pair.Key;
			}
		}
		Select(tile);
		AcceptEvent();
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
		var font = Bold;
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
			if (selected)
				Hex(point, 1, Gold);
			Hex(point, selected ? .8f : .91f, selected ? Ink : tint);
			Color mark = selected ? Paper : Ink;
			string plant = cell.Plant?.Definition.Type switch
			{
				PlantType.Moss => "Mo",
				PlantType.Mushroom => "Pi",
				PlantType.Birch => "Bi",
				PlantType.Flower => "Bl",
				PlantType.Oak => "Ei",
				_ => cell.IsBlocked ? "×" : ""
			};
			if (plant != "")
			{
				DrawString(font, point + new Vector2(-25, 7), plant, HorizontalAlignment.Center, 50, 19, mark);
				if (cell.Plant is { IsMature: false })
					DrawCircle(point + Vector2.Down * 15, 2.6f, mark);
			}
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
	}

	private void Hex(Vector2 center, float size, Color tint)
	{
		for (int i = 0; i < _hex.Length; i++)
			_hex[i] = center + Vector2.FromAngle(Mathf.Tau * i / 6) * (_radius * size);
		DrawColoredPolygon(_hex, tint);
	}
}
