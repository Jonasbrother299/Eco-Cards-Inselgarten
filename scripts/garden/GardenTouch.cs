using Godot;
using static Godot.Mathf;

// Position in world metres and a short trace of the path just travelled.
// Movement is integrated once for the whole garden. Its cost does not
// depend on how many blades, flower heads or shadows are in frame.
internal readonly record struct GardenTouch(Vector2 Foot,Vector2 Lag,float Strength)
{
	private const float Memory=.227f;
	internal Vector4 Sole => Strength==0?Vector4.Zero:
		new(Foot.X,Foot.Y,Strength,.883f+.371f*Min(1,Lag.Length()));
	internal Vector4 Wake
	{
		get
		{
			// Project onto the short segment behind the player. Fade the
			// projection out when the segment degenerates to a point.
			float inverse=1f/Max(.164f,Lag.LengthSquared());
			return new(Lag.X,Lag.Y,Lag.X*inverse,Lag.Y*inverse);
		}
	}

	internal GardenTouch Step(Vector2? at,float dt)
	{
		if (dt<=0) return this;
		if (at==null && Strength==0) return default;
		Vector2 position=at??Foot;
		if (position==Foot && at!=null && Strength==1 && Lag==Vector2.Zero) return this;
		Vector2 offset=position-Foot;
		float limit=.524f+dt*5f;
		bool cut=Strength==0 || offset.LengthSquared()>limit*limit;
		float force=MoveToward(cut?0:Strength,at!=null?1:0,dt*(at!=null?5.7f:2.86f));
		if (force<=0) return default;
		if (cut) return new(position,Vector2.Zero,force);

		// Exact exponential response to a linearly moving foot. Using an
		// ordinary lerp here leaves a shorter trace at low frame rates.
		float retain=Exp(-dt/Memory);
		var trail=Lag*retain-offset*(Memory*(1-retain)/dt);
		if (trail.LengthSquared()<.000003f) trail=Vector2.Zero;
		return new(position,trail.LimitLength(1.134f),force);
	}
}
