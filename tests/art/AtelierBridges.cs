using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// Two bascule leaves share the harbour shader and one surface with
	// the fixed timbers. The sign of UV2.y is the direction towards the
	// middle of the river, its absolute value is the local pivot axis.
	private void Drawbridge(GardenSpan span)
	{
		TimberPath(false);
		float a=span.Mid-GardenSpan.Leaf, b=span.Mid+GardenSpan.Leaf;
		const float top=GardenSpan.Ramp+GardenSpan.Run;
		SpanDeck(GardenSpan.Ramp,top,.513f,.905f);
		SpanDeck(top,a-.031f,.905f,.918f);
		SpanDeck(b+.031f,span.End,.918f,1.016f);
		foreach (int side in new[]{-1,1})
		{
			BridgePosts(new Vector2(.512f*side,1.162f),new(.877f*side,top),false);
			BridgePosts(new(.877f*side,top),new(.906f*side,a-.311f),side<0);
			BridgePosts(new(.947f*side,span.End-.127f),new(.906f*side,b+.311f),side>0);
		}
		foreach (int direction in new[]{1,-1})
		{
			Marker(span.Lamp(direction)-Y*.217f);
			LiftingLeaf(span.Mid,direction);
		}
		SeaSeat(Z*span.Seat+Y*GardenSpan.Rise,-Z);
	}

	private void SpanDeck(float from,float to,float start,float end)
	{
		const float deck=GardenSpan.Floor;
		var slope=new Vector3(0,GardenSpan.Deck(to)-GardenSpan.Deck(from),to-from);
		var face=slope.Cross(X).Normalized();
		int n=CeilToInt(slope.Length()/(far?.541f:.201f));
		float step=slope.Length()/n;
		for (int i=0;i<n;i++)
		{
			float t=(i+.5f)/n, z=Lerp(from,to,t);
			float w=Lerp(start,end,t)+Range(-.011f,.013f);
			var p=Z*z+Y*(GardenSpan.Deck(z)+Wave(i,8)*.003f)-face*.047f;
			var colour=OiledPlank(i);
			Rail(p-X*w,p+X*w,step-.008f,.094f,colour,face,Finish.Trunk);
			if (far) continue;
			foreach (int side in new[]{-1,1})
			{
				var nail=p+X*(w-.164f)*side+face*.045f;
				Rod(nail,nail+face*.011f,.017f,Oxide,Finish.Iron,5);
			}
		}
		foreach (int s in new[]{-1,1})
		{
			var baseA=new Vector3((start-.162f)*s,GardenSpan.Deck(from)-.174f,from);
			var baseB=new Vector3((end-.162f)*s,deck-.174f,to);
			Rail(baseA,baseB,.123f,.171f,Deep,face,Finish.Trunk,soft:false);
		}
	}

	private void BridgePosts(Vector2 start,Vector2 end,bool lamp)
	{
		Vector3 Anchor(Vector2 o)=>new(o.X,GardenSpan.Deck(o.Y),o.Y);
		var a=Anchor(start);
		var b=Anchor(end);
		int n=CeilToInt(a.DistanceTo(b)/1.768f);
		for (int j=0;j<=n;j++)
		{
			bool last=j==n;
			var p=a.Lerp(b,(float)j/n);
			// A full copper shoe on the timber at the lip of each leaf.
			if (!last || !IsEqualApprox(end.Y,GardenSpan.Ramp+GardenSpan.Run))
			{
				var foot=p-Y*(p.Y+.574f);
				float h=last&&lamp?.947f:.773f;
				var cap=p+Y*h;
				Block((cap+foot)*.5f,new(.136f,cap.Y-foot.Y,.136f),Tint(Beam));
				if (!far)
				{
					Rod(cap-Y*.153f,cap-Y*.116f,.099f,Brass,Finish.Brass,8);
					Block(cap-Y*.069f,new(.181f,.091f,.181f),Patina,Finish.Iron);
					Block(cap-Y*.015f,new(.212f,.048f,.212f),Copper,Finish.Iron);
					if (!last || !lamp) Course(cap,0,.139f,.083f,.027f,OakGold,Finish.Brass,4);
					Block(p-Y*.188f,new(.181f,.154f,.171f),Oxide,Finish.Iron);
					Block(p-Y*.211f,new(.196f,.032f,.181f),Brass,Finish.Brass);
					var o=p+X*Sign(p.X)*.068f+Y*.52f;
					Rod(o,o+X*Sign(o.X)*.018f,.033f,Brass,Finish.Brass,6);
				}
			}
			if (last) continue;
			var q=a.Lerp(b,(float)(j+1)/n);
			var upper=p+Y*.608f;
			var lower=q+Y*.608f;
			Rail(upper,lower,.119f,.097f,Tint(OakGold),Y);
			if (far) continue;
			Rail(p+Y*.161f,q+Y*.161f,.063f,.088f,Tint(Beam),Y,soft:false);
			var m=(upper+lower)*.5f;
			Rail(p+Y*.17f,m,.057f,.069f,Patina,X,Finish.Iron,false);
			Rail(q+Y*.17f,m,.057f,.069f,Patina,X,Finish.Iron,false);
			Rail(p-Y*.545f,q-Y*.18f,.084f,.09f,Tint(Beam),X,Finish.Trunk,soft:false);
		}
	}

	private void LiftingLeaf(float middle,int dir)
	{
		float pin=middle-dir*GardenSpan.Leaf;
		var axis=Z*pin+Y*GardenSpan.HingeY;
		var travel=Z*dir;
		_part=dir*pin;
		float start=pin+dir*.025f;
		float end=middle-dir*.021f;
		SpanDeck(Min(start,end),Max(start,end),.768f,.768f);
		foreach (int side in new[]{-1,1})
		{
			var outer=X*side;
			var root=axis+outer*.627f;
			var tip=root+travel*1.798f;
			var sills=root+travel*.146f;
			var rail=Y*.666f;
			Rail(root+rail,tip+rail+travel*.088f,.101f,.081f,Brass,Y,Finish.Brass);
			foreach (var p in new[]{sills,tip})
				Rail(p,p+rail,.069f,.086f,SlateBlue,Z,Finish.Iron,false);
			if (!far)
			{
				var top=(sills+tip)*.5f+rail*.943f;
				Rail(sills+Y*.164f,tip+Y*.164f,.042f,.041f,SlateBlue,Y,Finish.Iron,false);
				foreach (var p in new[]{sills,tip})
				{
					var low=p+Y*.173f;
					Rail(low,top,.051f,.047f,Tint(Patina),X,Finish.Iron,false);
					Rail(p+rail,low.Lerp(top,.496f),.033f,.039f,Brass,X,Finish.Brass,false);
					Rod(p+Y*.577f,p+Y*.602f,.061f,Brass,Finish.Brass,6);
				}
				var band=axis+outer*.756f-Y*.037f;
				Rail(band,band+travel*1.903f,.143f,.053f,Spruce,X,Finish.Iron,false);
				var seal=axis+travel*1.876f+outer*.313f+Y*.061f;
				Rail(seal-outer*.19f,seal+outer*.19f,.048f,.012f,Brass,Y,Finish.Brass,false);
			}
			var centre=axis+outer*.917f;
			Rod(centre-outer*.24f,centre+outer*.098f,.192f,SlateBlue,Finish.Iron,far?6:14);
			if (!far)
			{
				var hub=centre+outer*.102f;
				Rod(hub-outer*.026f,hub+outer*.01f,.174f,Brass,Finish.Brass,14);
				Rod(hub+outer*.01f,hub+outer*.03f,.118f,Patina,Finish.Iron,12);
				Rod(hub+outer*.03f,hub+outer*.063f,.069f,Copper,Finish.Brass,6);
				for (int k=0;k<8;k++)
				{
					var direction=Y.Rotated(X,k*Pi*.25f);
					Box(hub-outer*.036f+direction*.19f,outer*.042f,direction*.031f,direction.Cross(X)*.037f,Copper,Finish.Iron);
				}
			}
		}
		_part=0;
	}
}
