using Godot;
using static Godot.Mathf;

internal partial class WaterMill
{
	private Node3D _garland;
	private ShaderMaterial _fabric;
	private Vector4 _earned;

	private void DisplaySeals(MillYear year)
	{
		Vector4 mask = new();
		for (int i=0;i<4;i++) mask[i] = year.SealDay((Season)i) == 0 ? 0 : 1;
		if (mask == _earned) return;
		_earned = mask;
		if (_garland == null) RaiseGarland();
		_garland.Visible = mask != Vector4.Zero;
		_fabric.SetShaderParameter("seals",mask);
	}

	private const float Peg = 1.91f;
	private static Vector3 Cord(float x)
	{
		float sag = 1f - x*x/(Peg*Peg);
		return new(x,3.625f-.164f*sag,.452f+.062f*sag);
	}

	private void RaiseGarland()
	{
		_garland = new Node3D { Name = "Jahressiegel" };
		AddChild(_garland);
		var brass = new Color("dfa950");
		var rope = new Color("b88650");
		using var frame = new Carving();
		foreach (int side in new[] {-1,1})
		{
			var pin = Cord(side*Peg);
			frame.Stem(pin + Vector3.Forward*.34f,pin,.043f,.038f,new("6c4a34"));
			frame.Oval(pin,new(.069f,.072f,.055f),brass,8,6);
		}
		for (int i=0;i<20;i++)
			frame.Stem(Cord(Peg*(i-10)*.1f),Cord(Peg*(i-9)*.1f),.018f,.018f,rope,5);
		frame.Finish(_garland,"Leine",new StandardMaterial3D
		{
			VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true
		}).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;

		// Four cut pennants on a single surface. The two bottom edges form
		// a real point. Do not mask away transparent corners in the shader.
		_fabric = Surface("pennants");
		_fabric.SetShaderParameter("silk",GD.Load<Texture2D>("res://assets/mill/Jahreswimpel.svg"));
		using var cloth = new SurfaceTool();
		cloth.Begin(Mesh.PrimitiveType.Triangles);
		const int w=10, h=10;
		for (int i=0;i<4;i++)
		for (int row=0;row<=h;row++)
		for (int col=0;col<=w;col++)
		{
			float u = col/(float)w;
			float v = row/(float)h;
			float length = (.946f-.228f*Abs(2*u-1))*v;
			float x = (i-1.5f)*.909f + .737f*(u-.5f);
			var top = Cord(x);
			var origin = top + new Vector3(0,.01f-length,.015f+.021f*Sin(11*u+v*3));
			cloth.SetNormal(Vector3.Back);
			cloth.SetUV(new((i+Lerp(.012f,.988f,u))*.25f,length/.946f));
			cloth.SetUV2(new(i,length));
			cloth.AddVertex(origin);
			if (col == 0 || row == 0) continue;
			int n = i*(w+1)*(h+1) + row*(w+1)+col;
			cloth.AddIndex(n-w-2);
			cloth.AddIndex(n-w-1);
			cloth.AddIndex(n);
			cloth.AddIndex(n-w-2);
			cloth.AddIndex(n);
			cloth.AddIndex(n-1);
		}
		_garland.AddChild(new MeshInstance3D
		{
			Name = "Wimpel", Mesh = cloth.Commit(), MaterialOverride = _fabric,
			ExtraCullMargin = .24f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
		});
	}
}
