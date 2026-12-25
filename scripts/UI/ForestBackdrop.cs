using Godot;

// Only for opaque, full-viewport pages. Suspending the scene tree alone keeps
// drawing the whole forest on every frame. Leave portraits and field inspection
// live. The viewport belongs to the window and can outlive a scene change.
internal static class ForestBackdrop
{
	public static void Attach(Control page, Control livePreview = null,
		string image = "res://assets/images/Waldchronik.png")
	{
		var artwork = new TextureRect
		{
			Name = "ForestBackdrop",
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			SelfModulate = new Color("415e56")
		};
		page.AddChild(artwork);
		page.MoveChild(artwork, 0);
		artwork.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		Viewport viewport = null;
		CanvasLayer rain = null;
		bool previous = false;

		void Release()
		{
			if (GodotObject.IsInstanceValid(viewport))
				viewport.Disable3D = previous;
			if (GodotObject.IsInstanceValid(rain))
				rain.Visible = true;
			viewport = null;
			rain = null;
		}

		void SetActive()
		{
			// Render diagnostics count actual island draw calls, not the backdrop.
			artwork.Visible = livePreview?.IsVisibleInTree() != true;
			if (!page.IsVisibleInTree() || !artwork.Visible)
			{
				Release();
				return;
			}
			if (viewport != null)
				return;
			artwork.Texture ??= GD.Load<Texture2D>(image);
			viewport = page.GetViewport();
			previous = viewport.Disable3D;
			viewport.Disable3D = true;
			var lens = page.GetTree().CurrentScene?.GetNodeOrNull<CanvasLayer>("RainLensLayer");
			if (lens?.Visible == true)
			{
				rain = lens;
				rain.Visible = false;
			}
		}

		if (livePreview != null)
			livePreview.VisibilityChanged += SetActive;
		page.VisibilityChanged += SetActive;
		page.TreeExiting += Release;
		SetActive();
	}
}
