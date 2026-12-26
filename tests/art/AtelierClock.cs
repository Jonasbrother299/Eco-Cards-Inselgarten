using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// A square belfry with a folded copper spire. The four faces have
	// independent local axes but use the same pair of shader angles.
	private void ClockTower()
	{
		var slate=new Color("40536b");
		var sandstone=new Color("cf9868");
		Block(Y*.168f,new(1.307f,.409f,1.307f),BlueStone,Finish.Stone);
		Block(Y*1.163f,new(1.103f,1.718f,1.103f),Shell,Finish.Plaster);
		Block(Y*.391f,new(1.235f,.096f,1.235f),Travertine,Finish.Plaster);
		Block(Y*1.926f,new(1.367f,.119f,1.367f),Chestnut);
		Block(Y*2.013f,new(1.54f,.145f,1.54f),Honey);
		Block(Y*2.593f,new(1.369f,1.075f,1.369f),Limewash,Finish.Plaster);
		Block(Y*3.129f,new(1.535f,.121f,1.535f),Beam);
		Block(Y*3.215f,new(1.685f,.078f,1.685f),Honey);
		Block(Y*4.011f,new(1.579f,.116f,1.579f),Deep);
		Block(Y*4.092f,new(1.654f,.077f,1.654f),Verdigris,Finish.Tile);
		TowerDoor(Z*.6f+Y*.172f,1);
		foreach (int sx in new[]{-1,1})
		foreach (int sz in new[]{-1,1})
		{
			var corner=X*sx+Z*sz;
			Block(corner*.534f+Y*1.147f,new(.119f,1.578f,.119f),sandstone,Finish.Stone);
			Block(corner*.672f+Y*2.573f,new(.119f,1.112f,.119f),Chestnut);
			Block(corner*.584f+Y*3.609f,new(.134f,.764f,.134f),Beam);
			if (far) continue;
			Block(corner*.585f+Y*3.901f,new(.221f,.148f,.221f),OakGold);
			Block(corner*.585f+Y*3.292f,new(.201f,.112f,.201f),OakGold);
			Rail(corner*.584f+Y*3.674f,corner*.584f+Y*3.961f-X*sx*.271f,.066f,.094f,Honey);
			Rail(corner*.584f+Y*3.674f,corner*.584f+Y*3.961f-Z*sz*.271f,.066f,.094f,Honey,X);
			Rail(corner*.517f+Y*1.603f,corner*.652f+Y*1.912f,.117f,.116f,Chestnut);
			for (int k=0;k<6;k++)
			{
				Vector3 center=corner*.508f+Y*(.514f+.241f*k);
				Block(center,new(.219f,.117f,.219f),Tint(Travertine),Finish.Plaster);
			}
			Gem(corner*.702f+Y*3.154f,new(.063f,.078f,.063f),Brass,Finish.Brass);
		}
		for (int face=0;face<4;face++)
		{
			Vector3 d=Z.Rotated(Y,face*Pi*.5f);
			Vector3 side=Y.Cross(d);
			if (!far)
			{
				var foot=d*.561f+Y*1.37f;
				if (face!=0)
				{
					Box(foot,side*.102f,Y*.266f,d*.036f,slate,Finish.Iron);
					Box(foot+d*.042f,side*.062f,Y*.222f,d*.02f,Window,Finish.Glass);
					Box(foot+d*.073f,side*.087f,Y*.019f,d*.015f,Deep);
					Box(foot+d*.038f-Y*.263f,side*.15f,Y*.043f,d*.071f,ShadowStone,Finish.Stone);
				}
				else
				{
					Port(Y*1.581f+d*.562f,d,.158f);
					Ivy(X*.513f+Z*.539f+Y*.282f,X*.474f+Z*.587f+Y*1.282f,.129f,12);
				}
				for (int k=-1;k<=1;k+=2)
				{
					var start=Y*2.162f+d*.704f+side*(k*.56f);
					Rail(start,start+Y*.828f,.053f,.056f,Honey,d);
					for (int n=0;n<2;n++)
					{
						var p=start+Y*(n*.827f);
						Box(p+d*.037f,(side+Y)*.051f,(side-Y)*.051f,d*.033f,Verdigris,Finish.Tile);
					}
				}
			}
			Dial(face,d,side);
			var top=d*.722f+Y*4.059f;
			Box(top,side*.789f,Y*.049f,d*.11f,Copper,Finish.Brass);
		}

		// The bell itself and its lip rotate about the axle, while the
		// support stays fixed. The same pivot is visible from every side.
		Rod(Y*3.856f-X*.641f,Y*3.856f+X*.641f,.068f,Iron,Finish.Iron,far?5:12);
		BellCasting();
		RoofCap(Vector3.Zero,4.178f,4.89f,1.064f,Verdigris);
		if (!far)
		{
			Rod(Y*4.972f,Y*5.148f,.019f,Brass,Finish.Brass,7);
			Gem(Y*5.143f,new(.063f,.086f,.063f),Brass,Finish.Brass);
		}
	}

	private void BellCasting()
	{
		const Finish paint=Finish.Bell;
		var o=Vector3.Zero;
		Course(o,3.368f,.354f,3.433f,.331f,Brass,paint);
		Course(o,3.433f,.331f,3.529f,.235f,new("ba7134"),paint);
		Course(o,3.529f,.235f,3.733f,.172f,Brass,paint);
		Course(o,3.733f,.172f,3.791f,.104f,Honey,paint);
		Rod(Y*3.766f,Y*3.875f,.108f,Deep,paint,far?5:10);
		if (far) return;
		Course(o,3.372f,.341f,3.692f,.119f,Deep,paint);
		Course(o,3.484f,.287f,3.516f,.27f,Trim,paint);
		Rod(Y*3.311f,Y*3.725f,.038f,Iron,paint,7);
		Orb(Y*3.32f,new(.065f,.071f,.065f),Honey,paint,8,4);
	}

	private void Dial(int face,Vector3 d,Vector3 side)
	{
		var o=Y*2.593f+d*.721f;
		Rod(o-d*.041f,o+d*.034f,.512f,Spruce,Finish.Oak,far?12:32);
		if (!far)
			Rod(o+d*.031f,o+d*.051f,.473f,Brass,Finish.Brass,30);
		void Disk(Vector3 center,float radius,Color tint,Finish finish,int count)
		{
			var v=new Vector3[count];
			for (int i=0;i<count;i++) v[i]=center+(Y*Cos(i*Tau/count)+side*Sin(i*Tau/count))*radius;
			Polygon(v,d,tint,finish);
		}
		_part=-1;
		Disk(o+d*.055f,.433f,Shell,Finish.Glass,far?12:32);
		_part=0;
		for (int i=0;i<12;i++)
		{
			if (far && i%3!=0) continue;
			float a=Tau*i/12;
			var n=side*Sin(a)+Y*Cos(a);
			var right=n.Cross(d);
			var p=o+d*.062f+n*.366f;
			var height=n*(i%3==0?.057f:.032f);
			var width=right*(i%3==0?.021f:.013f);
			Face(p-height-width,p-height+width,p+height+width,p+height-width,d,Deep,Finish.Oak);
		}
		// UV2.y marks the front, right, back and left clock faces.
		_part=face;
		foreach (bool minute in new[]{true,false})
		{
			var origin=o+d*(minute?.102f:.079f);
			var hand=minute?Finish.Minute:Finish.Hour;
			var body=minute?SlateBlue:Deep;
			float reach=minute?.354f:.244f;
			float width=minute?.015f:.025f;
			Box(origin+Y*(reach*.5f-.035f),side*width,Y*(reach*.5f+.041f),d*.009f,body,hand);
			if (far) continue;
			var p=origin+Y*(reach*.778f);
			Box(p,(side+Y)*width*1.29f,(Y-side)*width*1.29f,d*.012f,body,hand);
		}
		_part=0;
		Disk(o+d*.121f,.044f,Copper,Finish.Brass,far?6:14);
	}
}
