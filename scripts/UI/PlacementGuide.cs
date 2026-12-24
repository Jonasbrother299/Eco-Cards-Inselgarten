using Godot;
using System;
using System.Collections.Generic;

// One projection pass for the whole board, including tiles hidden by the oak.
// Each arrow uses the current camera, so rotating the board never flips the keys.
public partial class PlacementGuide : Control
{
	private readonly record struct Target(HexTile Tile, Vector3 Position, bool Helpful);
	private readonly List<Target> _targets = new();
	private readonly Vector3[] _corners = new Vector3[6];
	private readonly Vector2[] _outline = new Vector2[7];
	private readonly Vector2[] _star = new Vector2[8];
	private Transform3D _cameraTransform;
	private Vector2 _viewportSize;
	private float _fov;
	private HexTile _selected;
	public bool HasTargets => _targets.Count > 0;
	public bool HasPartners { get; private set; }

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		Hide();
	}

	public void Begin(BoardManager board, Func<HexTileData, bool> allowed, Func<HexTileData, bool> helpful = null)
	{
		_selected = null;
		_targets.Clear();
		HasPartners = false;
		foreach (var tile in board.BoardData.Tiles.Values)
		{
			if (!allowed(tile) || board.GetTileView(tile.Coord) is not { } view)
				continue;
			bool partner = helpful?.Invoke(tile) == true;
			HasPartners |= partner;
			_targets.Add(new(view, view.GlobalPosition + Vector3.Up * 0.11f, partner));
		}
		for (int i = 0; i < 6; i++)
		{
			float angle = Mathf.Tau * i / 6;
			_corners[i] = board.GlobalBasis * new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle))
				* board.HexSize * 0.88f;
		}
		Show();
		QueueRedraw();
	}

	public void Select(HexTile tile)
	{
		if (_selected == tile)
			return;
		_selected = tile;
		QueueRedraw();
	}

	public HexTile Navigate(HexTile from, Vector2 direction)
	{
		var camera = GetViewport().GetCamera3D();
		if (camera == null)
			return null;
		int index = _targets.FindIndex(t => t.Tile == from);
		bool first = index < 0 || direction == Vector2.Zero;
		if (first && index >= 0)
			return from;

		Vector2 start = first ? GetViewportRect().GetCenter() : camera.UnprojectPosition(_targets[index].Position);
		float best = float.MaxValue;
		HexTile next = null;
		foreach (var target in _targets)
		{
			if (camera.IsPositionBehind(target.Position))
				continue;
			Vector2 delta = camera.UnprojectPosition(target.Position) - start;
			float ahead = delta.Dot(direction);
			float side = Mathf.Abs(delta.Cross(direction));
			if (!first && (ahead <= 0.5f || side > ahead * 2))
				continue;
			// Start at a prospective habitat. Prefer the closest aligned tile on subsequent presses.
			float score = first ? delta.Length() + (target.Helpful ? 0 : GetViewportRect().Size.Length()) :
				ahead + 1.65f * side;
			if (score < best)
			{
				next = target.Tile;
				best = score;
			}
		}
		return next ?? (index >= 0 ? from : null);
	}

	public override void _Process(double delta)
	{
		if (!Visible)
			return;
		var camera = GetViewport().GetCamera3D();
		if (camera == null)
			return;
		if (_cameraTransform == camera.GlobalTransform && _viewportSize == Size && _fov == camera.Fov)
			return;
		_cameraTransform = camera.GlobalTransform;
		_viewportSize = Size;
		_fov = camera.Fov;
		QueueRedraw();
	}

	public override void _Draw()
	{
		var camera = GetViewport().GetCamera3D();
		if (camera == null)
			return;
		Transform2D canvas = GetGlobalTransformWithCanvas().AffineInverse();
		foreach (var target in _targets)
		{
			Vector3 position = target.Position;
			if (camera.IsPositionBehind(position))
				continue;
			bool selected = target.Tile == _selected;
			Color accent = target.Helpful ? ForestUI.Gold : new Color("f6ffb5");
			Vector2 center = canvas * camera.UnprojectPosition(position);
			for (int i = 0; i < 6; i++)
				_outline[i] = canvas * camera.UnprojectPosition(position + _corners[i]);
			_outline[6] = _outline[0];
			if (selected)
				DrawColoredPolygon(_outline, new Color(accent, 0.27f));
			DrawPolyline(_outline, new Color("173925bb"), selected ? 8 : 4, true);
			DrawPolyline(_outline, new Color(accent, selected || target.Helpful ? 1f : 0.72f),
				selected ? 4 : 2, true);
			DrawCircle(center, target.Helpful ? 14 : 6, new Color("18372ae6"), true, -1, true);
			if (target.Helpful)
			{
				for (int i = 0; i < _star.Length; i++)
					_star[i] = center + Vector2.FromAngle(i * Mathf.Tau / 8) * (i % 2 == 0 ? 11 : 4);
				DrawColoredPolygon(_star, accent);
			}
			else
				DrawCircle(center, 3.5f, accent, true, -1, true);
		}
	}
}
