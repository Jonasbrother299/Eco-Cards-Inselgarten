using Godot;
using System.Collections.Generic;

// Project the playable hexes into one transparent layer. The markers remain
// readable behind the crown, without one mesh or particle system per target.
public partial class PlacementGuide : Control
{
	private readonly List<Vector3> _centers = new();
	private readonly Vector3[] _corners = new Vector3[6];
	private readonly Vector2[] _outline = new Vector2[7];
	private Transform3D _cameraTransform;
	private Vector2 _viewportSize;
	private float _fov;

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		Hide();
	}

	public void Begin(BoardManager board, System.Func<HexTileData, bool> allowed)
	{
		_centers.Clear();
		foreach (var tile in board.BoardData.Tiles.Values)
		{
			if (allowed(tile) && board.GetTileView(tile.Coord) is { } view)
				_centers.Add(view.GlobalPosition + Vector3.Up * 0.11f);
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
		foreach (var position in _centers)
		{
			if (camera.IsPositionBehind(position))
				continue;
			Vector2 center = canvas * camera.UnprojectPosition(position);
			for (int i = 0; i < 6; i++)
				_outline[i] = canvas * camera.UnprojectPosition(position + _corners[i]);
			_outline[6] = _outline[0];
			DrawPolyline(_outline, new Color("17392599"), 4, true);
			DrawPolyline(_outline, new Color("f6ffb5ce"), 2, true);
			DrawCircle(center, 6, new Color("18372acf"), true, -1, true);
			DrawCircle(center, 3.5f, new Color("f6ffb5"), true, -1, true);
		}
	}
}
