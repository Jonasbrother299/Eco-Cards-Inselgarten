using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private static readonly Color Lake=new("2093a2"), Rapids=new("72e5e9"),
		Foam=new("d6ffff"), Reed=new("6a983a"), Clay=new("897157");

	// Each sector of a pond is a fan from the centre. It can reach the
	// next hex without pulling the opposite bank out of shape. Both LODs
	// include all six corners, so adjacent pieces always meet exactly.
	private void PondSurface(float radius)
	{
		int step=far?2:1;
		void Vertex(int slot,Vector3 position,Vector3 normal)
		{
			_surface.SetNormal(normal);
			_surface.SetColor(Lake);
			_surface.SetUV(new(position.X,position.Z));
			_surface.SetUV2(new((int)Finish.Pool+1,8+slot));
			_surface.AddVertex(position);
		}
		Vector3 top=Y*.066f;
		for (int i=0;i<24;i+=step)
		{
			int j=(i+step)%24;
			Vector3 a=Z.Rotated(Y,i*Pi/12)*radius, b=Z.Rotated(Y,j*Pi/12)*radius;
			Vertex(24,top,Y);
			Vertex(j,b+top,Y);
			Vertex(i,a+top,Y);
			Vector3 face=(a+b).Normalized();
			Vertex(i,a-Y*.045f,face);
			Vertex(j,b+top,face);
			Vertex(j,b-Y*.045f,face);
			Vertex(i,a-Y*.045f,face);
			Vertex(i,a+top,face);
			Vertex(j,b+top,face);
		}
	}

	private void Basin(float radius,bool permanent,bool covered=false)
	{
		Finish surface=permanent ? Finish.Pool : Finish.Current;
		int n=far?12:30;
		bool pond=radius>.8f;
		if (pond) PondSurface(radius);
		else Rod(-Y*.045f,Y*.066f,radius,Lake,surface,n);
		// 6 sets of bank stones. An outlet masks only the stones in the
		// opening. Use the same angular slots as the axial grid at both LODs.
		bool small=radius<.6f;
		for (int edge=0;edge<6;edge++)
		{
			float step=Pi/3;
			float a=edge*step;
			int per=small?2:4;
			for (int i=0;i<per;i++)
			{
				float arc=i*step/per;
				Vector3 d=Z.Rotated(Y,a+arc);
				float w=radius*step/per*.672f;
				float height=covered ? .076f : .091f+.093f*Wave(edge*per+i);
				Vector3 o=d*radius+Y*(height*.413f);
				Color c=Slate.Lerp(Limestone,.107f+.849f*Wave(edge,i));
				_part = pond ? 8+edge*4+i : i==per/2 ? 0 : 1+(i>per/2 ? (edge+1)%6 : edge);
				if (far) Gem(o,new(w,height*.779f,w),c,Finish.Stone);
				else
				{
					Orb(o,new(w*.948f,height*.779f,w),c,Finish.Stone,7,3,.091f);
					if (!covered && i!=0 && (i+edge)%2==0)
					{
						var p=d*(radius+.057f)+Y*height;
						Orb(p,new(.102f,.06f,.091f),Herb,Finish.Leaf,6,3,.107f);
						Rosette(p,.165f,5,GrassBlade,Finish.Leaf);
					}
				}
			}
		}
		_part=0;
	}

	private void Rill(bool link)
	{
		if (!link)
		{
			Basin(.358f,false);
			foreach (int i in new[]{1,3,5})
			{
				var d=Radial(i*Pi/3);
				Rosette(d*.463f,.261f,far?4:8,Reed,Finish.Leaf);
			}
			return;
		}
		// Place a short current between the banks, stretching only along Z.
		_part=-1;
		Block(new(0,.026f,.5f),new(.415f,.099f,1f),Lake,Finish.Current);
		_part=0;
		for (int side=-1;side<=1;side+=2)
		{
			int count=far?6:9;
			for (int j=0;j<count;j++)
			{
				var centre=new Vector3(side*(.226f+.036f*Wave(j,side)),.067f,(j+.51f)/count);
				var c=Slate.Lerp(Limestone,Wave(j,side));
				if (far) Gem(centre,new(.089f,.108f,.136f),c,Finish.Stone);
				else
				{
					Orb(centre,new(.093f,.092f,.086f),c,Finish.Stone,7,3,.076f);
					if (j%3==0)
						Rosette(centre+X*side*.101f,.154f,6,Herb,Finish.Leaf);
				}
			}
		}
	}

	private void Pond()
	{
		Basin(.838f,true);
		for (int i=0;i<7;i++)
		{
			var d=Radial(i*Spiral);
			Pad(d*(.42f+.16f*Wave(i))+Y*.082f,.155f-.048f*Wave(i),i);
		}
		MarshPlants(4,.437f);
	}

	private void Pad(Vector3 o,float r,float twist)
	{
		var tint=Jade.Lerp(GrassBlade,Wave((int)twist));
		int n=far?8:16;
		for (int i=0;i<n;i++)
		{
			// A radial cut and a lifted rim on every lily pad.
			float a=twist+i*(Tau-.508f)/n;
			float b=twist+(i+1)*(Tau-.508f)/n;
			var p=o+(Radial(a)+Y*(.063f+.082f*Wave(i)))*r;
			var q=o+(Radial(b)+Y*(.063f+.082f*Wave(i+1)))*r;
			Polygon(new[]{o,p,q},Y,Tint(tint,.083f),Finish.Float);
			if (!far && i%3==0)
				Twig(o+Y*.006f,p+Y*.006f,.009f,.004f,tint.Lightened(.236f),Finish.Float,3);
		}
	}

	private void LilyPond()
	{
		Basin(.838f,true);
		for (int i=0;i<10;i++)
		{
			var p=Bed(i,10,.669f)+Y*(.089f+.017f*Wave(i));
			float r=.176f+.098f*Wave(i,3);
			Pad(p,r,i);
			if (i%2!=0) continue;
			var tint=i==0?CherryBlush:i%4==0?Petals:Pearl;
			var head=p+Y*.093f;
			var axis=Y+Radial(i)*.146f;
			Twig(p,head,.016f,.011f,Green,Finish.Float,4);
			Corolla(head,axis,10,r*.923f,r*.251f,r*.315f,tint,i,Finish.WaterPetal);
			Corolla(head,axis,8,r*.644f,r*.206f,r*.711f,tint.Lightened(.16f),i+.19f,Finish.WaterPetal);
			if (!far) Corolla(head,axis,6,r*.316f,r*.153f,r*.806f,tint,i,Finish.WaterPetal);
			Orb(head+axis*.073f,new(.064f,.068f,.067f),Window,Finish.Float,far?4:9,far?3:4);
		}
	}

	private void MarshPlants(int count,float size)
	{
		for (int i=0;i<count;i++)
		{
			var root=Bed(i,count,.5f)*new Vector3(1,.01f,.399f)-Z*.449f;
			root+=X*Sin(i*1.9f)*.152f;
			var d=Radial(i*Spiral);
			float r=size*(.853f+Wave(i,2)*.319f);
			var top=root+(Y+d*.144f)*r;
			var colour=Herb.Lerp(SpringLeaf,Wave(i,1));
			Twig(root,top,.016f,.011f,colour,Finish.Blade,far?3:6);
			for (int j=0;j<(far?3:8);j++)
			{
				var dir=Radial(i+j*Spiral);
				Blade(root+Y*.028f,(dir*Range(.146f,.318f)+Y*Range(.361f,.838f))*r,
					.041f,dir,Tint(colour,.135f),Finish.Blade,.121f);
			}
			if (i%2==0 || size<.721f) continue;
			var head=top-Y*.121f;
			Orb(head,new(.054f,.155f,.054f),Chestnut,Finish.Blade,far?5:9,far?3:6,
				axis:top-root);
			Twig(top,top+Y*.128f,.01f,.006f,Hazel,Finish.Blade,3);
		}
	}

	private void ReedBed()
	{
		Basin(.838f,true);
		MarshPlants(19,1.26f);
		for (int i=0;i<5;i++)
			Pad(Bed(i,5,.443f)+Y*.09f+Z*.261f,.115f+.066f*Wave(i),i);
	}
}
