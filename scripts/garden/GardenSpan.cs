using Godot;
using static Godot.Mathf;

// Both abutments lie on the same ray from the oak. The inner radius
// has three possible values. The hinges always straddle the navigable
// circle, even on the short sides. Shared by the bake and the walker.
internal readonly record struct GardenSpan(float Radius)
{
	internal const float Leaf=1.94f, Ramp=.58f, Rise=.399f, Run=2.05f;
	internal const float Floor=.107f+Rise, HingeY=.456f;
	internal static GardenSpan Flat=>new(7.5f);
	internal static GardenSpan Side=>new(Sqrt(39)*1.25f);
	internal static GardenSpan Corner=>new(Sqrt(48)*1.25f);
	internal static GardenSpan At(HexCoord p)
	{
		int q=p.Q,r=p.R;
		return (q*q+q*r+r*r) switch { 12=>Flat, 13=>Side, _=>Corner };
	}
	internal string Model => this==Flat ? "SpanFlat" : this==Side ? "SpanSide" : "SpanCorner";

	internal float Mid => GardenVoyage.Radius-Radius;
	internal float Seat => Radius*1.25f+.548f;
	internal float End => Seat+.537f;
	internal static float Deck(float z)=>.107f+Rise*Clamp((z-Ramp)/Run,0,1);
	internal Vector3 Lamp(int direction) => new(-.906f*direction,1.671f,Mid-direction*(Leaf+.311f));
}
