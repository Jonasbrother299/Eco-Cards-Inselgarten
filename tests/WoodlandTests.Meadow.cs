using Godot;
using System;
using System.Linq;

public partial class WoodlandTests
{
	private void CheckInstances()
	{
		using var box=new BoxMesh();
		using var mesh=new MultiMesh
		{
			TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseCustomData=true,Mesh=box
		};
		var node=new MultiMeshInstance3D { Multimesh=mesh };
		try
		{
			var group=new InstanceBatch(node);
			int Fill(int count,int shifted=-1,int supplied=-1)
			{
				group.Begin();
				for (int i=0;i<count;i++)
				{
					var transform=new Transform3D(Basis.Identity,new Vector3(i,.103f,i==shifted ? 2 : 0));
					var data=new Color(i==supplied?1:-1,.078f,1.1f,63*64+62.087f);
					group.Include(transform,data);
				}
				int written=group.Submit();
				Check(mesh.VisibleInstanceCount==count && node.Visible==(count>0),"Nur aktive Gartenstücke anzeigen");
				return written;
			}

			Check(Fill(7)==7 && Fill(7)==0,"Bei gleicher Gruppe keine zweite Übertragung");
			Check(Fill(7,4)==1 && Fill(7,4,6)==1,"Nur eine versetzte Pflanze oder ein neues Wasserrad schreiben");
			Check(Fill(7)==2 && Fill(3)==0,"Unveränderte Einträge bleiben bei kleinerer Gruppe bestehen");
			Check(Fill(45)==45 && Fill(45)==0,"Pufferwachstum schickt alle Instanzen genau einmal");
			Check(Fill(0)==0 && Fill(0)==0 && Fill(1)==1,"Leere Gruppe verschwindet und kehrt zurück");

			// A single crossing in a large bed must not shift all subsequent
			// transforms. Refill the hole with the last piece of that batch.
			using var closeMesh=new MultiMesh
			{
				TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseCustomData=true,Mesh=box
			};
			var detail=new MultiMeshInstance3D { Multimesh=closeMesh };
			try
			{
				var far=new DetailBatch(group);
				var near=new DetailBatch(new(detail));
				var rows=new DetailBatch.Part[152];
				for (int i=0;i<rows.Length;i++)
				{
					rows[i]=new(new(Basis.Identity,new Vector3(i,.103f,5)),new(i,0,0));
					far.Add(rows[i]);
				}
				Check(far.Submit()==rows.Length && far.Submit()==0,"Alle fernen Abschnitte einmal übertragen");
				near.Add(rows[0]);
				Check(far.Submit()==1 && near.Submit()==1 && mesh.VisibleInstanceCount==151 &&
					closeMesh.VisibleInstanceCount==1,"Das nähere Beet braucht höchstens zwei Änderungen");
				near.Add(rows[^1]);
				near.Add(rows[^1]);
				Check(far.Submit()==1 && near.Submit()==1 && mesh.VisibleInstanceCount==150 &&
					closeMesh.VisibleInstanceCount==2,"Auch das ans Ende gerückte Stück bleibt eindeutig");
				far.Add(rows[0]);
				far.Add(rows[^1]);
				Check(near.Submit()==0 && !detail.Visible && far.Submit()==2 && mesh.VisibleInstanceCount==152,
					"Zwei Rückkehrer, keine leere Gruppe zeichnen");
				rows[2].Detach();
				rows[2].Detach();
				Check(far.Submit()==1 && mesh.VisibleInstanceCount==151,"Ein einzelnes Randstück aus der Gruppe nehmen");
				far.Add(rows[2]);
				Check(far.Submit()==1 && mesh.VisibleInstanceCount==152,"Dasselbe Stück wieder einhängen");
				far.Clear();
				Check(far.Submit()==0 && !node.Visible,"Keine Reststücke beim Leeren des Entwurfs");
				far.Add(rows[1]);
				Check(far.Submit()==1 && node.Visible && mesh.VisibleInstanceCount==1,
					"Nach einem Entwurfswechsel wieder genau ein Stück");
			}
			finally { detail.Free(); }
		}
		finally { node.Free(); }
	}

	private void CheckNightLights()
	{
		var positions=new System.Collections.Generic.List<Vector3>();
		for (int i=0;i<60;i++) positions.Add(new(i,1,1));
		var lights=new GardenLights(5);
		lights.Focus(positions,new(2,2,1),true);
		float At(int x)
		{
			for (int i=0;i<lights.Count;i++)
				if (lights[i].At==positions[x]) return lights[i].Amount;
			return 0;
		}
		Check(lights.Count==5 && At(0)==1 && At(4)==1 && At(5)==0 && !lights.Fading,
			"Die fünf nächsten Laternen beleuchten den Boden");
		lights.Focus(positions,new(3,2,1),false);
		Check(At(0)==1 && lights.Fading,"Kein Sprung beim Wechsel zur nächsten Laterne");
		lights.Step(.087f);
		Check(At(0) is >0 and <1 && At(5)==0 && At(2)==1 && At(4)==1,
			"Gemeinsame Lampen bleiben hell, die hinterste blendet aus");
		lights.Focus(positions,new(2,2,1),false);
		lights.Step(.24f);
		Check(!lights.Fading && At(0)==1 && At(5)==0,"Nach einer Umkehr geht kein Schein verloren");
		lights.Focus(positions,new(3,2,1),false);
		lights.Step(.23f);
		Check(At(0)==0 && At(5) is >0 and <1 && At(4)==1,"Die neue Lichtquelle blendet ein");
		lights.Step(.35f);
		Check(!lights.Fading && At(5)==1,"Auch bei einem langen Bild endet der Übergang vollständig");
		for (int i=0;i<60;i++)
		{
			var eye=new Vector3(i,3,7);
			lights.Focus(positions,eye,false);
			lights.Step(.07f);
			lights.Focus(positions,eye,false);
			lights.Step(.5f);
			var reference=positions.OrderBy(p=>eye.DistanceSquaredTo(p)).Take(5);
			Check(!lights.Fading && lights.Count==5 && reference.All(p=>At((int)p.X)==1),
				"Beleuchtung folgt der Kamera bei Position "+i);
		}
		lights.Focus(positions,new(7,3,2),true);
		Check(At(7)==1 && At(57)==0 && !lights.Fading,"Bei einem Kameraschnitt ist der neue Blick sofort hell");
		lights.Focus(new(){positions[4]},Vector3.Zero,true);
		Check(lights.Count==1 && At(4)==1 && At(8)==0,"Freie Plätze nach dem Entfernen von Laternen");
		lights.Focus(new(),Vector3.Zero,true);
		Check(lights.Count==0 && !lights.Fading,"Keine Lampen in einem leeren Garten");
	}

	private void CheckMeadowFade()
	{
		var fade=new MeadowFade(3);
		fade.Set(0,true);
		fade.Set(2,true);
		Check(fade.Flush()==MeadowUpdate.Steady && !fade.Active,"Die erste Grasfläche erscheint ohne Übergang");
		Check(fade.Flush()==MeadowUpdate.Unchanged,"Ein freies Feld wird kein zweites Mal übertragen");
		fade.Set(0,false);
		fade.Set(1,true);
		Check(fade.Flush()==MeadowUpdate.Animate && fade.Active && fade.Start[0]==1 && fade.Start[1]==0,
			"Zwei Halme auf einem Feld mit gegensätzlichen Zielen");
		fade.Progress=.37f;
		fade.Set(0,false);
		Check(fade.Flush()==MeadowUpdate.Unchanged && fade.Progress==.37f,
			"Eine unveränderte Freifläche startet den Übergang nicht neu");
		fade.Set(0,true);
		fade.Set(1,false);
		Check(fade.Flush()==MeadowUpdate.Animate && fade.Progress==0 &&
			fade.Start[0]==.63f && fade.Start[1]==.37f && fade.Start[2]==1,
			"Beim schnellen Rückgängigmachen vom sichtbaren Zwischenstand weiterwachsen");
		fade.Set(1,true);
		Check(fade.Flush(true)==MeadowUpdate.Steady && fade.Goal.All(x=>x==1) && !fade.Active,
			"Im Ruhemodus den neuen Grundriss auf einmal übernehmen");
		fade.Set(2,false);
		Check(fade.Flush()==MeadowUpdate.Animate && fade.Start[2]==1,"Nach der Pause wieder bei voller Höhe beginnen");
		fade.Set(2,true);
		Check(fade.Flush()==MeadowUpdate.Steady && !fade.Active,"Sofortige Korrektur ohne leeren Übergang");

		var uniform=new MeadowNeighbours();
		var mixed=new MeadowNeighbours();
		mixed.AddPair(new(1,1,1,1),new(.5f,.5f,.9f,.9f));
		var coast=new Vector2(1,0);
		var wind=new Vector2(-.008f,.009f);
		var entries=new float[MeadowBuffer.Stride];
		foreach (float p in new[] {0f,.15f,.5f,.96f,1f})
		{
			var a=uniform.Mask(Vector4.Zero,coast,p);
			var b=mixed.Mask(Vector4.Zero,coast,p);
			Check(a.W>0f && b.W<=0f && a.Z==1 && b.Z==0 && Mathf.IsEqualApprox(a.W-1,p) && -b.W==p &&
				a.X==1 && b.X==1,"Grasübergang und Schattenmaske teilen sich die vierte Komponente");
			MeadowBuffer.Write(entries,0,Transform3D.Identity,wind,p,0);
			Check(entries[12]==p && entries[15]==0 && entries[13]==wind.X && entries[14]==wind.Y,
				"Ursprung, Ziel und Biegung bleiben in derselben Grashalmgruppe");
		}
	}

	private void CheckBankGrass()
	{
		foreach (int total in new[]{3,12,16,17,326,1142,1987,3837,4096})
		{
			var order=BankMeadow.Sequence(total);
			Check(order.Order().SequenceEqual(Enumerable.Range(0,total)) &&
				BankMeadow.Sequence(total).SequenceEqual(order),"Die Uferwiese enthält jeden alten Halm genau einmal");
			// Test every full run of plants, including the end of the buffer.
			var sparse=order.Take((total+3)/4).ToHashSet();
			bool gaps=false;
			for (int first=0;first+16<=total;first+=16)
				gaps|=!Enumerable.Range(first,16).Any(sparse.Contains);
			Check(!gaps,"Auch ein Viertel der Uferwiese bedeckt alle Abschnitte");
		}
		foreach (var economy in new[]{true,false})
		foreach (var fov in new[]{8f,37f,63f,82f})
		foreach (var h in new[]{540f,800f,1080f,1360f})
		{
			var mask=BankMeadow.Range(fov,h,economy);
			const int total=2149;
			int prior=total;
			bool valid=true;
			for (int i=0;i<512;i++)
			{
				float d=i*.25f;
				int shown=BankMeadow.Prefix(total,d*d,mask);
				// The first hidden rank must have no height even at
				// the closest point on the edge of this sector.
				float rank=(shown+.5f)/total;
				float lost=mask.Z*Mathf.SmoothStep(0,1,d*d*mask.X+mask.Y);
				valid&=shown<=prior && shown>total*.25f && (shown==total || 1.14f-lost<=rank);
				if (d<4.2f) valid&=shown==total;
				prior=shown;
			}
			Check(valid,"Entfernung blendet nur vollständig abgesenkte Grasbüschel aus");
		}
	}

	private void CheckWaterline()
	{
		// In the first face the crossing runs from x=-1 to x=1 at z=0.
		// The second touches the plane at its tip. The third is submerged.
		var field=new Waterline(new(2,-.25f,-4),29f);
		var cut=new Vector3[] { new(-2,-1,0),new(2,-1,0),new(0,1,0),
			new(2,1,-1),new(3,0,-1),new(4,1,-1),
			new(-1,-1,-1),new(1,-1,1),new(0,-.01f,4) };
		var pose=new Transform3D(new Basis(Vector3.Up,.948f),new Vector3(3,-.25f,-6));
		field.Trace(cut,pose);
		var pixels=field.Pixels;
		float Read(float x,float z)
		{
			var at=pose*new Vector3(x,0,z);
			int index(float a,float basePoint)=>(int)(((a-basePoint)*field.Space.Z+.5f)*Waterline.Side);
			return pixels[index(at.X,2)+index(at.Z,-4)*Waterline.Side]*(field.Space.W/255f);
		}
		float worst=0;
		for (int x=-20;x<=20;x++)
		for (int y=-12;y<=12;y++)
		{
			float u=x*.107f, v=y*.083f;
			float want=new Vector2(Mathf.Max(0,Mathf.Abs(u)-1),v).Length();
			worst=Mathf.Max(worst,Mathf.Abs(Read(u,v)-Mathf.Min(want,field.Space.W)));
		}
		Check(worst<.055f,"Abstand zum gedrehten Stein, Abweichung "+worst);
		Check(Read(0,2.4f)>.74f,"Keine Wellen über Steinen am Flussgrund");
		var once=(byte[])pixels.Clone();
		field.Trace(cut,pose);
		Check(once.SequenceEqual(pixels),"Wellen überlappen ohne hellere Naht");
		field.Trace(cut,pose.Translated(Vector3.Right*482));
		Check(once.SequenceEqual(pixels),"Kein Überlauf am Rand der Uferkarte");
		field.Trace(cut,pose.Translated(pose.Basis.Z*1.377f));
		Check(Read(0,1.377f)<.053f && Read(0,.6885f)>.58f,"Wellen treffen, die Wasserlinie bleibt getrennt");
	}

	private void CheckMeadow()
	{
		CheckWaterline();
		CheckMeadowFade();
		CheckBankGrass();
		CheckInstances();
		CheckNightLights();
		// 16 sprays, each made of three crossed quads. Never lose a whole
		// leaf cluster when switching distance, even at the farthest level.
		var source=new int[16*18];
		for (int i=0;i<source.Length;i++) source[i]=i;
		foreach (int planes in new[] {1,2})
		{
			var level=CanopyCards.Select(source,planes);
			Check(level.Length==16*6*planes,"Blattzahl pro Zweig in der Ferne");
			for (int i=0;i<level.Length;i++)
				Check(level[i]/18==i/(6*planes) && level[i]%6==i%6,
					"Blattpaar aus derselben Gruppe, alle Dreiecke ganz");
		}
		foreach (var point in new[]{new Vector2(-1,0),new Vector2(17,31),new Vector2(-54,-47)})
		{
			var phase=RiverPhases.Motion(point);
			var angles=RiverPhases.Random(point)*Mathf.Tau;
			foreach (float time in new[]{0f,1.37f,15.77f})
			{
				Vector2 actual=new(phase.X*Mathf.Cos(time)+phase.Z*Mathf.Sin(time),
					phase.Y*Mathf.Cos(time)+phase.W*Mathf.Sin(time));
				Check(actual.DistanceTo(new Vector2(Mathf.Sin(angles.X+time),Mathf.Sin(angles.Y+time)))<.001f,
					"Bewegte Wasserlinie auch bei negativen Weltkoordinaten");
			}
		}
		var plot=new Vector4(.89f,.78f,.42f,2);
		var dry=new Vector4(.42f,1,0,0);
		var size=new Vector4(.89f,.78f,0,0);
		var coast=new Vector2(0,1);
		var neighbours=new MeadowNeighbours();
		neighbours.AddPair(dry,size);
		Check(neighbours.Mask(plot,coast)==new Vector4(0,1,1,1),
			"Gleiches Gras überspringt beide Mischungen, Wasser zählt nicht als Nachbar");
		Check(neighbours.Mask(plot with { Z=.37f },coast)==new Vector4(0,1,0,1),
			"Beim Trocknen des eigenen Feldes nur die Farbgrenze mischen");
		neighbours.AddPair(dry with { W=1 },size with { Z=.89f, W=.78f });
		Check(neighbours.Mask(plot,coast)==new Vector4(0,1,0,1),"Grüne Nachbarkante behalten");
		neighbours.AddPair(dry,size with { Y=.64f });
		Check(neighbours.Mask(plot,Vector2.Zero)==Vector4.Zero,"Gemischte Beete behalten beide Verläufe");
		var t=new Transform3D(new Basis(Vector3.Up,.825f).Scaled(new(1.46f,1.119f,1.46f)),new(-4,.112f,3.2f));
		var bend=MeadowBuffer.Curve(t.Origin);
		Check(bend.Length()>=.00399f && bend.Length()<=.01401f && bend==MeadowBuffer.Curve(t.Origin),
			"Natürliche, beim Aus- und Einblenden stabile Krümmung");
		float[] data=new float[32];
		MeadowBuffer.Write(data,1,t,bend,.26f);
		Vector3 Read(int k) => new(data[16+k],data[20+k],data[24+k]);
		Check(new Transform3D(new Basis(Read(0),Read(1),Read(2)),Read(3))==t && data[15]==0f,
			"Position und Orientierung im gepackten Instanzpuffer");
		var color=MeadowBuffer.Ink(bend,.26f);
		Check(data[28]==.26f && color==new Color(data[28],data[29],data[30],data[31]) &&
			new Vector2(data[29],data[30]).IsEqualApprox(bend),
			"Die Windform übersteht Freischneiden und Wiederaufwachsen");
	}
}
