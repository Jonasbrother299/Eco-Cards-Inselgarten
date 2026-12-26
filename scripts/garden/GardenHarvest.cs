using Godot;

// Low three bits indicate the full crates. Six more bits per crate remember
// the size at the last change. That fits exactly in one float and allows the
// vertex shader to continue an interrupted delivery without a per-frame upload.
internal readonly record struct GardenHarvest(int Packed,float Began)
{
	private float Size(float clock,int n)
	{
		float target=(Packed>>n)&1;
		if (Began<=0 || clock-Began>=.696f) return target;
		float start=((Packed>>(3+6*n))&63)/63f;
		float progress=Mathf.SmoothStep(0,.492f,clock-Began-.102f*n);
		return Mathf.Lerp(start,target,progress);
	}

	internal Vector3 Scale(float clock) => new(Size(clock,0),Size(clock,1),Size(clock,2));

	internal GardenHarvest Supply(int contents,float clock,bool animate)
	{
		if (!animate) return new(contents,0);
		if (contents==(Packed&7)) return this;
		int packed=contents;
		for (int n=0;n<3;n++) packed|=Mathf.RoundToInt(Size(clock,n)*63)<<(3+6*n);
		return new(packed,clock);
	}
}
