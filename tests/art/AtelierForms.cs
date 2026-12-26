using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private static readonly Color Jade = new("28634c"), Herb = new("579a4c"),
		SpringLeaf = new("a7c944"), GrassBlade = new("6ea83c"), Ochre = new("db692b"),
		Pearl = new("fff6d8"), CherryBlush = new("fdacbb");

	private void Atelier(string item)
	{
		if (item.StartsWith("Half",System.StringComparison.Ordinal))
		{
			_half=true;
			item=item[4..];
		}
		if (item.StartsWith("Rim",System.StringComparison.Ordinal))
		{
			Edging(System.Enum.Parse<GardenRim>(item[3..]));
			return;
		}
		switch (item)
		{
			case "Lavender": LavenderBed(); break;
			case "Sunflower": SunflowerBed(); break;
			case "Poppy": PoppyBed(); break;
			case "Bellflower": BellflowerBed(); break;
			case "Tulip": TulipBed(); break;
			case "Daisy": DaisyBed(); break;
			case "Hydrangea": Hydrangea(); break;
			case "Lupin": Lupins(); break;
			case "Fern": Ferns(); break;
			case "Daffodil": Daffodils(); break;
			case "Cornflower": Cornflowers(); break;
			case "Foxglove": Foxgloves(); break;
			case "Peony": Peonies(); break;
			case "Magnolia": Magnolia(); break;
			case "Lemon": LemonTree(); break;
			case "Wheat": Wheat(); break;
			case "Carrot": Carrots(); break;
			case "Mint": Mint(); break;
			case "Townhouse": TownHouse(); break;
			case "Clocktower": ClockTower(); break;
			case "Florist": Florist(); break;
			case "FlowerCart": FlowerCart(); break;
			case "Bakery": Bakery(); break;
			case "Cafe": CoffeeHouse(); break;
			case "Bistro": BistroTable(); break;
			case "Plaza": Paving(); break;
			case "Arcade": Portico(); break;
			case "Cherry": Orchard(Finish.Cherry); break;
			case "Apple": Orchard(Finish.Leaves); break;
			case "Maple": Orchard(Finish.Maple); break;
			case "Fir": Fir(); break;
			case "Willow": Willow(); break;
			case "Currant": Currant(); break;
			case "Pumpkin": Pumpkin(); break;
			case "Strawberry": Strawberry(); break;
			case "Tomato": Tomato(); break;
			case "Boardwalk": TimberPath(false); break;
			case "DeckLink": TimberPath(true); break;
			case "DeckJoint": DeckJoint(); break;
			case "Fence": Picket(false); break;
			case "FenceLink": Picket(true); break;
			case "Hedge": Topiary(false); break;
			case "HedgeLink": Topiary(true); break;
			case "Pavilion": Pavilion(); break;
			case "Swing": Swing(); break;
			case "Greenhouse": Glasshouse(); break;
			case "Firepit": Firepit(); break;
			case "Windmill": Windmill(); break;
			case "Garland": FairyLights(false); break;
			case "GarlandLink": FairyLights(true); break;
			case "Spring": Source(); break;
			case "Channel": Rill(false); break;
			case "WaterLink": Rill(true); break;
			case "Pond": Pond(); break;
			case "Lily": LilyPond(); break;
			case "Reeds": ReedBed(); break;
			case "Footbridge": Footbridge(); break;
			case "Jet": Fountain(); break;
			case "Waterwheel": PaddleWheel(); break;
			case "Spout": Spout(); break;
			case "Cottage": Cottage(); break;
			case "Market": MarketStall(); break;
			case "Pergola": Pergola(); break;
			case "Wall": StoneWall(false); break;
			case "WallLink": StoneWall(true); break;
			case "Gate": CourtyardGate(); break;
			case "Vine": Vineyard(); break;
			case "Raised": RaisedBed(); break;
			case "Rose": Rosebush(); break;
			case "Parasol": Parasol(); break;
			case "Iris": IrisBed(); break;
			case "Lotus": LotusBed(); break;
			case "Marigold": MarigoldBed(); break;
			case "Windtower": TowerMill(); break;
			case "SpanFlat": Drawbridge(GardenSpan.Flat); break;
			case "SpanSide": Drawbridge(GardenSpan.Side); break;
			case "SpanCorner": Drawbridge(GardenSpan.Corner); break;
			case "Pier": Wharf(GardenTool.Pier); break;
			case "Seabench": Wharf(GardenTool.Seabench); break;
			case "Skiff": Wharf(GardenTool.Skiff); break;
			case "Boathouse": Wharf(GardenTool.Boathouse); break;
			case "Voyage": Rowboat(true); Wake(); break;
			case "Beacon": Wharf(GardenTool.Beacon); break;
			case "BoxPetunia": WindowBox(GardenRim.Chickweed); break;
			case "BoxLobelia": WindowBox(GardenRim.Star); break;
			case "BoxViola": WindowBox(GardenRim.Crocus); break;
			case "BoxBidens": WindowBox(GardenRim.Feather); break;
			case "BoxGeranium": WindowBox(GardenRim.Clover); break;
			default: throw new System.ArgumentException(item);
		}
	}

	private static Vector3 Radial(float a) => new(Cos(a),0,Sin(a));
	private static Vector3 Perp(Vector3 direction) =>
		direction.Cross(Abs(direction.Y)>.91f ? Z : Y).Normalized();

	// Open tapered tubes. Ends are inside another stem, leaf, flower or fruit.
	private void Twig(Vector3 a,Vector3 b,float baseRadius,float tipRadius,Color tint,
		Finish paint=Finish.Blade,int n=5)
	{
		var axis=(b-a).Normalized();
		var start=Perp(axis);
		for (int i=0;i<n;i++)
		{
			var u=start.Rotated(axis,Tau*i/n);
			var v=start.Rotated(axis,Tau*(i+1)/n);
			var normal=(u+v).Normalized();
			Face(a+u*baseRadius,b+u*tipRadius,b+v*tipRadius,a+v*baseRadius,normal,
				tint.Lightened(.042f*(1+normal.Y)),paint);
		}
	}

	// Scaled latitude rings with sunlit shoulders. Optional ridges allow for
	// fluted squashes and bumpy flower heads without a second material.
	private void Orb(Vector3 o,Vector3 radius,Color colour,Finish paint,int steps=7,int rows=4,
		float lobes=0,Vector3? axis=null)
	{
		Vector3 pole=axis?.Normalized() ?? Y;
		Vector3 tangent=Perp(pole), side=pole.Cross(tangent);
		Vector3 Point(int i,int h)
		{
			float a=Tau*i/steps, t=Pi*(h/(float)rows-.5f);
			var ring=(tangent*Cos(a)*radius.X+side*Sin(a)*radius.Z);
			return o+pole*(Sin(t)*radius.Y)+ring*Cos(t)*(1+(i%2==0?1:-1)*lobes);
		}
		for (int h=0;h<rows;h++)
		{
			var shade = colour.Darkened(.24f).Lerp(colour.Lightened(.12f),(h+.5f)/rows);
			for (int i=0;i<steps;i++)
			{
				Vector3 a=Point(i,h),b=Point(i+1,h),c=Point(i+1,h+1),d=Point(i,h+1);
				var normal = (a+b+c+d)*.25f-o;
				if (h==0) Polygon(new[] { o-pole*radius.Y,c,d },normal,shade,paint);
				else if (h==rows-1) Polygon(new[] { a,b,o+pole*radius.Y },normal,shade,paint);
				else Face(a,b,c,d,normal,shade,paint);
			}
		}
	}

	private void Gem(Vector3 o,Vector3 radius,Color colour,Finish paint)
	{
		// Eight facets with a highlight and a little shadow at the base.
		for (int i=0;i<4;i++)
		{
			var d=Radial(i*Pi*.5f);
			var a=o+d*radius;
			var b=o+Radial((i+1)*Pi*.5f)*radius;
			Polygon(new[]{a,b,o+Y*radius.Y},Y,i==0?colour.Lightened(.12f):colour,paint);
			Polygon(new[]{a,b,o-Y*radius.Y},-Y,colour.Darkened(.21f),paint);
		}
	}

	private void Blade(Vector3 basePoint,Vector3 ray,float width,Vector3 face,Color tint,
		Finish kind=Finish.Blade,float bow=.07f,bool simple=false)
	{
		Vector3 d=ray.Normalized();
		var side=face.Cross(d).Normalized();
		if (side.LengthSquared()<.1f) side=Perp(d);
		face=d.Cross(side).Normalized();
		var mid=basePoint+ray*.395f+face*bow;
		var edge=side*width;
		var tip=basePoint+ray;
		if (far || simple)
		{
			Polygon(new[] {basePoint,mid-edge,mid+edge},face,tint.Darkened(.18f),kind);
			Polygon(new[] {mid-edge,mid+edge,tip},face,tint,kind);
			return;
		}
		var rib=mid+face*(width*.31f);
		foreach (int s in new[]{-1,1})
		{
			var fold=mid+edge*s;
			var end=mid+ray*.273f+edge*(s*.63f)-face*(bow*.21f);
			Color color=s==1 ? tint : tint.Darkened(.114f);
			Polygon(new[] { basePoint,fold,rib },face,color.Darkened(.182f),kind);
			Polygon(new[] { fold,end,rib },face,color,kind);
			Polygon(new[] { rib,end,tip },face,color.Lightened(.08f),kind);
		}
	}

	// Curved flower rays, folded up along the edges. Petals overlap at their
	// roots and stop at slightly different distances from the centre.
	private void Corolla(Vector3 o,Vector3 axis,int count,float radius,float width,float height,
		Color tint,float twist=0,Finish paint=Finish.Flower,float notch=0)
	{
		axis=axis.Normalized();
		var start=Perp(axis);
		for (int i=0;i<count;i++)
		{
			var u=start.Rotated(axis,twist+Tau*i/count);
			var v=axis.Cross(u);
			var r=radius*Range(.933f,1.055f);
			var p=o+u*r+axis*(height*Range(.85f,1.1f));
			var face=(axis*radius-u*height).Normalized();
			var c=Tint(tint,.083f);
			var left=p-u*(r*.184f)-v*width;
			var right=p-u*(r*.184f)+v*width;
			if (far)
			{
				Polygon(new[] {o,left+u*r*.11f,right+u*r*.11f},face,c,paint);
				continue;
			}
			var mid=o+u*r*.54f+axis*(height*.31f-.086f*radius);
			Vector3 a=mid-v*(width*.825f), b=mid+v*(width*.825f);
			var ridge=mid+axis*width*.265f;
			Polygon(new[]{o,a,ridge},face,c.Darkened(.231f),paint);
			Polygon(new[]{o,b,ridge},face,c.Darkened(.184f),paint);
			Polygon(new[]{a,left,ridge},face,c.Darkened(.062f),paint);
			Polygon(new[]{b,right,ridge},face,c,paint);
			Polygon(new[]{left,right,ridge},face,c.Lightened(.035f),paint);
			if (notch>0)
			{
				var split=p-u*(notch*r);
				Polygon(new[]{ left,p-v*(width*.54f),split },face,c.Lightened(.123f),paint);
				Polygon(new[]{ right,p+v*(width*.54f),split },face,c.Lightened(.081f),paint);
				Polygon(new[]{ split,left,right },face,c,paint);
			}
			else Polygon(new[]{left,p,right},face,c.Lightened(.148f),paint);
		}
	}

	private void Rosette(Vector3 basePoint,float size,int count,Color tint,Finish kind=Finish.Blade)
	{
		for (int i=0;i<count;i++)
		{
			var d=Radial(Tau*i/count+Range(-.3f,.3f));
			Blade(basePoint,(d*Range(.395f,.96f)+Y*Range(.188f,.675f))*size,
				Range(.107f,.217f)*size,Y,Tint(tint,.154f),kind,size*.196f);
		}
	}

	private Vector3 Stem(Vector3 p,Vector3 lean,float width,Color green,int n=1,Finish finish=Finish.Blade)
	{
		var mid=p+lean*.53f+Perp(lean.Normalized())*(lean.Length()*.061f);
		if (far) Twig(p,p+lean,width*1.12f,width*.79f,green,finish,3);
		else
		{
			Twig(p,mid,width,width*.881f,green.Darkened(.081f),finish,4);
			Twig(mid,p+lean,width*.881f,width*.59f,green,finish,4);
		}
		for (int j=0;j<n;j++)
		{
			float t=.18f+j*.52f/n;
			var root=t<.53f?p.Lerp(mid,t/.53f):mid.Lerp(p+lean,(t-.53f)/.47f);
			if (far) root=p+lean*t;
			var forward=Radial(j*2.39f+p.X*2.2f+p.Z*1.17f);
			var len=lean.Length()*Range(.223f,.333f);
			Blade(root,(forward+Y*Range(-.218f,.48f))*len,len*.31f,Y,Tint(green,.154f),finish,len*.25f);
		}
		return p+lean;
	}
}
