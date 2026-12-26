using Godot;
using static Godot.Mathf;

// A single closed loop, sampled from the camera's playhead. Nothing here
// advances a clock. A saved frame, seeking backwards and playing forward
// through the same date all give identical seasonal weights and light.
internal readonly record struct GardenYear(int Index,Vector4 Leaves,Vector4 Sky,float Azimuth)
{
	// Dusk, precipitation, haze. The fourth channel is snow, driven by
	// the same winter weight as the ground, tree crowns and grass tips.
	private static readonly (string Name,Vector3 Sky)[] Months={
		("April",   new(0,0,0)),
		("Mai",     new(.06f,.87f,.035f)),
		("Juni",    new(0,0,.131f)),
		("Juli",    new(0,0,0)),
		("August",  new(.948f,0,.072f)),
		("September",new(.32f,0,.23f)),
		("Oktober", new(.033f,0,0)),
		("November",new(.17f,0,.933f)),
		("Dezember",new(.28f,.42f,.17f)),
		("Januar",  new(.958f,.92f,.01f)),
		("Februar", new(.133f,.02f,.051f)),
		("März",    new(.03f,0,.338f))
	};

	internal string Month=>Months[Index].Name;
	internal Season Season=>(Season)(((Index+1)%12)/3);
	internal bool Evening=>Sky.X>=.5f;
	internal GardenWeather Weather=>Sky.Y>=.37f ? GardenWeather.Shower :
		Sky.Z>=.38f ? GardenWeather.Mist : GardenWeather.Clear;

	internal static GardenYear At(float progress)
	{
		float t=PosMod(progress,1);
		float month=t*12;
		int first=Min(11,FloorToInt(month));
		var air=Months[first].Sky.Lerp(Months[(first+1)%12].Sky,SmoothStep(0,1,month-first));
		int season=first/3;
		float u=SmoothStep(.251f,.749f,month/3-season);
		var weights=Vector4.Zero;
		weights[season]=1-u;
		weights[(season+1)%4]=u;
		return new(FloorToInt(month+.5f)%12,weights,
			new(air.X,air.Y,air.Z,weights.W),.577f*Sin(Tau*t)-.139f*Sin(2*Tau*t));
	}
}
