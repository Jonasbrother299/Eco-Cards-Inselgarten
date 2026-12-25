using Godot;
using static Godot.Mathf;

internal sealed class ButterflyRig : WildlifeRig
{
	internal const int Body = 0, Forewing = 1, Tip = 3, Hindwing = 5, Antenna = 7;

	public ButterflyRig(Node3D owner) : base(owner,"Schwalbenschwanz",9,twoSided:true) { }

	public void Animate(float t, float beat, float flight, float attention)
	{
		float glide = .5f+.5f*Cos(t*2.347f);
		float lift = Lerp(.42f + .38f*glide, .317f + .838f*Sin(beat), flight);
		lift = Lerp(lift,.087f+.1f*glide,attention);
		Pose(Body,Vector3.Zero,Basis.Identity);
		for (int side=0;side<2;side++)
		{
			int s = side*2-1;
			var pivot = new Vector3(s*.024f,0,0);
			var bend = new Vector3(s*.39f,0,.131f);
			var root = new Basis(Vector3.Back,s*lift);
			var tip = new Basis(Vector3.Back,s*(lift+.073f-.369f*Cos(beat)*flight));
			var back = new Basis(Vector3.Back,s*(lift-.099f*Cos(beat)*flight-.053f));
			Pose(Forewing+side,pivot,root,pivot);
			Pose(Tip+side,pivot+root*(bend-pivot),tip,bend);
			Pose(Hindwing+side,pivot,back,pivot);
			var head = new Vector3(0,.046f,.206f);
			var feeler = Basis.FromEuler(new(.093f*Sin(t*5+s),s*.088f*Sin(t*3+s*.45f),0));
			Pose(Antenna+side,head,feeler,head);
		}
	}
}

internal sealed class ButterflyJourney : VisitorJourney
{
	public override float Duration => 10.1f;
	public ButterflyJourney(Node3D owner, WildlifeTrail trail) : base(trail,new ButterflyRig(owner)) { }

	public override WildlifeView Sample(float t,float route,float attention,float cameraAngle)
	{
		float move = Travel((route-.36f)/9.14f);
		float flight = Window(route,.14f,1.35f,8.48f,9.52f);
		float beat = route*25.39f+.32f*Sin(route*11.57f);
		float swirl = Sin(4*Pi*move)*flight;
		Vector3 flower = Trail.Flower;
		Vector3 origin = Trail.ForestFlower;
		Vector3 place = origin.Lerp(flower,move);
		place.Y += (.924f+.18f*Cos(move*Tau*3)+.024f*Sin(beat))*flight;
		place.X += 1.14f*swirl;
		Actor.Position = place;
		Actor.Rotation = new(-.046f+flight*(.18f*Sin(2*t)-.133f),
			.449f*Cos(4*Pi*move)*flight-.5f*(1-flight)+.051f*Sin(t*2f),.31f*swirl);
		Actor.Scale = Vector3.One*.777f;
		((ButterflyRig)Rig).Animate(t,beat,flight,attention);
		var face = Actor.Transform * new Vector3(0,.05f,.06f);
		var target = place + new Vector3(-.031f,.063f+.055f*flight,.066f);
		var moment = route < 2.8f ? WildlifeMoment.Home
			: flight>.07f ? WildlifeMoment.Crossing : attention>.44f ? WildlifeMoment.Trust : WildlifeMoment.None;
		return new(target,face,-.286f+.607f*Sin(move*Pi),.905f+.201f*attention,2.48f+1.04f*flight,moment,move);
	}
}
