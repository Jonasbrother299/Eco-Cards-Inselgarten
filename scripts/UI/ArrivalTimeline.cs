using Godot;
using System;
using static ForestUI;

// Shown only while the animal is still. The slider drives the same clock
// as live playback, so resuming needs neither a tween nor a replay buffer.
internal sealed class ArrivalTimeline
{
	private readonly Panel _panel;
	private readonly HSlider _slider;
	private readonly Label _time;

	public ArrivalTimeline(Control bar, Action<float> seek, Action<int> step)
	{
		_panel = Panel(bar, 0, 0, 877, 66, new Color("102d2bf4"), 16, 2);
		_panel.Name = "Timeline";
		_panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom, Control.LayoutPresetMode.KeepSize);
		_panel.Position = new(bar.Size.X * .5f - 438.5f, bar.Size.Y - 169);
		_panel.MouseFilter = Control.MouseFilterEnum.Stop;
		_time = Text(_panel, "", 20, 0, 284, 66, 20, Paper, true);
		_slider = Add(_panel, new HSlider
		{
			Name = "ArrivalTime", Step = 0, Scrollable = false, MouseDefaultCursorShape = Control.CursorShape.Hsize,
			TooltipText = "Ziehe den Regler oder verwende Komma und Punkt für einzelne Bilder."
		}, 288, 6, 411, 54);
		var track = Box(new Color("527262"), Colors.Transparent, 4, 0);
		track.ContentMarginTop = track.ContentMarginBottom = 4;
		_slider.AddThemeStyleboxOverride("slider", track);
		_slider.AddThemeStyleboxOverride("grabber_area", Box(Gold, Colors.Transparent, 4, 0));
		_slider.AddThemeStyleboxOverride("grabber_area_highlight", Box(Paper, Colors.Transparent, 4, 0));
		_slider.ValueChanged += value => seek((float)value);
		Action(_panel, "FrameBack", "‹", 719, 7, 67, 52, 33, () => step(-1)).TooltipText = "Ein Bild zurück   ·   Komma";
		Action(_panel, "FrameForward", "›", 799, 7, 67, 52, 33, () => step(1)).TooltipText = "Ein Bild vor   ·   Punkt";
	}

	public bool Contains(Control control) =>
		control != null && (control == _panel || _panel.IsAncestorOf(control));

	public void Update(bool visible, bool reaction, float position, float duration)
	{
		_panel.Visible = visible;
		if (!visible) return;
		// Lower the value first when switching to the shorter reaction.
		_slider.SetValueNoSignal(0);
		_slider.MaxValue = duration;
		_slider.SetValueNoSignal(position);
		string caption = reaction ? "Reaktion" : "Ankunft";
		_time.Text = FormattableString.Invariant($"{caption}   {position:0.00} / {duration:0.00} s").Replace('.', ',');
	}
}
