using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// A shepherd's crook in two pieces. Only the little ring and the parts
	// below it swing about the suspension point in the vertex shader.
	private void LampPost()
	{
		float x = -.38f;
		Rock(new(x,.121f,0),new(.41f,.384f,.446f),Slate);
		Rail(new(x,.252f,0),new(x,2.025f,0),.142f,.158f,Hazel);
		Block(new(x,.33f,0),new(.212f,.085f,.212f),Oxide,Finish.Iron);
		Block(new(x,2.018f,0),new(.216f,.093f,.224f),Pine);
		Rod(new(x,2.015f,0),new(x,2.151f,0),.064f,Brass,Finish.Brass,8);
		Hoop(new(-.074f,1.77f,0),.333f,.052f,.047f,Oxide,Finish.Iron,far?8:18,0,Pi);
		if (!far)
		{
			Hoop(new(-.162f,1.835f,0),.143f,.026f,.034f,Oxide,Finish.Iron,16,-Pi*.88f,Pi*.41f);
			foreach (float y in new[] {.51f,1.56f,1.767f,1.928f})
			{
				Block(new(x,y,0),new(.168f,.044f,.19f),Oxide,Finish.Iron);
				Rod(new(x,y,-.106f),new(x,y,.106f),.02f,Brass,Finish.Brass,7);
			}
		}

		const int sides = 6;
		Vector3 Corner(int i,float r,float y)
		{
			float a = Tau*i/sides;
			return new(.23f+r*Cos(a),y,r*Sin(a));
		}
		void Ring(float bottom,float r1,float top,float r2,Color color,Finish finish=Finish.Lamp)
		{
			for (int k=0;k<sides;k++)
			{
				var a = Corner(k,r1,bottom);
				var b = Corner(k+1,r1,bottom);
				Face(a,b,Corner(k+1,r2,top),Corner(k,r2,top),a-new Vector3(.23f,bottom,0),
					finish == Finish.Flame ? color : Tint(color,.067f),finish);
			}
		}

		Rod(new(.23f,1.716f,0),new(.23f,1.808f,0),.038f,Brass,Finish.Brass,7);
		Hoop(new(.23f,1.696f,0),.078f,.025f,.025f,Brass,Finish.Lamp,far?7:13);
		Rod(new(.23f,1.589f,0),new(.23f,1.666f,0),.051f,Oxide,Finish.Lamp,7);
		Ring(1.462f,.289f,1.621f,.043f,new Color("627868"));
		Ring(1.423f,.291f,1.462f,.289f,Brass);
		Ring(1.408f,.212f,1.423f,.291f,Oxide);
		Ring(1.024f,.156f,1.409f,.211f,new Color("ffcf68"),Finish.Flame);
		Ring(.976f,.202f,1.028f,.188f,Brass);
		Ring(.883f,.023f,.976f,.202f,Oxide);
		for (int i=0;i<sides;i++)
		{
			Vector3 a = Corner(i,.161f,1.022f), b = Corner(i,.22f,1.42f);
			Rod(a,b,.021f,Oxide,Finish.Lamp,far?4:6);
			if (far) continue;
			var c = Corner(i+1,.161f,1.022f);
			var top = Corner(i+1,.22f,1.42f);
			Rod(Corner(i,.291f,1.467f),Corner(i,.041f,1.622f),.011f,Brass,Finish.Lamp,5);
			Vector3 crest = (top+b)*.5f;
			Rod(crest,a.Lerp(b,.763f),.011f,Oxide,Finish.Lamp,5);
			Rod(crest,c.Lerp(top,.763f),.011f,Oxide,Finish.Lamp,5);
		}
		Rod(new(.23f,.831f,0),new(.23f,.92f,0),.041f,Brass,Finish.Lamp,8);
	}
}
