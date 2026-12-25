using Godot;

// Each pose is specified in animal space. A single skin draws every moving
// part, including eyelids and markings. No vertex uploads during animation.
internal abstract class WildlifeRig
{
	private readonly MeshInstance3D _model;
	private readonly ShaderMaterial _coat;
	private readonly string _name;
	private ArrayMesh _nearMesh, _farMesh;
	private float _shelter;
	private static readonly StringName Shade = "shelter";
	protected readonly Skeleton3D Bones;
	public Node3D Actor => Bones;
	public static string Path(string name, bool distant) =>
		$"res://assets/models/wildlife/{name}{(distant ? "-Insel" : "")}.res";

	protected WildlifeRig(Node3D parent, string name, int joints, bool twoSided = false)
	{
		_name = name;
		Bones = new Skeleton3D { Name = name };
		parent.AddChild(Bones);
		for (int i = 0; i < joints; i++)
			Bones.AddBone($"Bone{i}");
		string finish = twoSided ? "wings" : "wildlife";
		_coat = new ShaderMaterial { Shader = GD.Load<Shader>($"res://shaders/{finish}.gdshader") };
		_coat.SetShaderParameter("brush", GD.Load<Texture2D>("res://shaders/leaves/windnoise.tres"));
		_model = new MeshInstance3D
		{
			Name = "Fell", MaterialOverride = _coat, Skeleton = new NodePath(".."),
			CustomAabb = new Aabb(new(-2.5f, -1.5f, -2.6f), new(5f, 4f, 5f))
		};
		SetDetail(false);
		Bones.AddChild(_model);
	}

	public void SetDetail(bool portrait)
	{
		_model.Mesh = portrait
			? _nearMesh ??= GD.Load<ArrayMesh>(Path(_name, false))
			: _farMesh ??= GD.Load<ArrayMesh>(Path(_name, true));
		_coat.SetShaderParameter("distant", !portrait);
	}

	public void Shelter(float amount)
	{
		if (_shelter == amount) return;
		_shelter = amount;
		_coat.SetShaderParameter(Shade, amount);
	}

	protected void Pose(int index, Vector3 location, Basis rotation, Vector3 pivot = default)
	{
		Bones.SetBonePose(index, new Transform3D(rotation, location - rotation * pivot));
	}
}
