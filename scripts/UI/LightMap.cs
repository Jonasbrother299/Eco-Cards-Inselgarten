using Godot;
using System;
using System.Collections.Generic;
using static ForestUI;

// Flat-top axial coordinates in the starting camera's orientation.
// This view does not change the 3D camera or hide any actual foliage.
public partial class LightMap : Control
{
	private readonly Dictionary<HexTileData, Vector2> _centers = new();
	private readonly MapShapes _shapes = new();
	private HexTileData _selected;
	private Texture2D _art;
	public HexTileData Current => _selected;
	internal LightPath Path { get; set; }
	internal IReadOnlyList<TrialPlant> Draft { get; set; }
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

	internal void Select(HexTileData tile)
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

	private CardData Trial(HexTileData cell)
	{
		if (Draft != null)
			foreach (var plan in Draft)
				if (plan.Field == cell) return plan.Card;
		return null;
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
			bool trial = Trial(cell) != null;
			bool legal = Legal?.Invoke(cell) == true;
			if (Legal != null && !cell.IsOccupied && !legal)
				tint = tint.Lerp(Spruce, .67f);
			bool path = Path?.Steps.Contains(cell) == true;
			if (selected || legal || path || trial)
				_shapes.Hex(point,_radius*.97f,selected ? Gold : trial ? Mint : legal ? Paper : Ink);
			if (path && !selected)
				_shapes.Hex(point,_radius*(legal?.868f:.902f),cell.Plant?.IsMature == true ? Mint : new Color("dc8c30"));
			Color background = trial ? Paper : selected ? Ink : tint;
			_shapes.Hex(point,_radius*(selected?.82f:path?.788f:legal?.85f:.91f),background);
			Color mark = selected ? Paper : Ink;
			if (cell.Plant != null || trial)
				continue;
			if (cell.IsBlocked)
			{
				var span = new Vector2(5,5);
				_shapes.Strip(point-span,point+span,2.4f,mark);
				span.X = -5;
				_shapes.Strip(point-span,point+span,2.4f,mark);
				continue;
			}
			// Full disc, half disc and hollow ring also work without colour.
			_shapes.Dot(point,8.2f,mark);
			_shapes.Dot(point,6.1f,background);
			if (cell.LightLevel != LightLevel.Shade)
				_shapes.Dot(point,4.52f,mark,cell.LightLevel == LightLevel.PartialShade);
		}
		if (Path != null) DrawPath();
		_shapes.Draw(GetCanvasItem());

		// All plant images are regions on a single atlas.
		foreach (var (cell, point) in _centers)
		{
			if (Trial(cell) is { } preview)
			{
				Vector2 extent = Vector2.One * (_radius*.69f);
				DrawTextureRectRegion(_art,new Rect2(point-extent,2*extent),IconRegion(preview.PlantType));
				continue;
			}
			if (cell.Plant is not { } plant) continue;
			float radius = _radius * (plant.IsMature ? .66f : .54f);
			var center = plant.IsMature ? point : point + Vector2.Up * 3;
			DrawTextureRectRegion(_art,
				new Rect2(center - Vector2.One * radius, Vector2.One * radius * 2),
				IconRegion(plant.Definition.Type));
			if (!plant.IsMature)
				_shapes.Dot(point + Vector2.Down*(_radius*.636f),3f,_selected == cell ? Paper : Ink);
		}
		_shapes.Draw(GetCanvasItem());
	}

	private void DrawPath()
	{
		var steps = Path.Steps;
		for (int i=1;i<steps.Count;i++)
		{
			Vector2 from = _centers[steps[i-1]], to = _centers[steps[i]];
			Color tint = steps[i].Plant is { IsMature:true } ? Mint : Gold;
			int count = _radius > 39 ? 2 : 1;
			for (int j=-count;j<=count;j++)
			{
				Vector2 dot = from.Lerp(to,.5f+j*.14f/count);
				_shapes.Dot(dot,5.3f,Ink);
				_shapes.Dot(dot,3.54f,tint);
			}
		}

		// A small plank crossing at the edge mirrors the 3D bridge.
		Vector2 point = _centers[Path.Landing];
		Vector2 axis = (point-_centers[steps[0]]).Normalized();
		Vector2 side = axis.Orthogonal()*9;
		Vector2 start = point + axis*(_radius*.57f);
		for (int i=0;i<5;i++)
		{
			var plank = start + axis*(i*5.2f);
			_shapes.Strip(plank-side,plank+side,6,Ink);
			_shapes.Strip(plank-side*.88f,plank+side*.88f,3.2f,Path.Connected ? Mint : Gold);
		}
	}
}
