using Godot;
using System.Runtime.InteropServices;
using System;
using System.Collections.Generic;

// One projection pass for the whole board, including tiles hidden by the oak.
// Each arrow uses the current camera, so rotating the board never flips the keys.
public partial class PlacementGuide : Control
{
	private readonly record struct Target(HexTile Tile, Vector3 Position, bool Helpful);
	private readonly List<Target> _targets = new();
	private readonly Vector3[] _corners = new Vector3[6];
	private readonly Vector2[] _outline = new Vector2[6];
	private readonly Vector2[] _normals = new Vector2[6];
	private readonly Vector2[] _marker = new Vector2[16];
	private readonly List<int> _indices = new();
	private readonly List<Vector2> _vertices = new();
	private readonly List<Color> _colors = new();
	private Transform3D _cameraTransform;
	private Vector2 _viewportSize;
	private float _fov;
	private HexTile _selected;
	internal bool OnlySelection { get; set; }
	internal bool HideMarkers { get; set; }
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

	private readonly HashSet<HexCoord> _mirrors=new();

	private GardenPiece _bank;

	internal void Pattern(HexCoord at,GardenPattern mode,HexCoord? origin,GardenPiece brush)
	{
		bool changed=_bank.Quay!=brush.Quay || _bank.Drawbridge!=brush.Drawbridge;
		_bank=brush;
		if (!changed && _mirrors.Count==0 && mode==GardenPattern.Single && origin==null) return;
		_mirrors.Clear();
		if (origin is { } first) _mirrors.Add(first);
		if (mode!=GardenPattern.Single && !at.Equals(default))
		{
			Span<(HexCoord At,GardenPiece Brush)> points=stackalloc (HexCoord,GardenPiece)[6];
			int n=GardenPlan.Copies(at,brush,mode,points);
			for (int i=1;i<n;i++) _mirrors.Add(points[i].At);
		}
		QueueRedraw();
	}

	public HexTile Navigate(HexTile from, Vector2 direction)
	{
		var camera = GetViewport().GetCamera3D();
		if (camera == null)
			return null;
		int index = _targets.FindIndex(t => t.Tile == from);
		bool first = index < 0 || direction == Vector2.Zero;
		// A number key can begin a pick with the pointer still over a
		// different legal tile. Keep a useful hover but prefer a star.
		if (first && index >= 0 && (!HasPartners || _targets[index].Helpful))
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
		if (!IsVisibleInTree())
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
		_indices.Clear();
		_vertices.Clear();
		_colors.Clear();
		foreach (var target in _targets)
		{
			Vector3 position = target.Position;
			if (camera.IsPositionBehind(position))
				continue;
			bool selected = target.Tile == _selected || _mirrors.Contains(target.Tile.Coord);
			bool shore=_bank.Quay && _bank.Fits(target.Tile.Coord);
			if (OnlySelection && !selected && !shore) continue;
			Color accent = _bank.Quay ? (shore ? ForestUI.Water : ForestUI.Danger) : target.Helpful ? ForestUI.Gold : new Color("f6ffb5");
			Vector2 center = canvas * camera.UnprojectPosition(position);
			for (int i = 0; i < 6; i++)
				_outline[i] = canvas * camera.UnprojectPosition(position + _corners[i]);
			if (selected)
				Fill(center, _outline, new Color(accent, 0.26f));
			for (int i = 0; i < 6; i++)
				_normals[i] = (_outline[(i + 1) % 6] - _outline[(i + 5) % 6]).Orthogonal().Normalized();

			float w = selected ? 2.5f : 1.1f;
			Color edge = new("15392bc9");
			Color line = new(accent, selected || target.Helpful ? 1f : 0.75f);
			// A feathered border reads against sunlit rocks and dark foliage.
			Ring(-w - 2, new Color(edge, 0), false);
			Ring(-w - 0.6f, edge);
			Ring(-w, line);
			Ring(w, line);
			Ring(w + 0.6f, edge);
			Ring(w + 2, new Color(edge, 0));

			if (HideMarkers) continue;
			Circle(center, target.Helpful ? 14 : 6, new Color("18372ae6"));
			if (target.Helpful)
			{
				for (int i = 0; i < 8; i++)
					_marker[i] = center + Vector2.FromAngle(i * Mathf.Tau / 8) * (i % 2 == 0 ? 11 : 4);
				Fill(center, _marker.AsSpan(0, 8), accent);
			}
			else
				Circle(center, 3.5f, accent);
		}

		// All lit cells, markers and outlines share one draw call. Reuse storage as the camera moves.
		if (_indices.Count > 0)
			RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), CollectionsMarshal.AsSpan(_indices),
				CollectionsMarshal.AsSpan(_vertices), CollectionsMarshal.AsSpan(_colors), default, default, default, default, -1);
	}

	private void Ring(float offset, Color color, bool connect = true)
	{
		int start = _vertices.Count;
		for (int i = 0; i < 6; i++)
		{
			_vertices.Add(_outline[i] + offset * _normals[i]);
			_colors.Add(color);
			if (!connect)
				continue;
			int a = start + i;
			int b = start + (i + 1) % 6;
			Triangle(a, b, b - 6);
			Triangle(a, b - 6, a - 6);
		}
	}

	private void Circle(Vector2 center, float radius, Color color)
	{
		for (int i = 0; i < _marker.Length; i++)
			_marker[i] = center + Vector2.FromAngle(i * Mathf.Tau / _marker.Length) * radius;
		Fill(center, _marker, color);
	}

	private void Fill(Vector2 center, ReadOnlySpan<Vector2> outline, Color color)
	{
		int first = _vertices.Count;
		_vertices.Add(center);
		_colors.Add(color);
		for (int i = 0; i < outline.Length; i++)
		{
			_vertices.Add(outline[i]);
			_colors.Add(color);
			Triangle(first, first + i + 1, first + (i + 1) % outline.Length + 1);
		}
	}

	private void Triangle(int a, int b, int c)
	{
		_indices.Add(a);
		_indices.Add(b);
		_indices.Add(c);
	}
}
