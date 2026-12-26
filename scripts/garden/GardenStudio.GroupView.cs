using Godot;
using static ForestUI;

// An alternate sheet on the existing map. The original toolbar, project pin
// and paintbrush are restored when the sheet is closed.
internal partial class GardenStudio
{
	private Control _groups;
	private Panel _groupHead,_groupLeft,_groupRight,_groupFoot;
	private Label _groupStep,_groupCount,_groupInfo,_groupSaveState,_groupTarget;
	private GardenGroupCard _heldCard;
	private Button _groupSmall,_groupLarge,_groupTake,_groupSet,_turnGroup,_flipGroup,_overwrite;
	private Button _groupUndo,_groupRedo;
	private readonly GardenGroupCard[] _remembered=new GardenGroupCard[3];
	private readonly Label[] _slotText=new Label[3];
	private readonly Button[] _takeStored=new Button[3],_writeStored=new Button[3],_clearStored=new Button[3];

	private GardenGroupCard GroupCard(Control parent,int x,int y,int side) =>
		Add(parent,new GardenGroupCard
		{
			MouseFilter=Control.MouseFilterEnum.Ignore,Art=_art,
			TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps
		},x,y,side,side);

	private void BuildGroups()
	{
		_groups=new Control { Name="GardenGroups",MouseFilter=Control.MouseFilterEnum.Ignore };
		_palette.AddChild(_groups);
		_groups.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		_groupHead=Panel(_groups,0,0,1440,91,Ink,22,2);
		Text(_groupHead,"Baugruppen",23,4,266,52,36,Paper).AddThemeFontOverride("font",Display);
		_groupSaveState=Text(_groupHead,"",26,52,264,31,17,Mint,true);
		_groupStep=Text(_groupHead,"",307,6,637,78,22,Gold,true,wrap:true,center:true);
		_groupStep.Name="GroupMessage";
		_groupUndo=Tool(_groupHead,"GroupUndo","Zurück",969,16,112,59,()=>GroupHistory(false),19);
		_groupRedo=Tool(_groupHead,"GroupRedo","Vor",1093,16,81,59,()=>GroupHistory(true),19);
		Tool(_groupHead,"GroupBack","Zum Plan · Esc",1190,16,228,59,EndGroup,21);

		_groupLeft=Panel(_groups,0,0,324,547,Ink,22,2);
		Text(_groupLeft,"1  ·  Bereich",25,12,278,56,30,Paper,true);
		_groupSmall=Tool(_groupLeft,"GroupSmall","1 Ring",24,78,132,54,()=>ChooseRings(1));
		_groupLarge=Tool(_groupLeft,"GroupLarge","2 Ringe",168,78,132,54,()=>ChooseRings(2));
		_groupSmall.TooltipText="Q   ·   Mitte und sechs Nachbarn kopieren";
		_groupLarge.TooltipText="E   ·   Mitte und zwei Ringe kopieren";
		_heldCard=GroupCard(_groupLeft,51,141,222);
		_groupCount=Text(_groupLeft,"",16,372,292,40,22,Mint,true,center:true);
		_groupCount.Name="GroupCount";
		_groupTake=Tool(_groupLeft,"GroupTake","Kopieren · C",24,423,276,63,TakeGroup);
		_groupTake.TooltipText="Strg+C   ·   Auswahl kopieren. Strg+V holt die letzte Gruppe zurück.";
		Text(_groupLeft,"Lücken bleiben erhalten.",14,493,296,42,18,Fog,center:true);

		_groupRight=Panel(_groups,0,0,324,547,Ink,22,2);
		Text(_groupRight,"2  ·  Ziel",25,12,278,56,30,Paper,true);
		_turnGroup=Tool(_groupRight,"GroupRotate","Drehen · R",24,78,129,57,()=>ChangeGroup(false),18);
		_flipGroup=Tool(_groupRight,"GroupMirror","Spiegeln · X",164,78,136,57,()=>ChangeGroup(true),18);
		_overwrite=Tool(_groupRight,"GroupReplace","",24,148,276,58,ToggleReplace,20);
		_overwrite.TooltipText="Leertaste   ·   Belegte Felder schützen oder ersetzen.";
		_groupTarget=Text(_groupRight,"",25,227,275,68,22,Mint,true,wrap:true);
		_groupInfo=Text(_groupRight,"",25,300,275,104,20,Paper,wrap:true);
		_groupInfo.Name="GroupInfo";
		_groupSet=Tool(_groupRight,"GroupSet","Setzen · Enter",24,423,276,63,PlaceGroup);
		Style(_groupSet,21,true);
		Tool(_groupRight,"GroupWorld","3D ansehen · B",24,492,276,43,GroupWorld,18);

		_groupFoot=Panel(_groups,0,0,1440,196,new("0b2928fc"),19,2);
		for (int i=0;i<3;i++)
		{
			int slot=i;
			int x=19+i*474;
			_groupFiles[i]=new GardenSlot(ProjectSettings.GlobalizePath($"user://baugruppe-{i+1}.txt"),relative:true);
			_remembered[i]=GroupCard(_groupFoot,x,16,164);
			_slotText[i]=Text(_groupFoot,"",x+181,7,268,43,21,Gold,true);
			_takeStored[i]=Tool(_groupFoot,"GroupUse"+(i+1),"Laden   ·   "+(i+1),
				x+181,55,262,56,()=>Recall(slot),20);
			_writeStored[i]=Tool(_groupFoot,"GroupSave"+(i+1),"Merken",x+181,121,127,53,
				()=>StoreGroup(slot,false),18);
			_clearStored[i]=Tool(_groupFoot,"GroupClear"+(i+1),"Leeren",x+316,121,127,53,
				()=>StoreGroup(slot,true),18);
			_writeStored[i].TooltipText=$"Umschalt+{i+1}   ·   Für deine drei Gärten merken";
			if (i!=0) Add(_groupFoot,new ColorRect { Color=new("608270") },x-12,22,1,152);
			LoadCard(i);
		}
		ArrangeGroup();
	}

	private void ArrangeGroup()
	{
		if (_groups==null) return;
		_groupHead.Position=_top.Position;
		_groupLeft.Position=_map.LeftMargin;
		_groupRight.Position=_map.RightMargin;
		_groupFoot.Position=_shelf.Position;
	}
}
