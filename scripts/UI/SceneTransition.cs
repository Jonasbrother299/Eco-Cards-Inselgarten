using Godot;
using System.Threading.Tasks;

public partial class SceneTransition : CanvasLayer
{
	private const string DefaultCursorPath =
		"res://assets/ui/cursors/forest_pointer.svg";
	private const string InteractionCursorPath =
		"res://assets/ui/cursors/forest_pointer_interact.svg";

	public static SceneTransition Instance { get; private set; }
	public event System.Action<string, string> SceneChangeFailed;

	[Export] public float FadeDuration = 0.25f;
	[Export] public int FramesBeforeReveal = 2;

	private enum Phase { Idle, Leaving, Revealing }

	private ColorRect _cover;
	private Phase _phase;
	private string _nextScene;
	private bool _quitting;
	private ulong _audioStopped;

	public override void _EnterTree()
	{
		Instance = this;
		// During the very first editor import the font files have no loaders
		// yet. Apply the typeface once on game startup, after import.
		var typeface = GD.Load<Theme>("res://assets/ui/themes/lora_font_theme.tres");
		if (typeface != null)
		{
			ThemeDB.GetDefaultTheme().MergeWith(typeface);
			GetTree().Root.Theme = typeface;
		}
	}

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		_cover = GetNode<ColorRect>("%Cover");
		GetTree().AutoAcceptQuit = false;
		ApplyCursorTheme();
	}

	public override void _Notification(int what)
	{
		if (what == NotificationWMCloseRequest && IsNodeReady())
			RequestQuit();
	}

	// Stop streams before the scene is removed. Stopping only in _ExitTree
	// can leave the audio thread holding MP3 playback past engine shutdown.
	public void RequestQuit()
	{
		if (_quitting)
			return;
		_quitting = true;
		var tree = GetTree();
		tree.Paused = true;
		_cover.Show();
		_cover.MouseFilter = Control.MouseFilterEnum.Stop;
		bool playing=false;
		foreach (var node in tree.Root.FindChildren("*", "AudioStreamPlayer", true, false))
		{
			var player=(AudioStreamPlayer)node;
			playing |= player.HasStreamPlayback();
			player.Stop();
		}
		// Spatial sounds (notably the mill wheel) do not derive from
		// AudioStreamPlayer. Cancel pending physics-tick playbacks too.
		foreach (var node in tree.Root.FindChildren("*", "AudioStreamPlayer3D", true, false))
		{
			var player=(AudioStreamPlayer3D)node;
			playing |= player.HasStreamPlayback();
			player.Stop();
		}
		if (playing) _audioStopped=Time.GetTicksUsec();
		var fade = CreateTween().SetPauseMode(Tween.TweenPauseMode.Process).SetIgnoreTimeScale();
		fade.TweenProperty(_cover, "color:a", 1f, Mathf.Max(.25f, FadeDuration));
		fade.TweenCallback(Callable.From(FinishQuit));
	}

	// An immediate exit after a first visit can coincide with background
	// pipeline compilation. Stop submitting island frames while the screen
	// is black. Give the worker queue a chance to drain before engine teardown.
	private async void FinishQuit()
	{
		var tree = GetTree();
		// Even a headless server holds the island template and its
		// textures. Retire both while the rendering server is alive.
		tree.Root.Disable3D = true;
		if (tree.CurrentScene!=null) tree.UnloadCurrentScene();
		await ToSignal(tree,SceneTree.SignalName.ProcessFrame);
		LoadingScreen.ReleaseIsland();
		if (DisplayServer.GetName()=="headless")
		{
			// The dummy renderer keeps a CPU image per texture. Finalize
			// unused managed material wrappers before tearing it down.
			System.GC.Collect();
			System.GC.WaitForPendingFinalizers();
			await ToSignal(tree,SceneTree.SignalName.ProcessFrame);
		}
		else
		{
			RenderingServer.ForceSync();
			var tail = WorkerThreadPool.AddTask(Callable.From(static () => { }),false,"Waldchronik shutdown");
			while (!WorkerThreadPool.IsTaskCompleted(tail))
				await ToSignal(tree,SceneTree.SignalName.ProcessFrame);
			WorkerThreadPool.WaitForTaskCompletion(tail);

			// Stop() retires playbacks in the next audio mix. With a long
			// preceding frame the fade can complete in a single tick, before
			// that mix starts. Let the server drain and the main thread release
			// its references. Never hang on a disconnected audio device.
			if (_audioStopped!=0)
			{
				while (true)
				{
					double elapsed=(Time.GetTicksUsec()-_audioStopped)/1_000_000.0;
					if (elapsed>.4 || elapsed>AudioServer.GetTimeSinceLastMix()+.001) break;
					await ToSignal(tree,SceneTree.SignalName.ProcessFrame);
				}
				await ToSignal(tree,SceneTree.SignalName.ProcessFrame);
			}
		}
		tree.Quit();
	}

	private static void ApplyCursorTheme()
	{
		Texture2D defaultCursor = GD.Load<Texture2D>(DefaultCursorPath);
		Texture2D interactionCursor = GD.Load<Texture2D>(InteractionCursorPath);

		if (defaultCursor == null || interactionCursor == null)
		{
			GD.PushWarning("Mauszeiger-Assets konnten nicht geladen werden.");
			return;
		}

		Input.SetCustomMouseCursor(
			defaultCursor,
			Input.CursorShape.Arrow,
			new Vector2(3.0f, 2.0f));
		Input.SetCustomMouseCursor(
			interactionCursor,
			Input.CursorShape.PointingHand,
			new Vector2(4.0f, 3.0f));
	}

	public override void _ExitTree()
	{
		if (Instance == this)
		{
			Input.SetCustomMouseCursor(null, Input.CursorShape.Arrow);
			Input.SetCustomMouseCursor(null, Input.CursorShape.PointingHand);
			Instance = null;
		}
	}

	public async void ChangeScene(string scenePath)
	{
		if (_quitting || _phase == Phase.Leaving)
			return;

		if (!ResourceLoader.Exists(scenePath))
		{
			GD.PushError($"SceneTransition: Zielszene fehlt: {scenePath}");
			SceneChangeFailed?.Invoke(scenePath, "Die Zielszene fehlt.");
			return;
		}

		// Once the new menu owns keyboard focus, Enter can launch a visit
		// before the cover has faded out. Keep that first selection without
		// accepting double presses from the scene we just left.
		if (_phase == Phase.Revealing)
		{
			_nextScene ??= scenePath;
			return;
		}

		_phase = Phase.Leaving;
		_cover.Show();
		_cover.MouseFilter = Control.MouseFilterEnum.Stop;

		await FadeCoverTo(1.0f);
		if (DisplayServer.GetName() != "headless")
			await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);

		SceneTree tree = GetTree();
		Error error = tree.ChangeSceneToFile(scenePath);
		if (error != Error.Ok)
		{
			_phase = Phase.Revealing;
			GD.PushError(
				$"SceneTransition: Szenenwechsel fehlgeschlagen: {error}");
			SceneChangeFailed?.Invoke(scenePath, error.ToString());
			await FadeCoverTo(0.0f);
			FinishTransition();
			return;
		}

		await ToSignal(tree, SceneTree.SignalName.SceneChanged);
		_phase = Phase.Revealing;
		int frameCount = Mathf.Max(1, FramesBeforeReveal);
		for (int frame = 0; frame < frameCount; frame++)
		{
			await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
			if (DisplayServer.GetName() != "headless")
				await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		}

		await FadeCoverTo(0.0f);
		FinishTransition();
	}

	private async Task FadeCoverTo(float targetAlpha)
	{
		Tween tween = CreateTween();
		tween.TweenProperty(
			_cover,
			"color:a",
			targetAlpha,
			Mathf.Max(0.01f, FadeDuration));
		await ToSignal(tween, Tween.SignalName.Finished);
	}

	private void FinishTransition()
	{
		_phase = Phase.Idle;
		if (_quitting)
			return;
		_cover.Hide();
		_cover.MouseFilter = Control.MouseFilterEnum.Ignore;
		if (_nextScene == null)
			return;
		string next = _nextScene;
		_nextScene = null;
		ChangeScene(next);
	}
}
