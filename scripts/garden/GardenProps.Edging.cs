using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

internal partial class GardenProps
{
	private HexCoord? _landing;
	private MultiMeshInstance3D _edgeGhost;
	private readonly Dictionary<(HexCoord,int),float> _sprouting=new();

	private static readonly Vector3[] Outwards=Directions();
	private static Vector3[] Directions()
	{
		var sides=new Vector3[6];
		for (int edge=0;edge<6;edge++)
			sides[edge]=Vector3.Back.Rotated(Vector3.Up,(edge+1)*Pi/3);
		return sides;
	}

	// At an inside corner of a long bed the two inset strips would miss
	// each other. Extend just that end past the original corner. Openings
	// for doors and streams do not count as neighbouring beds.
	private Transform3D Segment(GardenPlan design,HexTile tile,GardenRim rim,int edge)
	{
		const float inset=.078f;
		float half=_board.HexSize*.5f;
		float End(int side) => half + (design.At(HexDirections.GetNeighbor(tile.Coord,side)).Rim==rim ?
			inset : -inset)/Sqrt(3f);
		float lo=End((edge+5)%6), hi=End((edge+1)%6);
		var z=Outwards[edge];
		var x=Vector3.Up.Cross(z);
		var centre=tile.Position+Vector3.Up*Surface+z*(half*Sqrt(3f)-inset)+x*((hi-lo)*.5f);
		return new(new Basis(x*((hi+lo)/1.162f),Vector3.Up,z),centre);
	}

	private void Border(GardenPlan design,HexTile tile,GardenRim rim,int mask,int oldMask,bool animate)
	{
		string name=GardenEdging.Model(rim);
		var field=tile.Coord;
		for (int i=0;i<6;i++)
		{
			var key=(field,i);
			if ((mask&(1<<i))==0)
			{
				_sprouting.Remove(key);
				continue;
			}
			if ((oldMask&(1<<i))==0) _sprouting[key]=animate && !Still ? Clock : 0f;
			Color data=new(Water.Irrigates(field)?1f:0f,_sprouting.GetValueOrDefault(key),0,0);
			_writing.Include(name,Segment(design,tile,rim,i),Coat.Edge,data);
		}
	}

	private void EdgePreview(HexTile tile,GardenPiece brush,GardenPattern pattern,GardenPlan plan)
	{
		if (_edgeGhost!=null) _edgeGhost.Visible=false;
		if (brush.Rim==0 || plan==null || tile==null || tile.Coord.Equals(default)) return;
		var draft=plan.Stamp(tile.Coord,brush,pattern,rimOnly:true);
		if (draft==plan) return;
		if (_edgeGhost==null)
		{
			_edgeGhost=new MultiMeshInstance3D
			{
				Name="Randvorschau", Transparency=.429f,
				CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
				Multimesh=new MultiMesh
				{
					TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,InstanceCount=36
				}
			};
			AddChild(_edgeGhost);
		}
		var model=_edgeGhost.Multimesh;
		bool far=pattern!=GardenPattern.Single;
		model.Mesh=GD.Load<Mesh>(Asset(GardenEdging.Model(brush.Rim),far));
		_edgeGhost.MaterialOverride=_paint[(int)Coat.Edge,far?1:0];
		System.Span<(HexCoord At,GardenPiece Brush)> points=stackalloc (HexCoord,GardenPiece)[6];
		int cells=GardenPlan.Copies(tile.Coord,brush,pattern,points), used=0;
		for (int n=0;n<cells;n++)
		{
			var at=points[n].At;
			if (plan.At(at).Rim==brush.Rim) continue;
			int outline=GardenEdging.Mask(draft,at,_landing);
			for (int i=0;i<6;i++)
				if ((outline&(1<<i))!=0)
					model.SetInstanceTransform(used++,Segment(draft,_board.GetTileView(at),brush.Rim,i));
		}
		model.VisibleInstanceCount=used;
		_edgeGhost.Visible=used>0;
	}
}
