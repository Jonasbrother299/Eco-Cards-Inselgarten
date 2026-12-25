using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

internal partial class GardenProps : Node3D
{
	internal const string Link = "Link";
	private const float Surface = .103f;
	private readonly Dictionary<(string Kind,bool Far),MultiMeshInstance3D> _meshes = new();
	private readonly List<Item> _items = new();
	private readonly List<Vector3> _lanterns = new();
	private readonly Dictionary<(string Kind,bool Far),List<Transform3D>> _groups = new();
	private readonly ShaderMaterial[] _paint = new ShaderMaterial[2];
	private BoardManager _board;
	private Camera3D _camera;
	private Vector3 _eye;
	private MeshInstance3D _preview;
	private float _threshold;
	private bool _evening;
	private sealed class Item(string kind,Transform3D pose)
	{
		public readonly string Kind = kind;
		public readonly Transform3D Pose = pose;
		public bool Far = true;
	}

	internal static string Asset(string kind,bool distant=false) =>
		$"res://assets/garden/{kind}{(distant ? "-Insel" : "")}.res";

	internal void Start(BoardManager board,Camera3D camera)
	{
		_board = board;
		_camera = camera;
		var detail = _board.GetTileView(default).GraphicsDetailLevel;
		_threshold = detail == GraphicsDetail.Full ? 17f : detail == GraphicsDetail.Balanced ? 14f : 11f;
		for (int i=0;i<2;i++)
		{
			var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/garden.gdshader") };
			material.SetShaderParameter("brush",GD.Load<Texture2D>("res://shaders/leaves/windnoise.tres"));
			material.SetShaderParameter("distant",i==1);
			_paint[i] = material;
		}
		_preview = new MeshInstance3D
		{
			Name = "Vorschau", Visible = false, MaterialOverride = _paint[0], Transparency = .44f,
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
		};
		AddChild(_preview);
		BuildLights(detail);
	}

	private static Transform3D Pose(HexTile tile,GardenPiece piece) =>
		new(new Basis(Vector3.Up,piece.Turn*Pi/3),tile.Position+Vector3.Up*Surface);

	internal void Preview(HexTile tile,GardenPiece piece)
	{
		if (tile == null || tile.Coord.Equals(default) || piece.Tool<GardenTool.Stones)
		{
			_preview.Hide();
			return;
		}
		_preview.Mesh = GD.Load<Mesh>(Asset(piece.Tool.ToString()));
		_preview.Transform = Pose(tile,piece);
		_preview.Show();
	}

	internal void Display(GardenPlan before,GardenPlan plan)
	{
		if (before?.Evening != plan.Evening)
		{
			_evening = plan.Evening;
			foreach (var material in _paint) material.SetShaderParameter("dusk",_evening?1f:0f);
		}

		_items.Clear();
		_lanterns.Clear();
		foreach (var field in GardenPlan.Fields)
		{
			var piece = plan.At(field);
			var old = before?.At(field) ?? default;
			if (old.Tool<GardenTool.Stones && piece.Tool<GardenTool.Stones) continue;
			var tile = _board.GetTileView(field);
			int exits = plan.Exits(field);
			if (old!=piece || (before?.Exits(field)??0)!=exits)
				Meadow(tile,piece,exits);
			if (piece.Tool < GardenTool.Stones) continue;
			var pose = Pose(tile,piece);
			_items.Add(new(piece.Tool.ToString(),pose));
			if (piece.Tool==GardenTool.Lantern) _lanterns.Add(pose*new Vector3(.23f,1.22f,0));
			// Opposite directions share a link. Emit exactly one strip for each pair.
			for (int edge=0;edge<3;edge++)
			{
				if ((exits & (1<<edge))==0) continue;
				var coord = HexDirections.GetNeighbor(field,edge);
				var direction = _board.GetTileView(coord).Position-tile.Position;
				var basis = new Basis(Vector3.Up,Atan2(direction.X,direction.Z));
				_items.Add(new(Link,new(basis.Scaled(new(1,1,direction.Length()/2.165f)),pose.Origin)));
			}
		}
		PlaceGlows();
		Refresh(ToLocal(_camera.GlobalPosition),true);
	}

	internal void View(Camera3D camera)
	{
		_camera = camera;
		Refresh(ToLocal(camera.GlobalPosition),false);
	}

	public override void _Process(double delta)
	{
		if (_items.Count==0 || !IsInstanceValid(_camera)) return;
		var eye = ToLocal(_camera.GlobalPosition);
		if (_eye.DistanceSquaredTo(eye)>.09f) Refresh(eye,false);
	}

	private void Refresh(Vector3 eye,bool changed)
	{
		_eye = eye;
		LightNearest(eye);
		// Two batches per piece at most. A small hysteresis prevents repeated
		// switches when the camera settles on a boundary.
		foreach (var model in _items)
		{
			float radius = _threshold+(model.Far ? -.48f : .48f);
			bool far = eye.DistanceSquaredTo(model.Pose.Origin)>radius*radius;
			if (model.Far==far) continue;
			model.Far = far;
			changed = true;
		}
		if (!changed) return;
		foreach (var group in _groups.Values) group.Clear();
		foreach (var model in _items)
		{
			var key = (model.Kind,model.Far);
			if (!_groups.TryGetValue(key,out var group)) _groups[key] = group = new();
			group.Add(model.Pose);
		}
		foreach (var (key,group) in _groups)
		{
			if (!_meshes.TryGetValue(key,out var model))
			{
				var batch = new MultiMesh
				{
					TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
					Mesh = GD.Load<Mesh>(Asset(key.Kind,key.Far))
				};
				_meshes[key] = model = new MultiMeshInstance3D
				{
					Name = key.Kind+(key.Far?"Insel":""), MaterialOverride = _paint[key.Far?1:0],
					Multimesh = batch, ExtraCullMargin = .148f
				};
				AddChild(model);
			}
			var mesh = model.Multimesh;
			model.Visible = group.Count>0;
			if (mesh.InstanceCount < group.Count)
			{
				mesh.VisibleInstanceCount = -1;
				mesh.InstanceCount = Max(8,group.Count*2);
			}
			for (int i=0;i<group.Count;i++) mesh.SetInstanceTransform(i,group[i]);
			mesh.VisibleInstanceCount = group.Count;
		}
	}
}
