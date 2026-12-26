using Godot;
using static Godot.Mathf;

internal partial class GardenWalk
{
	internal GardenPass Pass { get; private set; }
	internal bool Outing => Pass!=default;
	internal bool HeldBoat { get; private set; }
	private GardenVoyage _trip;
	private Vector3 _onFoot, _outside, _bow;
	private Vector2 _tower;
	private float _climb;
	private bool _descending;

	private Vector3 Lens
	{
		get => new(_yaw,_pitch,Fov);
		set
		{
			_zoomLeft=0;
			(_yaw,_pitch,Fov)=(value.X,value.Y,value.Z);
		}
	}

	internal GardenOuting Nearby => Seated || _sit>0 ? GardenOuting.Walk : _atDock?.Tool switch
	{
		GardenTool.Skiff or GardenTool.Boathouse => GardenOuting.Boat,
		GardenTool.Beacon => GardenOuting.Tower,
		_ => GardenOuting.Walk
	};

	internal bool Embark()
	{
		if (Outing)
		{
			if (Pass.Sailing || _props.Still) Disembark();
			else _descending=!_descending;
			return true;
		}
		if (Nearby==GardenOuting.Walk || _atDock is not { } dock) return false;
		Embark(new(Nearby,_space.Nearest(dock.Center),0),dock,false);
		return true;
	}

	private void Embark(GardenPass ticket,GardenFootpath.Fixture dock,bool restored)
	{
		Release();
		_pace=0;
		_onFoot=Lens;
		Pass=ticket;
		_river=1;
		if (Pass.Sailing)
		{
			HeldBoat=restored;
			_trip=new(dock,_space.Forward);
			_outside=new(.385f,-.41f,55);
			_bow=new(0,-.183f,69);
			Lens=Pass.Mode==GardenOuting.Bow ? _bow : _outside;
			ResumeOuting();
		}
		else
		{
			_tower=dock.Center+dock.Forward*GardenShore.Distance(dock.Tool);
			_climb=restored || _props.Still ? 1f : 0f;
			_descending=false;
			Lens=new(Atan2(-dock.Forward.X,-dock.Forward.Y),-.279f,65);
			TowerView();
		}
	}

	internal void ResumeOuting()
	{
		if (!Pass.Sailing) return;
		_props.Launch(Pass.Berth,_space.Piece(Pass.Berth));
		BoatView();
	}

	private void Disembark()
	{
		Release();
		if (Pass.Sailing) _props.Moor();
		Pass=default;
		_trip=null;
		Lens=_onFoot;
		Pose();
	}

	internal void BoatCamera(GardenOuting mode)
	{
		if (!Pass.Sailing || Pass.Mode==mode) return;
		Zoom(ZoomSeconds);
		if (mode==GardenOuting.Bow) { _outside=Lens; Lens=_bow; }
		else { _bow=Lens; Lens=_outside; }
		Pass=Pass with { Mode=mode };
		BoatView();
	}

	internal void BoatTime(float fraction)
	{
		if (!Pass.Sailing) return;
		HeldBoat=true;
		Pass=Pass with { Progress=Clamp(fraction,0f,1f) };
		BoatView();
	}

	internal void HoldBoat()
	{
		if (!Pass.Sailing) return;
		if (Pass.Progress>=1) BoatTime(0);
		HeldBoat=!HeldBoat;
	}

	private void ProcessOuting(float dt)
	{
		float turn=Clamp(Axis(Key.Left,Key.Right)+Axis(Key.A,Key.D),-1,1);
		float pitch=Clamp(Axis(Key.Up,Key.Down)+Axis(Key.W,Key.S),-1,1);
		if (turn!=0 || pitch!=0) Aim(turn*1.72f*dt,pitch*1.118f*dt);
		if (Pass.Sailing)
		{
			if (HeldBoat || _props.Still) return;
			float previous=Pass.Progress*_trip.Duration;
			Pass=Pass with { Progress=Min(Pass.Progress+dt/_trip.Duration,1) };
			HeldBoat=Pass.Progress>=1;
			BoatView(previous);
		}
		else if (_climb<1 || _descending)
		{
			_climb=MoveToward(_climb,_descending?0:1,_props.Still?1:dt*.871f);
			if (_climb==0) Disembark();
			else TowerView();
		}
	}

	private static Vector3 Look(float yaw,float pitch) =>
		new(Sin(yaw)*Cos(pitch),Sin(pitch),Cos(yaw)*Cos(pitch));

	private void BoatView(float previous=-1)
	{
		var boat=_trip.At(Pass.Progress);
		float time=_trip.Duration*Pass.Progress;
		if (previous>=0 && boat.Speed>.799f && GardenVoyage.Dips(previous,time))
			_sounds.Row(Pass.Mode==GardenOuting.Bow);
		_props.Sail(boat,time,_trail.Frame.Position.Y+_trail.Waterline);
		Vector2 p=boat.Position;
		if (Pass.Mode==GardenOuting.Bow)
		{
			p-=new Vector2(Sin(boat.Yaw),Cos(boat.Yaw))*.515f;
			Position=new(p.X,.668f+.015f*Sin(time*1.871f),p.Y);
			Basis=Basis.LookingAt(Look(boat.Yaw+_yaw,_pitch),Vector3.Up);
		}
		else
		{
			// Look in from the bank. The hull can turn through 180 degrees
			// independently of the observer at either end of the voyage.
			float lift=_space.Lift(p);
			var look=Look(Atan2(-p.X,-p.Y)+_yaw,Lerp(_pitch,Min(_pitch,-1.082f),lift));
			Position=new Vector3(p.X,.247f,p.Y)-look*(3.93f+lift*1.093f);
			Basis=Basis.LookingAt(look,Vector3.Up);
		}
	}

	private void TowerView()
	{
		// Rise clear of the balcony before approaching the lantern.
		// Looking around also shifts the eye along the circular gallery.
		float rise=SmoothStep(0,.776f,_climb);
		float move=SmoothStep(.294f,1,_climb);
		float u=SmoothStep(0,1,_climb);
		var p=_here.Lerp(_tower+new Vector2(Sin(_yaw),Cos(_yaw))*.561f,move);
		Position=new(p.X,Lerp(_elevation+1.452f,3.789f,rise),p.Y);
		Basis=Basis.LookingAt(Look(LerpAngle(_onFoot.X,_yaw,u),Lerp(_onFoot.Y,_pitch,u)),Vector3.Up);
	}
}
