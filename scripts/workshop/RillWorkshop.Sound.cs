using Godot;
using System;
using System.Buffers.Binary;
using static Godot.Mathf;

internal partial class RillWorkshop
{
	private AudioStreamPlayer _ratchet, _splash;

	private void BuildSound()
	{
		if (DisplayServer.GetName()=="headless") return;
		AudioStreamPlayer AddSound(AudioStreamWav effect)
		{
			var speaker = new AudioStreamPlayer { Bus = "Effects", MaxPolyphony=3, Stream=effect, VolumeDb=-13 };
			AddChild(speaker);
			return speaker;
		}
		_ratchet = AddSound(Sample(false));
		_splash = AddSound(Sample(true));
	}

	private void Feedback(bool solved)
	{
		if (_ratchet==null) return;
		_ratchet.PitchScale = 1.036f-.018f*(_cursor%5);
		_ratchet.Play();
		if (solved) _splash.Play();
	}

	// A pair of short wood knocks or falling droplets. Generate these two
	// effect buffers once on entry, independent of the ambient sound sliders.
	private static AudioStreamWav Sample(bool splash)
	{
		const int rate = 22050;
		var random = new Random(14);
		byte[] pcm = new byte[RoundToInt((splash?.85f:.23f)*rate)*2];
		float hiss = 0;
		for (int i=0;i<pcm.Length/2;i++)
		{
			float t = i/(float)rate;
			hiss = Lerp(hiss,random.NextSingle()*2-1,.37f);
			float value = 0;
			for (int k=0;k<(splash ? 6 : 2);k++)
			{
				float age = t-(splash ? k*.069f+.137f : k*.083f);
				if (age<0) continue;
				float tone = splash ? 473f+232f*Cos(k*4.3f)+1060f*age : 206+69*k;
				float phase = Tau*age*tone;
				float noise = splash ? .26f*hiss : .87f*hiss+.31f*Sin(phase*2.7f);
				value += (.53f*Sin(phase)+noise)*Exp(-age*(splash ? 26 : 57))*
					Min(1f,age*1170)*(splash ? .68f : 1f);
			}
			BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i*2,2),(short)(Clamp(value,-1,1)*27646));
		}
		return new AudioStreamWav { MixRate=rate, Format=AudioStreamWav.FormatEnum.Format16Bits, Data=pcm };
	}
}
