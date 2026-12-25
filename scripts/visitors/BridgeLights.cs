using Godot;
using static Godot.Mathf;

// Four brass lanterns share two meshes. Only the two nearest the animal
// provide local light, and only during the optional twilight portrait.
internal partial class BridgeLights : Node3D
{
	private readonly OmniLight3D[] _light = new OmniLight3D[2];
	private StandardMaterial3D _glass;

	public void Build(WildlifeTrail trail, StylizedBridgeController bridge)
	{
		float edge = bridge.BridgeWidth*.5f-bridge.PostThickness*.55f;
		Color bronze = new("80512c"), ochre = new("c68137"), shade = new("403038");
		Color honey = new("ffd68a");
		using var frame = new Carving();
		using var glass = new Carving();
		int pairs = bridge.PostPairCount;
		int rear = pairs>3?1:0;
		foreach (int row in new[] {rear,pairs-1-rear})
		{
			float z = Lerp(-trail.Span,trail.Span,row/(float)(pairs-1));
			for (int side=-1;side<=1;side+=2)
			{
				Vector3 post = new(edge*side,trail.Floor(z)+bridge.PostHeight-bridge.PlankThickness*.5f+.09f,z);
				Vector3 Up(float h) => post+Vector3.Up*h;
				frame.Sweep(new[] {Up(-.021f),Up(.024f),Up(.063f),Up(.085f)},
					new[] {.083f,.147f,.129f,.111f},new[] {shade,bronze,ochre},8);
				glass.Sweep(new[] {Up(.069f),Up(.181f),Up(.323f)},
					new[] {.098f,.119f,.094f},new[] {honey,new Color("ffe6ac")},8);
				for (int i=0;i<4;i++)
				{
					float angle = i*Pi*.5f+Pi*.25f;
					var axis = new Vector3(Cos(angle),0,Sin(angle));
					frame.Sweep(new[] {Up(.069f)+axis*.104f, Up(.181f)+axis*.122f,Up(.325f)+axis*.101f},
						new[] {.012f,.008f,.013f},new[] {bronze,bronze},5);
				}
				frame.Sweep(new[] {Up(.317f),Up(.336f),Up(.357f),Up(.41f),Up(.436f)},
					new[] {.103f,.154f,.131f,.054f,.022f},new[] {bronze,ochre,shade,bronze},8);
				frame.Oval(Up(.445f),new(.028f,.037f,.028f),ochre,7,5);
				if (z<0) continue;
				var light = new OmniLight3D
				{
					Name = side>0 ? "Ost" : "West",
					Position = Up(.269f)+new Vector3(-side*.107f,0,.209f),
					LightColor = new("ffad54"), OmniRange = 3.28f,
					OmniAttenuation = 1.36f, LightEnergy = 0, ShadowEnabled = false, Visible = false
				};
				AddChild(light);
				_light[(side+1)/2] = light;
			}
		}

		frame.Finish(this,"Messing",new StandardMaterial3D
		{
			VertexColorUseAsAlbedo=true, VertexColorIsSrgb=true, Roughness=.68f
		}).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
		_glass = new StandardMaterial3D
		{
			VertexColorUseAsAlbedo=true, VertexColorIsSrgb=true, EmissionEnabled=true,
			Emission = new("ffa936"), EmissionEnergyMultiplier = .92f, Roughness=.52f
		};
		glass.Finish(this,"Honigglas",_glass).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
	}

	public void Twilight(float amount)
	{
		_glass.EmissionEnergyMultiplier = .92f+2.4f*amount;
		foreach (var light in _light)
		{
			light.LightEnergy = amount * 1.28f;
			light.Visible = amount>.001f;
		}
	}
}
