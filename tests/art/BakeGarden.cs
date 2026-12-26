using Godot;
using System;
using System.Collections.Generic;

public partial class BakeGarden : Node
{
	public override void _Ready()
	{
		var args = OS.GetCmdlineUserArgs();
		var pieces = new List<string>();
		if (args.Length==0 || Array.IndexOf(args,"base")>=0)
			pieces.AddRange(new[] { "Stones",GardenProps.Link,"Lantern","Bench","Arbor","Well" });
		bool Section(string page) => args.Length==0 || Array.IndexOf(args,page)>=0;
		foreach (var tool in Enum.GetValues<GardenTool>())
		{
			if (tool<GardenTool.Lavender) continue;
			if ((Section("bend") && (tool<=GardenTool.Fern || tool is >=GardenTool.Daffodil and <=GardenTool.Peony or >=GardenTool.Wheat and <=GardenTool.Mint)) ||
				Section(tool<=GardenTool.Tomato ? "flora" : tool<=GardenTool.Garland ? "build" :
				tool<=GardenTool.Spout ? "water" : tool<=GardenTool.Parasol ? "court" :
				tool<=GardenTool.Beacon ? "harbour" : tool<=GardenTool.Mint ? "country" : "village") ||
				(tool>=GardenTool.Iris && tool<=GardenTool.Marigold && Section("marsh")) ||
				(tool>=GardenTool.Windtower && tool<=GardenTool.Beacon && Section("wharf")) ||
				(tool>=GardenTool.Daffodil && tool<=GardenTool.Peony && Section("fresh")) ||
				(tool>=GardenTool.Magnolia && tool<=GardenTool.Lemon && Section("orchard")) ||
				(tool>=GardenTool.Wheat && tool<=GardenTool.Mint && Section("harvest")) ||
				(tool is GardenTool.Plaza or GardenTool.Arcade && Section("square")) ||
				(tool is GardenTool.Townhouse or GardenTool.Clocktower && Section("row")) ||
				(tool is GardenTool.Bakery or GardenTool.Cafe or GardenTool.Bistro && Section("bread")) ||
				(tool is GardenTool.Florist or GardenTool.FlowerCart && Section("flowercart")) ||
				(tool<=GardenTool.Fern && Section("flowers")) || (tool>=GardenTool.Cherry && tool<=GardenTool.Tomato && Section("trees")))
				pieces.Add(tool.ToString());
		}
		if (args.Length>0 && Section("bistro") && !Section("bread")) pieces.Add("Bistro");
		if (args.Length>0 && Section("oven") && !Section("bread")) pieces.Add("Bakery");
		if (args.Length>0 && Section("cafe") && !Section("bread")) pieces.Add("Cafe");
		if (args.Length>0 && Section("clock") && !Section("row")) pieces.Add("Clocktower");
		if (args.Length>0 && Section("tower") && !Section("wharf")) pieces.Add("Windtower");
		if (Section("build") || Section("joint")) pieces.Add("DeckJoint");
		if (Section("build")) pieces.AddRange(new[]{"DeckLink","FenceLink","HedgeLink","GarlandLink"});
		if (args.Length>0 && Section("pavilion") && !Section("build")) pieces.Add("Pavilion");
		if (Section("boxes"))
			for (int i=1;i<=GardenBoxes.Varieties;i++) pieces.Add(GardenBoxes.Model((GardenRim)i));
		if (Section("rims"))
			foreach (var rim in Enum.GetValues<GardenRim>())
				if (rim!=GardenRim.None) pieces.Add(GardenEdging.Model(rim));
		if (Section("court")) pieces.Add("WallLink");
		if (Section("spans")) pieces.AddRange(new[]{ GardenSpan.Flat.Model,GardenSpan.Side.Model,GardenSpan.Corner.Model });
		if (Section("water")) pieces.Add("WaterLink");
		if (Section("harbour") || Section("wharf") || Section("voyage")) pieces.Add("Voyage");
		foreach (bool far in new[] { false, true })
		foreach (string item in pieces)
		{
			if (item=="Voyage" && far) continue;
			using var joinery = new MillJoinery(far);
			using var mesh = joinery.Furniture(item);
			var path = GardenProps.Asset(item,far);
			GD.Print($"{path}: {mesh.SurfaceGetArrayIndexLen(0)/3} triangles");
			if (ResourceSaver.Save(mesh,path,ResourceSaver.SaverFlags.Compress) != Error.Ok)
			{
				GD.PushError("Could not save ",path);
				GetTree().Quit(1);
				return;
			}
		}
		GetTree().Quit();
	}
}
