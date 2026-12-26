using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// A bent trunk, buttress roots and forks share the same silhouettes at
	// both distances. Short scars and twilight on the bark only up close.
	private void Branch(Vector3 a,Vector3 b,float from,float to,Color bark)
	{
		Twig(a,b,from,to,bark,Finish.Trunk,far ? 5 : 8);
		if (far || from<.064f) return;
		var axis=(b-a).Normalized();
		for (int i=0;i<5;i++)
		{
			var ray=Perp(axis).Rotated(axis,i*Spiral);
			var along=axis.Cross(ray);
			var h=Range(.18f,.77f);
			var width=Lerp(from,to,h);
			var basePoint=a.Lerp(b,h)+ray*width*.938f;
			var tint=Tint(i%2==0?bark.Darkened(.38f):bark.Lightened(.11f));
			Blade(basePoint,along*(width*.52f)+axis*.025f,width*.092f,ray,tint,Finish.Trunk,.018f);
		}
	}

	private void Roots(Vector3 bend,float r,Color bark)
	{
		var p=Y*.226f;
		Branch(-Y*.063f,p,r*1.73f,r*1.07f,bark.Darkened(.31f));
		Branch(p-Y*.027f,bend,r*1.14f,r*.775f,bark);
		if (far) return;
		for (int i=0;i<7;i++)
		{
			var d=Radial(i*Spiral);
			var b=d*r*Range(1.46f,2.4f)+Y*.037f;
			Twig(p+d*r*.575f,b,r*.63f,r*.371f,Tint(bark),Finish.Trunk);
			Twig(b,b*1.5f-Y*.096f,r*.371f,.018f,bark.Darkened(.26f),Finish.Trunk);
		}
	}

	// Outer sprays use the project's painted birch leaf clusters. Their
	// local normals remain fixed to the branches, even when looking up
	// from below. The UV2 flag separates sprays from opaque fruit and bark.
	private void Spray(Vector3 centre,Vector3 right,Vector3 up,Vector3 normal,Color colour,Finish kind)
	{
		void Point(float s,float t)
		{
			_surface.SetUV2(new((int)kind+1,1));
			_surface.SetUV(new(.5f+s*.5f,.5f-t*.5f));
			_surface.SetColor(t>0?colour:colour.Darkened(.24f));
			_surface.SetNormal(normal);
			_surface.AddVertex(centre+right*s+up*t);
		}
		Point(-1,-1); Point(1,-1); Point(1,1);
		Point(-1,-1); Point(1,1); Point(-1,1);
	}

	private void Crown(Vector3 o,Vector3 size,Color tint,Finish kind,int seed)
	{
		int layers=far?15:31;
		for (int i=0;i<layers;i++)
		{
			var y=1.94f*(i+.381f)/layers-.968f;
			var d=Radial(seed+i*Spiral)*Sqrt(1-y*y)+Y*y;
			var normal=(d+Y*.497f).Normalized();
			var tangent=Perp(d).Rotated(d,i*.942f);
			var along=d.Cross(tangent);
			var p=o+d*size*(.881f+.196f*Wave(i,seed));
			float width=(far?.362f:.271f)*(.736f+.429f*Wave(i+4,seed));
			var hue=tint.Lerp(tint.Lightened(.236f),Wave(i,seed)*.636f+.271f);
			if (kind==Finish.Cherry && i%5==1) hue=hue.Darkened(.291f);
			Spray(p,tangent*width,along*width*.94f,normal,hue,kind);
		}
	}

	private void Cloud(Vector3 o,Vector3 size,Color tint,Finish kind,int seed)
	{
		var hue=Tint(tint,.083f);
		bool leafy=kind!=Finish.Leaf;
		if (leafy) Crown(o,size,hue,kind,seed);
		Orb(o,size*(leafy?.874f:far?1.071f:.91f),leafy?hue.Darkened(.184f):hue,kind,far?8:12,far?3:5,.083f);
		if (far)
		{
			for (int i=0;i<2;i++)
			{
				Vector3 d=Radial(seed+i*Spiral);
				Gem(o+(d*.72f+Y*.24f)*size,size*(leafy?.339f:.53f),tint,kind);
			}
			return;
		}
		bool maple=kind==Finish.Maple;
		for (int i=0;i<11;i++)
		{
			var d=Radial(i*Spiral+seed);
			var face=(d+Y*(.72f*Sin(i*3.67f)+.174f)).Normalized();
			var shoulder=o+face*size*.735f;
			var light=Clamp(.073f+.25f*face.Y,0,.33f);
			Orb(shoulder,size*Range(.291f,.483f),Tint(hue,.172f).Lightened(light),kind,6,3,.14f);
			// Outer tufts catch the light beyond the darker core.
			for (int j=-1;j<=1;j++)
			{
				var dir=d.Rotated(Y,j*.668f);
				var p=shoulder+face*size*.257f;
				var c=Tint(hue,.23f);
				var end=(dir+Y*Range(-.755f,.214f))*Range(.116f,.214f);
				if (maple)
				{
					for (int k=-1;k<=1;k++)
						Blade(p,end.Rotated(Y,k*.63f)*(k==0?1.19f:.683f),.048f,Y,c,kind,.034f,true);
				}
				else Blade(p,end,.076f,Y,c,kind,.043f);
			}
		}
	}

	private void Orchard(Finish leaf)
	{
		bool cherry=leaf==Finish.Cherry, maple=leaf==Finish.Maple;
		Color bark=new(cherry?"67413d":maple?"713934":"795138");
		var bend=new Vector3(maple?.085f:cherry?-.207f:-.094f,maple?1.104f:cherry?.934f:.807f,-.062f);
		var fork=new Vector3(cherry?.209f:.048f,1.688f,.142f);
		Roots(bend,.154f,bark);
		Branch(bend,fork,.134f,.091f,bark);
		float lift=maple?.326f:0;
		var top=new Vector3(-.061f,2.731f+lift,.039f);
		Branch(fork,top,.113f,.048f,bark);

		for (int i=0;i<10;i++)
		{
			var d=Radial(Spiral*i+.447f);
			float spread=i<5?.844f:i<9?.628f:0;
			float h=i<5?2.092f:i<9?2.656f:3.126f;
			if (maple) { h+=.194f+.724f*i/9; spread*=1.09f; }
			if (cherry) { spread*=1.157f; h+=d.X*.217f-.114f; }
			var o=d*spread+Y*(h+.263f*Wave(i,2));
			var a=i<5?bend.Lerp(fork,.209f*i):fork.Lerp(top,.225f*(i-5));
			var b=a.Lerp(o,.557f)+d*.091f-Y*.157f;
			Branch(a,b,.092f,.063f,Tint(bark));
			Branch(b,o,.069f,.029f,bark);
			var shade=new Color(cherry?"578946":maple?"b32d25":"487e38")
				.Lerp(new(cherry?"95c84b":maple?"fe9427":"a7ca39"),.046f*i+.421f*Wave(i,4));
			float r=.609f+.081f*Wave(i,1);
			Vector3 size=new(r,maple?r*.626f:cherry?r*.725f:r*.829f,r*.906f);
			Cloud(o,size,shade,leaf,i);
			if (maple) continue;
			if (cherry)
			{
				for (int j=0;j<(far?2:5);j++)
				{
					var outward=d.Rotated(Y,j*Spiral)+Y*(j%3-.886f)*.718f;
					var flower=o+outward.Normalized()*size*1.071f;
					if (!far) Twig(o.Lerp(flower,.691f),flower,.016f,.007f,Herb,Finish.Cherry,3);
					_pose=new(Change.Blossom,flower,Y,.766f);
					Corolla(flower,outward,5,Range(.061f,.09f),.036f,.029f,Tint(CherryBlush,.32f),i,Finish.Cherry);
					if (!far) Gem(flower+outward*.024f,Vector3.One*.019f,Window,Finish.Cherry);
					_pose=default;
				}
			}
			if (cherry) continue;
			for (int j=0;j<3;j++)
			{
				var side=d.Rotated(Y,(j-1)*1.47f);
				var root=o+(side*.882f-Y*.354f)*size;
				var fruit=root-Y*(.128f+.108f*Wave(i+j,3));
				var red=new Color("a41b1a").Lerp(new("ff4028"),Wave(i*3+j));
				var young=new Pose(Change.Ripen,fruit+Y*.092f,Y,.589f);
				if (far)
				{
					_pose=young;
					Gem(fruit,Vector3.One*.156f,red,Finish.Fruit);
				}
				else
				{
					Twig(o.Lerp(root,.68f),root,.019f,.015f,Herb,Finish.Leaves,4);
					Twig(root,fruit,.016f,.01f,Beam,Finish.Trunk,4);
					Blade(root,side*.174f+Y*.051f,.059f,Y,GrassBlade,Finish.Leaves,.03f);
					_pose=young;
					Orb(fruit,new(.115f,.123f,.114f),red,Finish.Fruit,8,4,.044f);
					Gem(fruit+(side+Y)*.084f,Vector3.One*.021f,new Color("ffe2a5"),Finish.Fruit);
				}
				_pose=default;
			}
		}
	}

	private void Fir()
	{
		var bark=new Color("784034");
		Roots(Y*1.42f,.181f,bark);
		Branch(Y*1.404f,Y*4.06f,.15f,.01f,bark);
		var dark=new Color("164838");
		var light=new Color("579451");
		// Nested tiers of drooping branches. The uneven tips flare up on the
		// outside and the undersides are closed so they can be walked under.
		for (int i=0;i<8;i++)
		{
			float r=1.179f-i*.1128f;
			var o=Y*(.913f+i*.41f);
			var apex=o+Y*(.67f+r*.445f);
			int steps=far?16:30;
			Vector3 Tip(int j)
			{
				j=PosMod(j,steps);
				var d=Radial(Tau*j/steps+i*Spiral);
				return o+d*(r*(j%2==0?1.006f:.746f))+Y*(.15f*Wave(j,i)-(j%2==0?.04f:-.094f));
			}
			for (int j=0;j<steps;j++)
			{
				var a=Tip(j);
				var b=Tip(j+1);
				var up=light.Lerp(new("95ba5b"),.32f*Wave(j));
				var tint=Tint(dark.Lerp(up,(i+2)/11f),.11f);
				Polygon(new[]{a,b,o},-Y,tint.Darkened(.257f),Finish.Fir);
				if (far) { Polygon(new[]{a,b,apex},Y,tint,Finish.Fir); continue; }
				var u=a.Lerp(apex,.41f)-Y*.14f;
				var v=b.Lerp(apex,.41f)-Y*.14f;
				Face(u,v,b,a,Y,tint,Finish.Fir);
				Polygon(new[]{u,v,apex},Y,tint.Darkened(.185f),Finish.Fir);
				if (j%2==0) Splay(a,u,tint);
			}
		}
	}

	private void Splay(Vector3 end,Vector3 start,Color tint)
	{
		var d=(end-start).Normalized();
		for (int i=0;i<4;i++)
		{
			var p=start.Lerp(end,i*.28f);
			var dir=d.Rotated(Y,(i%2==0?1:-1)*.706f);
			var colour=tint.Lightened(.07f*i);
			Blade(p,(dir+Y*.65f)*.199f,.068f,Y,colour,Finish.Fir,.04f);
		}
	}

	private void Willow()
	{
		var bark=new Color("746045");
		var bend=new Vector3(-.153f,.909f,.149f);
		var fork=new Vector3(.037f,1.935f,.296f);
		Roots(bend,.188f,bark);
		Branch(bend,fork,.161f,.123f,bark);
		Cloud(fork+Y*1.047f,new(.742f,.59f,.761f),Herb,Finish.Leaves,2);
		for (int i=0;i<8;i++)
		{
			var d=Radial(i*Pi*.25f+.266f);
			var knee=fork+d*.432f+Y*(.659f+Wave(i)*.314f);
			var o=fork+d*(.873f+Wave(i)*.255f)+Y*(.408f+Wave(i,2)*.386f);
			var green=new Color("427f3a").Lerp(new("a7c944"),Wave(i,2)*.5f);
			Branch(bend.Lerp(fork,.665f+i*.036f),knee,.099f,.059f,bark);
			Branch(knee,o,.066f,.024f,bark);
			Cloud(o,new(.616f,.564f,.555f),green,Finish.Leaves,i);
			for (int j=0;j<(far?4:8);j++)
			{
				var dir=d.Rotated(Y,j*Spiral);
				var p=o+dir*.371f;
				float length=1.232f+Wave(i*8+j)*.978f;
				var colour=green.Lerp(SpringLeaf,.153f+.48f*Wave(j,i));
				var end=p-Y*length+dir*.214f;
				if (far)
				{
					Blade(p,end-p,.061f,dir,colour,Finish.Frond,.105f);
					for (int k=0;k<4;k++)
					{
						var midPoint=p.Lerp(end,(k+.571f)*.239f)+dir*.061f;
						Spray(midPoint,dir.Cross(Y)*.131f,Y*(length*.189f),dir,colour,Finish.Frond);
					}
					continue;
				}
				var mid=p.Lerp(end,.323f)+dir*.135f;
				Twig(p,mid,.025f,.016f,green,Finish.Frond,3);
				Twig(mid,end,.016f,.004f,green,Finish.Frond,3);
				for (int k=0;k<11;k++)
				{
					float t=k*.091f;
					var root=t<.323f?p.Lerp(mid,t/.323f):mid.Lerp(end,(t-.323f)/.677f);
					var outward=dir.Rotated(Y,(k%2==0?1:-1)*1.01f);
					Blade(root,outward*.109f-Y*Range(.229f,.348f),.069f,dir,
						Tint(colour,.125f),Finish.Frond,.063f,true);
				}
			}
		}
	}
}
