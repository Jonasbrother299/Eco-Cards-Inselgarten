using Godot;

// Only updated when a water connection changes. The matching integral
// in waterworks.gdshader advances every paddle without a per-frame upload.
internal readonly record struct GardenDrive(bool Running,float Began,float Phase,float Speed)
{
	internal const float Ramp=.768f;
	private const float Step=.158f;

	internal (float Time,float Speed) Sample(float clock)
	{
		float elapsed=Mathf.Max(0,clock-Began),target=Running?1:0;
		if (elapsed>=Ramp)
			return (Phase+.5f*Ramp*Speed+target*(elapsed-.5f*Ramp),target);
		float u=elapsed/Ramp;
		// Integral of smoothstep. Both position and velocity are continuous.
		float takeup=Ramp*u*u*u*(1-.5f*u);
		return (Phase+Speed*elapsed+(target-Speed)*takeup,
			Speed+(target-Speed)*u*u*(3-2*u));
	}

	internal GardenDrive Supply(bool live,float clock,int depth,bool animate)
	{
		if (live==Running) return this;
		var (phase,speed)=Sample(clock);
		if (!animate) return new(live,0,live?phase-clock:phase,live?1:0);
		float travel=live && speed<.001f ? Step*Mathf.Min(depth,7)+.035f*Mathf.Max(depth-7,0) : 0;
		return new(live,clock+travel,phase,speed);
	}

	internal Color Pack(float born,int outlets) =>
		new((Running?1f:-1f)*(1+Began),born,Phase,outlets+.25f*Speed);

	internal static float LinkStamp(GardenDrive from,GardenDrive to) =>
		from.Running && to.Running ? 1f+Mathf.Max(0,Mathf.Max(from.Began,to.Began)-Step) : 0;
}
