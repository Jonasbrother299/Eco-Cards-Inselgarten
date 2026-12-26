using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	private static readonly Color BerryRed=new("d62028"), PeachGold=new("ffae51");

	private void Currant()
	{
		var bottom=-Y*.054f;
		for (int i=0;i<10;i++)
		{
			var face=Radial(i*Spiral);
			var top=Bed(i,10,.63f)+Y*(1.356f-i*.061f+.191f*Wave(i));
			var green=Jade.Lerp(Herb,.36f+Wave(i)*.592f);
			var head=Stem(bottom,top,.035f,Beam,0,Finish.Trunk);
			Orb(head-Y*.11f,new(.306f,.296f,.283f),green,Finish.Leaves,far?5:7,3,.149f);
			Rosette(head-Y*.02f,.323f,far?3:9,green,Finish.Leaves);
			if (!far)
			{
				for (int k=0;k<8;k++)
				{
					var d=Radial(i+k*Spiral);
					var o=bottom.Lerp(head,.385f+k*.084f);
					for (int l=-1;l<=1;l++)
						Blade(o,d.Rotated(Y,l*.436f)*(.348f-.081f*Abs(l))+Y*Range(-.172f,.089f),
							.112f,Y,Tint(green,.28f),Finish.Leaves,.123f);
				}
			}
			for (int j=-1;j<=1;j++)
			{
				var outward=face.Rotated(Y,j*1.381f);
				var p=head+outward*.169f-Y*.063f;
				var a=p+outward*.125f-Y*(.093f+.065f*Wave(i,j));
				var col=Tint(BerryRed,.179f);
				if (far)
				{
					_pose=new(Change.Ripen,a,Y,.481f);
					Gem(a-Y*.088f,new(.124f,.185f,.124f),col,Finish.Fruit);
					_pose=default;
					continue;
				}
				Twig(head-Y*.08f,p,.031f,.015f,green,Finish.Leaves,3);
				Twig(p,a,.018f,.012f,green,Finish.Leaves,3);
				Twig(a,a-Y*.24f,.009f,.005f,green,Finish.Leaves,3);
				for (int k=0;k<7;k++)
				{
					var r=.069f-k*.0035f;
					var centre=a-Y*(.044f*k)+Radial(k*Spiral+j)*.051f;
					_pose=new(Change.Ripen,centre.Lerp(a-Y*(.044f*k),.68f),Y,.495f);
					Orb(centre,Vector3.One*r,Tint(col,.145f),Finish.Fruit,5,3);
					Gem(centre+Y*r*.662f+Z*r*.58f,Vector3.One*.012f,CherryBlush,Finish.Fruit);
					_pose=default;
				}
			}
		}
	}

	private void Pumpkin()
	{
		// Interleave squash, runners and five-lobed leaves. Broad ridges and
		// shorter stalks give even the tiny island version a recognisable outline.
		for (int i=0;i<4;i++)
		{
			var root=i==0 ? -Z*.144f : Radial(i*Tau/3+.277f)*.652f;
			float r=i==0?.444f:.256f+.028f*Wave(i);
			Color rind=new Color("f9650c").Lerp(PeachGold,.721f*Wave(i));
			var centre=root+Y*(r*.672f);
			_pose=new(Change.Squash,root,Y,.441f);
			Orb(centre,new(r,.827f*r,r),rind,Finish.Crop,far?12:24,far?4:8,.085f);
			var neck=centre+Y*(.633f*r);
			var tip=neck+(Y*.616f+Radial(i*Spiral)*.278f)*r;
			Twig(neck,tip,r*.219f,r*.109f,Green,Finish.Blade);
			Gem(tip,new Vector3(.116f,.047f,.116f)*r,GrassBlade,Finish.Blade);
			if (far) { _pose=default; continue; }
			Blade(tip,(Radial(i*Spiral)*.691f-Y*.265f)*r,.098f,Y,Herb,bow:.086f);
			var p=neck.Lerp(tip,.733f);
			for (int j=0;j<21;j++)
			{
				float t=j*.456f;
				var a=p+new Vector3(.021f,.005f+.028f*Sin(t),.028f*Cos(t));
				Twig(p,a,.012f,.008f,Herb,Finish.Blade,3);
				p=a;
			}
			_pose=default;
		}
		for (int i=0;i<15;i++)
		{
			var d=Radial(i*Spiral);
			var p=d*(.419f+Wave(i)*.295f)+Y*.046f;
			var o=p+Y*(.137f+Wave(i,3)*.131f);
			var tint=Jade.Lerp(GrassBlade,Wave(i,1));
			Twig(Y*.044f,p,.033f,.021f,Herb,Finish.Blade,4);
			Twig(p,o,.018f,.012f,Herb,Finish.Blade,4);
			for (int j=-2;j<=2;j++)
			{
				var ray=d.Rotated(Y,j*.473f)*(.387f-.072f*Abs(j))-Y*.109f;
				Blade(o,ray,.116f,Y,Tint(tint,.088f),Finish.Blade,.12f);
			}
			if (i%4==0)
				Corolla(o+Y*.078f+d*.17f,Y+d,5,.102f,.063f,.157f,PeachGold);
		}
	}

	private void Strawberry()
	{
		for (int i=0;i<11;i++)
		{
			var root=Bed(i,11,.732f);
			var d=Radial(i*Spiral);
			Color green=Herb.Lerp(Jade,Wave(i));
			for (int k=0;k<(far?3:6);k++)
			{
				var ray=Radial(i+k*Spiral);
				var o=root+Y*(.133f+.172f*Wave(i+k,1))+ray*.114f;
				Twig(root-Y*.027f,o,.014f,.009f,Herb,Finish.Blade,3);
				for (int j=-1;j<=1;j++)
				{
					var leaf=ray.Rotated(Y,j*.994f);
					Blade(o,leaf*(.229f-.047f*Abs(j))+Y*Range(-.116f,.135f),
						.103f,Y,Tint(green,.296f),Finish.Blade,.071f);
				}
			}
			for (int j=0;j<3;j++)
			{
				bool bloom=j==2;
				var dir=d.Rotated(Y,j*Spiral);
				var neck=root+dir*.192f+Y*(bloom?.491f:.336f+.124f*Wave(i*3+j));
				var at=neck+dir*.071f-Y*.038f;
				Twig(root,neck,.014f,.008f,green,Finish.Blade,3);
				Twig(neck,at,.01f,.008f,green,Finish.Blade,3);
				if (bloom)
				{
					var face=(Y+dir*.53f).Normalized();
					Corolla(at,face,5,.125f,.065f,.048f,Pearl);
					Gem(at+face*.036f,Vector3.One*.043f,Window,Finish.Flower);
				}
				else
				{
					var berry=at-Y*.078f;
					var red=BerryRed.Lerp(new("ff4a24"),Wave(i,j));
					_pose=new(Change.Ripen,at,Y,.422f);
					if (far) Gem(berry,new(.097f,.136f,.097f),red,Finish.Crop);
					else
					{
						var shift=-Y*.127f;
						Orb(berry+Y*.02f,new(.092f,.079f,.092f),red,Finish.Crop,7,3);
						Twig(berry,berry+shift,.093f,.016f,red,Finish.Crop,7);
						for (int k=0;k<11;k++)
						{
							float t=k/11f;
							var seed=berry+Radial(Spiral*k)*(.091f-.049f*t)+Y*(.03f-.126f*t);
							Gem(seed,new(.009f,.014f,.009f),Cream,Finish.Crop);
						}
						Rosette(at,.116f,5,GrassBlade);
					}
					_pose=default;
				}
			}
		}
	}

	private void Tomato()
	{
		var reed=new Color("d88b43");
		for (int i=0;i<3;i++)
		{
			var d=Radial(i*Tau/3+.51f);
			var root=d*.536f;
			var tip=d*(-.104f)+Y*1.796f;
			Rod(root-Y*.05f,tip,.037f,reed,Finish.Oak,far?4:7);
			var stem=tip.Lerp(root,.156f)+d*.233f;
			Twig(root,stem,.038f,.025f,Herb,Finish.Blade);
			for (int k=0;k<5;k++)
			{
				var dir=d.Rotated(Y,(k%2==0?1:-1)*.86f);
				var node=root.Lerp(stem,.212f+k*.177f);
				var edge=node+dir*.331f+Y*.12f;
				var green=Herb.Lerp(GrassBlade,Wave(i,k));
				Twig(node,edge,.021f,.014f,green,Finish.Blade,3);
				for (int j=0;j<(far?3:8);j++)
				{
					var over=dir.Rotated(Y,(j%2==0?1:-1)*.932f);
					Blade(node.Lerp(edge,far?j*.477f:j*.138f),over*.267f-Y*Range(.022f,.183f),
						.081f,Y,Tint(green,.164f),bow:.116f);
				}
				if (k==4)
				{
					Corolla(edge,dir+Y,6,.099f,.034f,.036f,new("ffcf45"));
					continue;
				}
				var join=edge+Y*.018f;
				for (int j=0;j<3;j++)
				{
					var side=dir.Rotated(Y,j*Spiral+i);
					var fruit=join+side*.095f-Y*(.136f+j*.094f);
					var red=BerryRed.Lerp(new("ff741c"),Wave(i+j,k));
					var r=.116f-.009f*k;
					if (!far) Twig(join,fruit,.013f,.009f,Herb,Finish.Blade,3);
					_pose=new(Change.Ripen,fruit+Y*(r*.644f),Y,.523f);
					if (far) Gem(fruit,Vector3.One*r*1.25f,red,Finish.Crop);
					else
					{
						Orb(fruit,new(r,r*.976f,r),red,Finish.Crop,8,4,.075f);
						Rosette(fruit+Y*r*.894f,r*.85f,5,Green);
					}
					_pose=default;
				}
			}
		}
		for (int j=0;j<3;j++)
			Rod(Y*(1.475f+.032f*j),Y*(1.51f+.032f*j),.132f,Tint(Beam),Finish.Twine,far?5:11);
	}
}
