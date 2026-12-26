using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// An open clinker hull. A stitched pair of ribs defines the keel,
	// three strakes, gunwale and inner face. The ends narrow at different
	// rates to keep the overhanging bow distinct from the blunt transom.
	private void Rowboat(bool rowing=false)
	{
		var origin=rowing ? Vector3.Zero : new Vector3(GardenVoyage.Offset,-.151f,2.562f);
		Color navy=new("246483");
		const Finish trim=Finish.Hull;
		int n=far?7:16;
		_part=1;
		Vector3 Hull(float t,int side,float width,float height)
		{
			float r=.387f*(1-.547f*Pow(t,2)-.43f*Pow(Max(0,t),3));
			float z=t*(1.021f+.263f*height);
			float sheer=.123f*t*t+.076f*t;
			return origin+new Vector3(side*r*width,height+sheer,z);
		}
		float[] w=far?new[] {0,.913f,1,.884f,.672f}:new[] {0,.747f,.876f,.842f,.957f,.911f,1,1.048f,.953f,.824f,.676f};
		float[] h=far?new[] {-.129f,.06f,.217f,.218f,.111f}:new[] {-.159f,-.067f,.059f,.061f,.129f,.13f,.209f,.222f,.241f,.155f,.111f};
		foreach (int side in new[]{-1,1})
		{
			for (int k=0;k<n;k++)
			{
				float t=2f*k/n-1;
				float u=2f*(k+1)/n-1;
				for (int j=0;j<w.Length-1;j++)
				{
					bool outer=j<(far?2:6);
					bool stripe=!far && j==5;
					bool inlay=!far && j==7;
					Color c=inlay ? Pine : stripe ? Canvas : outer ? navy.Lightened(.032f*j) : j==w.Length-2 ? Honey : Beam;
					var a=Hull(t,side,w[j],h[j]); var b=Hull(u,side,w[j],h[j]);
					var shoulder=Hull(t,side,w[j+1],h[j+1]); var next=Hull(u,side,w[j+1],h[j+1]);
					Face(a,b,next,shoulder,(outer?1:-1)*side*X+Y*(outer?-.23f:1.02f),
						Tint(c,.038f),outer && !stripe?Finish.Awning:trim);
				}
			}
			Scull(origin,side,rowing);
			if (far) continue;
			var joint=origin+X*side*.377f+Y*.23f;
			Hoop(joint+Y*.031f,.058f,.016f,.038f,Brass,trim,9,-Pi,.13f);
		}
		foreach (int s in new[]{-1,1})
		{
			var port=Hull(s,-1,.942f,.212f); var starboard=Hull(s,1,.942f,.212f);
			var timber=Hull(s,0,0,.226f);
			var keel=Hull(s,0,0,-.119f);
			Polygon(new[]{keel,Hull(s,-1,.814f,.016f),port,starboard,Hull(s,1,.814f,.016f)},Z*s,Beam,trim);
			Rod(keel,timber+Y*.061f,.041f,OakGold,trim,far?4:8);
			Face(port,starboard,Hull(s*.786f,1,.88f,.181f),Hull(s*.786f,-1,.88f,.181f),Y,Wood,trim);
		}
		foreach (float p in new[]{-.618f,.011f,.613f})
			Rail(Hull(p,-1,.958f,.161f),Hull(p,1,.958f,.161f),.184f,.058f,Tint(OakGold),Y,trim);
		// Spile the sole from the very same inner ribs. Five boards and
		// four thin caulking seams close the bow from gunwale to gunwale.
		int boards=far?1:5;
		for (int i=0;i<2*boards-1;i++)
		{
			bool joint=(i&1)!=0;
			Color colour=joint?Beam.Darkened(.26f):Tint(Chestnut);
			float left=(i/2+(joint?.969f:0))/boards;
			float right=(i/2+(i==2*boards-2 || joint?1f:.969f))/boards;
			Vector3 Strip(int ring,float at) =>
				Hull(2f*ring/n-1,1,(2*at-1)*w[^1],h[^1]);
			for (int k=0;k<n;k++)
				Face(Strip(k,left),Strip(k+1,left),Strip(k+1,right),Strip(k,right),Y,colour,trim);
		}
		_part=0;
	}

	private void Scull(Vector3 centre,int side,bool rowing)
	{
		var hinge=centre+X*side*.377f+Y*.261f;
		var d=rowing ? X*side : new Vector3(-.171f*side,0,.98527f);
		var kind=rowing?Finish.Oar:Finish.Hull;
		_part=side;
		Rod(hinge-d*.316f,hinge+d*.699f,.022f,OakGold,kind,far?4:8);
		Rail(hinge+d*.547f,hinge+d*.805f,.131f,.041f,Honey,Y,kind);
		if (!far)
		{
			Rod(hinge-d*.318f,hinge-d*.211f,.029f,Beam,kind,7);
			Rod(hinge+d*.471f,hinge+d*.51f,.035f,Brass,kind,7);
			Rail(hinge+d*.729f,hinge+d*.779f,.134f,.044f,Canvas,Y,kind,false);
		}
		_part=1;
	}

	private void Wake()
	{
		foreach (int side in new[]{-1,1})
		{
			for (int i=0;i<17;i++)
			{
				_part=side*(1+(i+.49f)/17f);
				var p=new Vector3(side*Range(-.09f,.08f),Range(.078f,.105f),0);
				var trail=new Vector3(.149f*side,0,-1).Normalized();
				var extent=trail*Range(.063f,.245f);
				var light=new Color("a4ece5").Lerp(Foam,Wave(i,side));
				var w=X*Range(.014f,.037f);
				Polygon(new[]{p-extent,p+w,p+extent,p-w},Y,light,Finish.Wake);
			}
			for (int j=0;j<6;j++)
			{
				_part=side*(1+(j+.53f)/6f);
				var splash=new Vector3(.02f,.049f,.024f);
				Gem(Vector3.Zero,splash*Range(.66f,1.4f),Foam,Finish.Spindrift);
			}
		}
		_part=0;
	}

	private void BoatShed()
	{
		const float early=1.56f,last=3.546f,roof=1.997f,peak=2.691f;
		const Finish tile=Finish.Tile;
		foreach (int side in new[]{-1,1})
		{
			var x=X*(side==1?.918f:-.826f);
			var a=x+Z*early; var b=x+Z*last;
			var eave=X*side*.985f+Y*roof;
			var ridge=Y*peak;
			foreach (var p in new[]{a,b})
			{
				Rail(p,p+Y*2.166f,.135f,.14f,Chestnut);
				if (!far)
				{
					Rail(p+Y*1.697f,p-x*.445f+Y*2.069f,.071f,.086f,Honey);
					Rail(p+Y*1.667f,p+Y*2.103f+Z*(p==a?.399f:-.399f),.084f,.083f,Honey,X);
					Block(p+Y*1.71f,new(.165f,.049f,.167f),Brass,Finish.Brass);
					Block(p+Y*.492f,new(.183f,.078f,.195f),Oxide,Finish.Iron);
				}
			}
			Rail(a+Y*2.104f,b+Y*2.104f,.12f,.131f,Honey,Y);
			int rows=far?2:6;
			for (int j=0;j<rows;j++)
			{
				var start=eave.Lerp(ridge,(float)j/rows);
				var end=eave.Lerp(ridge,(j+1f)/rows)-Y*.04f;
				if (far)
					Face(start+Z*1.319f,end+Z*1.319f,end+Z*3.786f,start+Z*3.786f,Y,Tint(Patina),tile);
				else
				{
					for (int i=0;i<11;i++)
					{
						var p=Z*(1.429f+i*.224f);
						Rail(start+p-X*side*.026f,end+p,.221f,.081f,Tint(Patina),Y+X*.71f*side,tile,false);
					}
				}
			}
			foreach (float z in new[]{1.329f,3.789f})
			{
				Rail(eave+Z*z-Z*.009f,ridge+Z*z,.134f,.119f,OakGold);
				if (!far) Rail(eave+Z*z-Y*.085f,ridge+Z*z-Y*.07f,.077f,.086f,Canvas);
			}
		}
		foreach (float z in new[]{1.466f,3.651f})
		{
			Vector3 o=new(0,2.114f,z);
			Rail(o-X*.902f,o+X*.902f,.167f,.167f,Beam);
			Polygon(new[]{o-X*.875f,o+X*.875f,o+Y*.56f},z>2?Z:-Z,Spruce,Finish.Oak);
			if (far) continue;
			for (int i=-1;i<=1;i++)
			{
				float t=.544f-.302f*Abs(i);
				var foot=o+X*i*.423f;
				Rail(foot,foot+Y*t,.068f,.152f,Honey);
			}
			Port(o+Y*.218f+Z*(z>2?.094f:-.094f),z>2?Z:-Z,.099f);
		}
		Rod(new(0,peak,1.294f),new(0,peak,3.856f),.073f,SlateBlue,tile,far?4:10);
		// The long opening faces the jetty. A painted starboard wall
		// shelters the skiff without closing off the player's walkway.
		for (int j=0;j<(far?1:7);j++)
			Rail(new(.914f,far?.607f:.196f+j*.14f,early),new(.914f,far?.607f:.196f+j*.14f,last),
				far?.887f:.138f,.054f,Tint(Spruce),X);
		Rail(new(.914f,1.13f,early),new(.914f,1.13f,last),.093f,.125f,Pine,X);
		Marker(new(.824f,1.337f,3.667f));
		if (far) return;
		// Lifebuoy and white binding on the first post.
		var hoop=new Vector3(-.771f,1.235f,early-.11f);
		for (int i=0;i<8;i++)
			Hoop(hoop,.238f,.083f,.076f,i%2==0?Vermilion:Canvas,Finish.Twine,4,Pi*i/4,Pi*(i+1)/4);
	}
}
