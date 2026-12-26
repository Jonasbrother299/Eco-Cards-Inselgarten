using Godot;
using System;
using System.Buffers.Binary;
using static Godot.Mathf;

internal enum Footing { Grass, Rock, Deck }

internal sealed class GardenSound
{
	private readonly AudioStreamPlayer _forest, _river, _place;
	private AudioStreamPlayer _rain;
	private readonly AudioStreamPlayer[] _steps = new AudioStreamPlayer[3];
	private readonly System.Random _random = new();
	private float _riverDb, _forestDb = -22f;
	private ulong _lastPlant;

	public GardenSound(Node parent)
	{
		if (DisplayServer.GetName()=="headless") return;
		AudioStreamPlayer Add(string bus,float volume,AudioStream stream)
		{
			var player = new AudioStreamPlayer { Bus = bus, Stream = stream, VolumeDb = volume, MaxPolyphony = 2 };
			parent.AddChild(player);
			return player;
		}
		AudioStreamPlayer Loop(string bus,float volume,string path)
		{
			var player = Add(bus,volume,GD.Load<AudioStream>("res://assets/audio/ambiente/"+path));
			player.Finished += () => player.Play();
			player.Play();
			return player;
		}

		_forest = Loop("ForestAmbience",-22f,"Waldambiente.mp3");
		_river = Loop("WaterAmbience",_riverDb = -30f,"Wasser/Wasser1.mp3");
		_place = Add("Planting",-7f,GD.Load<AudioStream>("res://assets/audio/Sound effects/Einpflanzen.mp3"));
		for (int i=0;i<3;i++)
			_steps[i] = Add("Effects",-16f,Footstep((Footing)i));
	}

	internal void Ambience(bool evening,Season season,float nearRiver=0)
	{
		if (_river==null) return;
		float leaf = -22f-(evening?4:0)-(season==Season.Winter?5:0);
		if (_forestDb!=leaf) _forest.VolumeDb = _forestDb = leaf;
		float level = Lerp(-30f,-20f,nearRiver);
		if (Abs(_riverDb-level)>.12f) _river.VolumeDb = _riverDb = level;
	}

	internal void Shower(float amount)
	{
		if (_river==null) return;
		if (amount<.008f)
		{
			if (_rain?.Playing==true) _rain.Stop();
			return;
		}
		if (_rain==null)
		{
			_rain=new AudioStreamPlayer
			{
				Bus="RainAmbience", VolumeDb=-64f,
				Stream=GD.Load<AudioStream>("res://assets/audio/ambiente/Rain/liecio-calming-rain-257596.mp3")
			};
			_river.GetParent().AddChild(_rain);
			_rain.Finished+=()=>_rain.Play();
		}
		_rain.VolumeDb=LinearToDb(amount)-23f;
		if (!_rain.Playing) _rain.Play();
	}

	internal void Place(GardenTool what)
	{
		if (_place==null || Time.GetTicksMsec()-_lastPlant<127) return;
		_lastPlant = Time.GetTicksMsec();
		if (what>=GardenTool.Stones && !new GardenPiece(what,0).Botanical)
		{
			Step(what is GardenTool.Stones or GardenTool.Plaza or GardenTool.Arcade or GardenTool.Clocktower or GardenTool.Well or GardenTool.Wall or >=GardenTool.Spring and <=GardenTool.Spout and not GardenTool.Footbridge ? Footing.Rock : Footing.Deck);
			return;
		}
		_place.PitchScale = .9f+_random.NextSingle()*.16f;
		_place.Play();
	}

	internal void Step(Footing floor)
	{
		var player = _steps[(int)floor];
		if (player == null) return;
		player.PitchScale = .88f+_random.NextSingle()*.218f;
		player.Play();
	}

	private AudioStreamPlayer _bell;

	// First contact between clapper and rim on each quarter swing in
	// village.gdshader. Seeking through a camera cut must stay silent.
	internal static bool Strikes(float before,float now) => now>before && now-before<.85f &&
		FloorToInt((now+9.788f)/15)>FloorToInt((before+9.788f)/15);

	internal void Strike(float level)
	{
		if (_river==null || level<.022f) return;
		if (_bell==null)
		{
			_bell=new AudioStreamPlayer { Name="Turmglocke",Bus="Effects",Stream=BellSound() };
			_river.GetParent().AddChild(_bell);
		}
		_bell.VolumeDb=LinearToDb(level)-17.5f;
		_bell.Play();
	}

	// A single bronze impact. Independent, inharmonic modes decay at
	// different rates. Recurrence avoids doing trigonometry per sample.
	internal static AudioStreamWav BellSound()
	{
		const int rate=22050;
		var pcm=new byte[rate*5];
		Span<(double A,double B,double Current,double Previous)> modes=
			stackalloc (double,double,double,double)[7];
		void Tune(Span<(double,double,double,double)> bank,int i,double hz,double level,double loss)
		{
			double phase=Math.Tau*hz/rate;
			double decay=Math.Exp(-loss/rate);
			bank[i]=(2*decay*Math.Cos(phase),-decay*decay,0,-level*Math.Sin(phase)/decay);
		}
		Tune(modes,0,234.7,.156,1.617);
		Tune(modes,1,478.27,.298,1.84);
		Tune(modes,2,481.43,.103,2.079);
		Tune(modes,3,565.89,.137,2.93);
		Tune(modes,4,974.12,.177,3.54);
		Tune(modes,5,1617.92,.096,6.42);
		Tune(modes,6,2294.11,.087,12.41);
		var noise=new Random(710);
		for (int i=0;i<pcm.Length/2;i++)
		{
			float t=i/(float)rate;
			double pressure=i<1340?(noise.NextDouble()-.5)*.212*Exp(-t*97):0;
			foreach (ref var m in modes)
			{
				double next=m.A*m.Current+m.B*m.Previous;
				m.Previous=m.Current;
				m.Current=next;
				pressure+=next;
			}
			double envelope=SmoothStep(0,.0044f,t)*(1-SmoothStep(1.916f,2.492f,t));
			BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(2*i,2),(short)(Math.Clamp(pressure*envelope,-1,1)*27673));
		}
		return new AudioStreamWav { MixRate=rate,Format=AudioStreamWav.FormatEnum.Format16Bits,Data=pcm };
	}

	private AudioStreamPlayer _stroke;
	internal void Row(bool aboard)
	{
		if (_river==null) return;
		if (_stroke==null)
		{
			_stroke=new AudioStreamPlayer { Name="Ruderschlag", Bus="Effects", Stream=OarSound() };
			_river.GetParent().AddChild(_stroke);
		}
		_stroke.VolumeDb=(aboard?-10f:-15f)+_random.NextSingle()*1.23f;
		_stroke.PitchScale=.94f+_random.NextSingle()*.111f;
		_stroke.Play();
	}

	// The blade enters the water for about a third of a second. Follow
	// the initial slap with low, turbulent flow and a softer trail of drops.
	internal static AudioStreamWav OarSound()
	{
		const int rate=22050;
		var pcm=new byte[2*(rate*86/100)];
		var random=new Random(3048);
		float low=0, mid=0, high=0;
		for (int i=0;i<pcm.Length/2;i++)
		{
			float t=i/(float)rate;
			float noise=random.NextSingle()*2-1;
			low+=.062f*(noise-low);
			mid+=.275f*(noise-mid);
			high+=.751f*(noise-high);
			float first=SmoothStep(0,.012f,t)*Exp(-t*16);
			float pull=SmoothStep(0,.135f,t)*(1-SmoothStep(.136f,.477f,t));
			float lift=SmoothStep(.292f,.366f,t)*(1-SmoothStep(.366f,.685f,t));
			float wash=(mid-low)*.79f+high*.173f;
			float value=first*(wash+low*1.21f)+pull*(low*1.383f+mid*.263f)+lift*(.319f*mid+.279f*wash);
			for (int k=0;k<8;k++)
			{
				float age=t-.365f-.0064f*k*k;
				if (age is <0 or >.144f) continue;
				float hz=723f+263f*Cos(k*1.314f);
				float ripple=Sin(Tau*age*(hz+2281f*age));
				value+=ripple*SmoothStep(0,.003f,age)*Exp(-age*48f)*(.179f-.015f*k);
			}
			value*=1-SmoothStep(.729f,.856f,t);
			BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(2*i,2),(short)(Clamp(value,-1,1)*27551));
		}
		return new AudioStreamWav { MixRate=rate, Format=AudioStreamWav.FormatEnum.Format16Bits, Data=pcm };
	}

	// Short foley samples, generated once. A damped thud and two
	// filtered noise bursts distinguish grass, paving and wooden boards.
	private static AudioStreamWav Footstep(Footing floor)
	{
		const int rate = 22050;
		var noise = new System.Random((int)floor+304);
		var pcm = new byte[2*(rate/4)];
		float soft=0, wood=0, tap=0;
		for (int i=0;i<pcm.Length/2;i++)
		{
			float t = (float)i/rate;
			float hit = SmoothStep(0,.004f,t)*Exp(-t*43);
			float toe = SmoothStep(.064f,.079f,t)*Exp(-Max(t-.079f,0)*26f);
			float grit = noise.NextSingle()*2-1;
			soft += (grit-soft)*.046f;
			wood += (grit-wood)*.115f;
			tap += (grit-tap)*.389f;
			float thud = soft*1.78f+Sin(Tau*(121f-238f*t)*t)*.251f;
			float surface = floor switch
			{
				Footing.Grass => .47f*tap+.36f*wood,
				Footing.Rock => .44f*grit+.18f*tap,
				_ => .66f*wood+Sin(Tau*219f*t)*.334f+Sin(Tau*349f*t)*.148f
			};
			float value = (thud*hit + surface*(.85f*hit+toe*(floor==Footing.Grass?.62f:.32f))) *
				(1-SmoothStep(.22f,.249f,t));
			BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(2*i,2),(short)(Clamp(value,-1,1)*27646));
		}
		return new AudioStreamWav { MixRate=rate, Format=AudioStreamWav.FormatEnum.Format16Bits, Data=pcm };
	}
}
