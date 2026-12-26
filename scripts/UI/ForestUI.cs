using Godot;

// Shared palette and scalable controls for the journal, book covers and HUD.
internal static class ForestUI
{
	public static readonly Color Ink = new("102d2b");
	public static readonly Color Spruce = new("153d36");
	public static readonly Color Paper = new("fff3d4");
	public static readonly Color Gold = new("ffcf78");
	public static readonly Color Mint = new("ade9bf");
	public static readonly Color Fog = new("ccdfcc");
	public static readonly Color Water = new("8ce2f1");
	public static readonly Color Danger = new("ffab86");
	public static readonly Color Edge = new("b8a474");
	public static Font Bold => GD.Load<Font>("res://assets/ui/fonts/lora/Lora-Bold.otf");
	public static Font Display => GD.Load<Font>("res://assets/ui/fonts/OhnoBlazefaceDemo-60Point.otf");

	// Production and costs have a sign only when there is a transfer.
	public static string Amount(int water) => water.ToString("+0;−0;0");

	public static StyleBoxFlat Box(Color fill, Color border, int radius = 16, int thickness = 1, int shadow = 0)
	{
		var box = new StyleBoxFlat
		{
			BgColor = fill, BorderColor = border, ShadowSize = shadow,
			// Limit the chord error to a fraction of a design pixel without
			// paying the full eight segments on every small shelf button.
			CornerDetail = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(radius*.9f)),3,12),
			ShadowOffset = new Vector2(0, shadow / 2f), ShadowColor = new Color("03161465")
		};
		box.SetCornerRadiusAll(radius);
		box.SetBorderWidthAll(thickness);
		box.SetContentMarginAll(0);
		return box;
	}

	public static void Style(Button b, int fontSize, bool accent = false, bool quiet = false)
	{
		b.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
		b.AddThemeFontOverride("font", Bold);
		b.AddThemeFontSizeOverride("font_size", fontSize);
		Color ink = accent ? Ink : Paper;
		Color fill = accent ? Gold : quiet ? Colors.Transparent : Spruce;
		Color border = accent ? Paper : quiet ? Colors.Transparent : Edge;
		b.AddThemeStyleboxOverride("normal",quiet && !accent
			? new StyleBoxEmpty() : Box(fill, border, 14, 2, quiet ? 0 : 5));
		b.AddThemeStyleboxOverride("hover", Box(accent ? Paper : new Color("32634f"), Gold, 14, 2, 6));
		b.AddThemeStyleboxOverride("pressed", Box(accent ? new Color("dfa65f") : Ink, Gold, 14, 2));
		b.AddThemeStyleboxOverride("disabled", Box(new Color("1c3937db"), new Color("677867"), 14, 1));
		var focus = Box(Colors.Transparent, new Color("fff3bc"), 17, 2);
		focus.SetExpandMarginAll(4);
		b.AddThemeStyleboxOverride("focus", focus);
		foreach (string name in new[] { "font_color", "font_hover_color", "font_pressed_color",
			"font_hover_pressed_color", "font_focus_color" })
			b.AddThemeColorOverride(name, ink);
		b.AddThemeColorOverride("font_disabled_color", new Color("a4b8aa"));
	}

	public static T Add<T>(Control parent, T child, float x, float y, float width, float height) where T : Control
	{
		child.Size = new(width, height);
		child.Position = new(x, y);
		parent.AddChild(child);
		return child;
	}

	public static Label Text(Control parent, string text, float x, float y, float width, float height,
		int size, Color color, bool bold = false, bool wrap = false, bool center = false)
	{
		var label = new Label
		{
			Size = new Vector2(width, height), Text = text, VerticalAlignment = VerticalAlignment.Center,
			HorizontalAlignment = center ? HorizontalAlignment.Center : HorizontalAlignment.Left,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			AutowrapMode = wrap ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off
		};
		label.AddThemeColorOverride("font_color", color);
		label.AddThemeFontSizeOverride("font_size", size);
		if (bold)
			label.AddThemeFontOverride("font", Bold);
		return Add(parent, label, x, y, width, height);
	}

	public static Button Action(Control parent, string name, string text, float x, float y, float width,
		float height, int size, System.Action action, bool accent = false)
	{
		Button button = new() { Name = name, Text = text };
		Style(button, size, accent);
		button.Pressed += action;
		return Add(parent, button, x, y, width, height);
	}

	public static Panel Panel(Control parent, float x, float y, float w, float h, Color fill,
		int radius = 20, int border = 1)
	{
		var panel = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore };
		panel.AddThemeStyleboxOverride("panel", Box(fill, Edge, radius, border, 8));
		return Add(parent, panel, x, y, w, h);
	}

	public static Control Sheet(Control parent, Vector2 design)
	{
		var shade = new ColorRect { Color = new("061f20e6"), MouseFilter = Control.MouseFilterEnum.Stop };
		parent.AddChild(shade);
		shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		var page = new Control { Name = "Page" };
		parent.AddChild(page);
		parent.Resized += () => Fit(page, parent.Size, design);
		Fit(page, parent.Size, design);
		return page;
	}

	public static TextureRect Cover(Control parent, Chapter id, float x, float y, float width, float height)
	{
		if (id == Chapter.Mill)
		{
			var mill = GD.Load<Texture2D>("res://assets/mill/Muehlenjahr.png");
			Vector2 size = mill.GetSize();
			var crop = Mathf.Min(size.X, size.Y * width / height);
			return Add(parent, new TextureRect
			{
				Texture = new AtlasTexture
				{
					Atlas = mill, FilterClip = true,
					Region = new Rect2((size.X - crop) * .66f, 0, crop, size.Y)
				},
				TextureFilter = Control.TextureFilterEnum.LinearWithMipmaps,
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
				MouseFilter = Control.MouseFilterEnum.Ignore
			}, x, y, width, height);
		}
		if (id != Chapter.Classic)
			return Animal(parent, id, x, y, width, height);
		return Add(parent, new TextureRect
		{
			Texture = new AtlasTexture
			{
				Atlas = GD.Load<Texture2D>("res://assets/images/Waldchronik.png"),
				Region = new Rect2(924, 0, 545, 941)
			},
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
			MouseFilter = Control.MouseFilterEnum.Ignore
		}, x, y, width, height);
	}

	public static TextureRect Animal(Control parent, Chapter id, float x, float y, float width, float height)
	{
		var texture = new AtlasTexture { FilterClip = true };
		if (id == Chapter.Duck)
		{
			// Landscape family portrait on the cover. Frame the mother in
			// the tall crops used by the journal, pause and reference pages.
			texture.Atlas = GD.Load<Texture2D>("res://assets/images/Schilfbucht.png");
			Vector2 size = texture.Atlas.GetSize();
			texture.Region = width < height * 1.15f
				? new Rect2(size.X * .029f, 0, size.X * .484f, size.Y) : new Rect2(Vector2.Zero, size);
		}
		else
		{
			float crop = Mathf.Min(1024, 504 * height / width);
			float focus = id switch { Chapter.Owl => 411, Chapter.Butterfly => 441, _ => 517 };
			texture.Atlas = GD.Load<Texture2D>("res://assets/images/Waldtiere.png");
			texture.Region = new Rect2(((int)id - 1) * 512 + 4, Mathf.Clamp(focus - crop / 2, 0, 1024 - crop), 504, crop);
		}
		return Add(parent, new TextureRect
		{
			MouseFilter = Control.MouseFilterEnum.Ignore,
			Texture = texture, TextureFilter = Control.TextureFilterEnum.LinearWithMipmaps,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered
		}, x, y, width, height);
	}

	// One botanical atlas for the small map markers and puzzle cards.
	public static Texture2D FieldArt => GD.Load<Texture2D>("res://assets/images/Waldzeichen.png");

	public static Rect2 IconRegion(PlantType plant)
	{
		int i = plant switch
		{
			PlantType.Oak => 0, PlantType.Birch => 1, PlantType.Flower => 2,
			PlantType.Moss => 3, PlantType.Mushroom => 4, _ => 5 // Gold acorn
		};
		return new Rect2(i % 3 * 512, i / 3 * 512, 512, 512);
	}

	public static AtlasTexture Icon(PlantType type) =>
		new() { Atlas = FieldArt, Region = IconRegion(type), FilterClip = true };

	public static float GameScale(Vector2 size) => Mathf.Max(0.001f, Mathf.Min(size.X / 1500f, size.Y / 900f));

	public static void Fit(Control sheet, Vector2 bounds, Vector2 design)
	{
		float scale = Mathf.Min(bounds.X / design.X, bounds.Y / design.Y);
		sheet.Scale = Vector2.One * scale;
		sheet.Size = design;
		sheet.Position = (bounds - design * scale) * 0.5f;
	}
}
