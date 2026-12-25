using Godot;
using System;
using System.Buffers.Binary;
using static Godot.Mathf;

internal partial class WaterMill
{
	// Shared with the offline wheel builder. The stream surface is at local y=0.
	internal const int Paddles = 20;
	internal const float ScoopRadius = 1.321f;
	private const float Rim = ScoopRadius+.154f;
	private static readonly float Contact = -Pi*.5f-Acos(Hub.Y/Rim);
	private static readonly Vector3 SplashPoint = new(Hub.X+Cos(Contact)*Rim,0,Hub.Z);
	private AudioStreamPlayer3D _scoop;

	// Use the step across the waterline, not a timer. This works at either
	// gate speed, during braking and across the zero of the wrapped angle.
	internal static int WaterCrossing(float angle) => FloorToInt((angle-Contact)*(Paddles/Tau));

	private void Dip(float from, float to)
	{
		int crossing = WaterCrossing(to);
		if (WaterCrossing(from)==crossing || _speed<.074f || GetViewport().Disable3D) return;
		if (_scoop==null)
		{
			if (DisplayServer.GetName()=="headless") return;
			_scoop = new AudioStreamPlayer3D
			{
				Name = "Schaufelschlag", Bus = "WaterAmbience", Position = SplashPoint,
				Stream = ScoopSound(), UnitSize = 6, MaxDistance = 21, MaxDb = -10, MaxPolyphony = 2,
				PanningStrength = .73f
			};
			AddChild(_scoop);
		}
		float force = Clamp(_speed/.94f,0f,1f);
		float phase = crossing*(Tau/Paddles);
		_scoop.VolumeDb = -28+force*16+1.75f*Sin(3*phase);
		_scoop.PitchScale = .87f+force*.14f+.058f*Cos(7*phase);
		_scoop.Play();
	}

	// One mono sample per visited mill. Short, damped wood resonance,
	// a rushing wake and a few small bubbles rising through the surface.
	internal static AudioStreamWav ScoopSound()
	{
		const int rate = 22050;
		var pcm = new byte[2*rate*42/100];
		var random = new Random(79);
		float low=0, mid=0, high=0;
		for (int i=0;i<pcm.Length/2;i++)
		{
			float t = i/(float)rate;
			float noise = random.NextSingle()*2-1;
			low += .045f*(noise-low);
			mid += .26f*(noise-mid);
			high += .65f*(noise-high);
			float knock = (.38f*Sin(Tau*t*(144-126*t))+low*1.52f)*Exp(-t*36);
			float churn = (.86f*mid+.53f*low+.2f*(high-mid))*SmoothStep(0,.024f,t)*Exp(-t*8);
			float drop = 0;
			for (int k=0;k<4;k++)
			{
				float age = t-(k*k*.014f+.055f);
				if (age<0) continue;
				drop += Sin(Tau*age*(446+152*Cos(k*4)+1440*age))*SmoothStep(0,.002f,age)*Exp(-age*48);
			}
			float env = SmoothStep(0,.003f,t)*(1-SmoothStep(.29f,.417f,t));
			float value = Clamp((knock+churn+.129f*drop)*env,-1,1);
			BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(2*i,2),(short)(value*26562));
		}
		return new AudioStreamWav { MixRate=rate, Format=AudioStreamWav.FormatEnum.Format16Bits, Data=pcm };
	}
}
