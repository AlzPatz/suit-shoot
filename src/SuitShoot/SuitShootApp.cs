using System.Numerics;
using SuitShoot.Audio;
using SuitShoot.Engine;
using SuitShoot.Flow;
using SuitShoot.Graphics;
using SuitShoot.Screens;
using SuitShoot.Tools;
using Yak2D;

namespace SuitShoot;

/// <summary>
/// The yak2d application shell: a 300×510 logical screen (GAMEWIDTH 300, GAMEHEIGHT 450 + BOTTOMBARHEIGHT 60,
/// frmSuitShoot.cs:49-52), a fixed 60 Hz logic step (<see cref="GameLoop"/>, Q1), the sprite layer
/// (<see cref="SpriteBatch"/>, including the 2009 text as BMFont glyphs, <see cref="GameFonts"/>) and the music (<see cref="MusicPlayer"/> over MiniAudioEx; with no audio device the
/// game runs silent after one stderr line). The game starts on the <see cref="TitleScreen"/>; the screens run title →
/// menu → game → game over → name entry → high-score table → retry or the title (<see cref="AppScreens"/>; keyboard and
/// mouse sampled by <see cref="SampleInput"/>), and the menu's Exit ends the loop (<see cref="Quit"/>);
/// SUITSHOOT_DEBUG=1 adds the 2009 FPS counter to the top bar (the 2009 debug keys are removed, decision 2026-11-28).
/// The window is resizable: the stage is rendered at K × 300×510 (K = the letterbox scale rounded up, 1..6,
/// <see cref="WindowLayout.TextScale"/>) with text from the matching per-K font set, and that picture is fitted
/// bilinear into the window, keeping its aspect with black bars (<see cref="WindowLayout"/>). F11 or Alt+Enter toggles borderless fullscreen and Esc leaves it
/// (<see cref="NextDisplayState"/>). At start the window grows to 2× (600×1020), or the largest whole multiple of
/// 300×510 that fits the monitor's usable area, at least 1×. In a check run (<see cref="WindowSettings.CheckMode"/>)
/// the window stays 300×510 and the fullscreen keys are off. Nothing is remembered between runs.
/// </summary>
public sealed class SuitShootApp : IApplication, IAppControl
{
    private static readonly Colour ClearColour = new(0f, 0f, 0f, 1f);

    private readonly WindowSettings _window = WindowSettings.FromEnvironment();

    private GameLoop _loop = null!;
    private IDrawStage _stage = null!;
    private ICamera2D _camera = null!;
    // The stage is drawn here at 300K x 510K (K = _layout.TextScale; Linear sampler, 1 mip level) through the 300x510
    // camera, with text from the _x<K> font sets at one texel per scene pixel. Capture reads it back from here, and it
    // is copied bilinear into the centred _letterbox viewport of the window (the sampler used by a Copy is the source's).
    private IRenderTarget _scene = null!;
    private IViewport _letterbox = null!;
    private WindowLayout _layout = WindowLayout.Fit((int)CoordinateHelper.Width, (int)CoordinateHelper.Height);
    // Set when the swapchain is re-created (or resources are made), so PreDrawing rebuilds the viewport.
    private bool _layoutStale;
    // The default size is applied once; a repeated CreateResources must not undo a size the user has chosen since.
    private bool _defaultSizeApplied;
    // GameLoop.Tick counts completed fixed steps; tick N is the state after N steps (tick 60 = one second of logic).
    private readonly FrameCapture _capture = new(CaptureSettings.FromEnvironment());
    private readonly DebugSettings _debug = DebugSettings.FromEnvironment();

    // The sprite layer: each step records into _requests; each frame replays the last step's list into _sprites and
    // submits the flushed items through _renderer.
    private TextureTable _textures = null!;
    // The baked fonts (frmSuitShoot.cs:184-198), keyed by file name: the eight game-size sets and their _x2.._x6
    // window-resolution sets.
    private IReadOnlyDictionary<string, BitmapFont> _fonts = null!;
    private SpriteBatch _sprites = null!;
    private readonly StepDrawList _requests = new();
    private Yak2DSpriteRenderer _renderer = null!;
    // The screens (AppScreens): starts on the title; the menu, each game and each later title are made as they are needed.
    private ScreenManager<GameStep> _screens = null!;
    // Set by the menu's Exit (Quit, frmSuitShoot.cs:6332-6334); the next Update ends the yak2d loop.
    private bool _quitRequested;

    // Audio: the device (or the silent fallback), the named sounds and the one-at-a-time music player.
    private SoundStartup _audio = null!;
    private SoundManager _sound = null!;
    private MusicPlayer _music = null!;

    public const string WindowTitle = "Suit Shoot";

    /// <summary>yak2d's texture root, relative to the output folder (Program.cs makes that the cwd).</summary>
    public const string TextureFolderRoot = "assets/images";

    /// <summary>The art manifest, relative to the output folder (copied from the repo's assets/).</summary>
    public const string ManifestPath = "assets/manifest.json";

    public StartupConfig Configure() => CreateStartupConfig();

    // Static so StartupConfigTests can check it without a window.
    public static StartupConfig CreateStartupConfig() => new()
    {
        // Do not remove the update-period settings below. With UpdatePeriodType and
        // FixedOrSmallestUpdateTimeStepInSeconds left at their C# defaults, yak2d calls Update with
        // timeSinceLastUpdateSeconds = 0 every time (the "dead clock"). FixedStepClock.Advance(0) then
        // returns 0 steps, so no logic runs and the tick counter (and frame capture) never moves.
        // A fixed 1/60 s period gives dt = 1/60 per Update, which is exactly one FixedStepClock step.
        UpdatePeriodType = UpdatePeriod.Fixed,
        FixedOrSmallestUpdateTimeStepInSeconds = 1f / 60f,
        ProcessFractionalUpdatesBeforeDraw = false,
        RequireAtleastOneUpdatePerDraw = false,
        SyncToVerticalBlank = true,
        FpsCalculationUpdatePeriod = 1f,
        WindowTitle = SuitShootApp.WindowTitle,
        // StartupConfig.WindowWidth/WindowHeight are int.
        WindowWidth = (int)CoordinateHelper.Width,
        WindowHeight = (int)CoordinateHelper.Height,
        // The start size is 300x510 (1x); CreateResources grows it to the default size outside check runs.
        WindowIsResizable = true,
        // Textures load as <TextureFolderRootName>/<name>.png (TextureTable.YakName).
        TextureFolderRootName = TextureFolderRoot,
    };

    public void OnStartup()
    {
        var input = new StepInput(AutoclickSettings.FromEnvironment().Ticks, InputScriptSettings.FromEnvironment().Events);
        _textures = TextureTable.Load(Path.Combine(AppContext.BaseDirectory, ManifestPath));
        _fonts = GameFonts.Load(AppContext.BaseDirectory);
        _sprites = new SpriteBatch(_textures, _fonts);

        // No audio device: the silent backend and exactly one "audio unavailable: ..." line on stderr.
        _audio = SoundStartup.Create(MiniAudioBackend.InitializeContext, () => new MiniAudioBackend(), Console.Error);
        _sound = new SoundManager(_audio.Backend);
        SoundTable.LoadAll(_sound, AppContext.BaseDirectory, Console.Error);
        _music = new MusicPlayer(_sound);

        // The title first, then menu, game, game over and back (AppScreens). One FastRandom, as the form's single rnd
        // (frmSuitShoot.cs:452), drives every screen and model.
        _screens = AppScreens.Create(new Game.FastRandom(), _fonts, _music, _debug, this);
        _screens.Start();

        // Each step starts a fresh draw list, steps the current screen (which records into the list), then fade
        // ramps advance one step. While a listed tick awaits its read-back no step runs, so tick_N.png is the state
        // after step N.
        _loop = new GameLoop(
            input,
            step: (state, time) =>
            {
                _requests.Clear();
                _screens.Step(new GameStep(state, time, _requests));
                _sound.Update(FixedStepClock.StepSeconds);
            },
            _capture.OnTick,
            () => _capture.AwaitingRender);
    }

    /// <summary>
    /// One update's mouse and keyboard input: every button and key field comes from yak2d's per-update queries (never
    /// a constant; playbook gotcha 4); <see cref="StepInput"/> latches the edges between steps. The real mouse is
    /// mapped from window pixels to game pixels through the letterbox (<see cref="WindowLayout.WindowToGame"/>); a
    /// pointer in a black bar is "not over the window" (not clamped), so a click there is ignored like a click outside
    /// the window. Keys: Left/Right (frmSuitShoot.cs:6244-6245), Left Ctrl = thrust (2009's Up, :6246-6248; moved by
    /// decision 2026-11-11), Up = the menu's selection (:6246-6270), Space = fire (:6354),
    /// A = super gun (:6355), the P press that toggles pause (:6610), the Q press that skips the title (:6618), the
    /// menu's Down (:6273) and Enter (:6300), Escape (:6219), Backspace (:6381) and the typed characters
    /// (<see cref="TypedCharacters"/>, KeyPress :6604) for the high-score name (:6644). The 2009 debug keys
    /// (:6606-6756) are removed (decision 2026-11-28).
    /// </summary>
    public static FrameInput SampleInput(IInput input, WindowLayout layout)
    {
        var (game, inside) = layout.WindowToGame(input.MousePosition);
        var keys = new KeyboardFrame(
            LeftPressed: input.WasKeyPressedThisFrame(KeyCode.Left),
            LeftHeld: input.IsKeyCurrentlyPressed(KeyCode.Left),
            RightPressed: input.WasKeyPressedThisFrame(KeyCode.Right),
            RightHeld: input.IsKeyCurrentlyPressed(KeyCode.Right),
            UpPressed: input.WasKeyPressedThisFrame(KeyCode.Up),
            UpHeld: input.IsKeyCurrentlyPressed(KeyCode.Up),
            SpacePressed: input.WasKeyPressedThisFrame(KeyCode.Space),
            SpaceHeld: input.IsKeyCurrentlyPressed(KeyCode.Space),
            APressed: input.WasKeyPressedThisFrame(KeyCode.A),
            AHeld: input.IsKeyCurrentlyPressed(KeyCode.A),
            PPressed: input.WasKeyPressedThisFrame(KeyCode.P),
            QPressed: input.WasKeyPressedThisFrame(KeyCode.Q),
            DownPressed: input.WasKeyPressedThisFrame(KeyCode.Down),
            EnterPressed: input.WasKeyPressedThisFrame(KeyCode.Enter),
            EscapePressed: input.WasKeyPressedThisFrame(KeyCode.Escape),
            BackspacePressed: input.WasKeyPressedThisFrame(KeyCode.BackSpace),
            Typed: TypedCharacters(input),
            ThrustPressed: input.WasKeyPressedThisFrame(KeyCode.ControlLeft),
            ThrustHeld: input.IsKeyCurrentlyPressed(KeyCode.ControlLeft));
        return new FrameInput(
            LeftPressed: input.WasMousePressedThisFrame(MouseButton.Left),
            LeftReleased: input.WasMouseReleasedThisFrame(MouseButton.Left),
            LeftHeld: input.IsMouseCurrentlyPressed(MouseButton.Left),
            RightPressed: input.WasMousePressedThisFrame(MouseButton.Right),
            RightReleased: input.WasMouseReleasedThisFrame(MouseButton.Right),
            RightHeld: input.IsMouseCurrentlyPressed(MouseButton.Right),
            MousePosition: game,
            MouseOverWindow: input.IsMouseOverWindow && inside,
            Keys: keys);
    }

    /// <summary>
    /// The typed-character keys: (key, character, character with Shift). The letters A..Z, the digits 0..9 and
    /// - . , (frmSuitShoot.cs:6644 appended any KeyPress character; the port maps key-down edges, see
    /// <see cref="TypedCharacters"/>). Space is left out: 2009 removed a typed space again on KeyUp (:6397-6401).
    /// </summary>
    private static readonly (KeyCode Key, char Lower, char Upper)[] TypedKeys =
    [
        (KeyCode.A, 'a', 'A'), (KeyCode.B, 'b', 'B'), (KeyCode.C, 'c', 'C'), (KeyCode.D, 'd', 'D'),
        (KeyCode.E, 'e', 'E'), (KeyCode.F, 'f', 'F'), (KeyCode.G, 'g', 'G'), (KeyCode.H, 'h', 'H'),
        (KeyCode.I, 'i', 'I'), (KeyCode.J, 'j', 'J'), (KeyCode.K, 'k', 'K'), (KeyCode.L, 'l', 'L'),
        (KeyCode.M, 'm', 'M'), (KeyCode.N, 'n', 'N'), (KeyCode.O, 'o', 'O'), (KeyCode.P, 'p', 'P'),
        (KeyCode.Q, 'q', 'Q'), (KeyCode.R, 'r', 'R'), (KeyCode.S, 's', 'S'), (KeyCode.T, 't', 'T'),
        (KeyCode.U, 'u', 'U'), (KeyCode.V, 'v', 'V'), (KeyCode.W, 'w', 'W'), (KeyCode.X, 'x', 'X'),
        (KeyCode.Y, 'y', 'Y'), (KeyCode.Z, 'z', 'Z'),
        (KeyCode.Number0, '0', '0'), (KeyCode.Number1, '1', '1'), (KeyCode.Number2, '2', '2'),
        (KeyCode.Number3, '3', '3'), (KeyCode.Number4, '4', '4'), (KeyCode.Number5, '5', '5'),
        (KeyCode.Number6, '6', '6'), (KeyCode.Number7, '7', '7'), (KeyCode.Number8, '8', '8'),
        (KeyCode.Number9, '9', '9'),
        (KeyCode.Minus, '-', '_'), (KeyCode.Period, '.', '>'), (KeyCode.Comma, ',', '<'),
    ];

    /// <summary>
    /// The characters typed this frame, for the high-score name (WinForms KeyPress, frmSuitShoot.cs:6604, :6644). The
    /// port maps key-down edges (<c>WasKeyPressedThisFrame</c>) of the keys in <see cref="TypedKeys"/> to characters,
    /// upper case (or the shifted punctuation) while either Shift is held; this is not a text-input event
    /// (docs/DEVELOPING.md "Porting notes"). Null when no such key went down. Several keys in one frame come in table order.
    /// </summary>
    public static string? TypedCharacters(IInput input)
    {
        bool shift = input.IsKeyCurrentlyPressed(KeyCode.ShiftLeft) || input.IsKeyCurrentlyPressed(KeyCode.ShiftRight);
        System.Text.StringBuilder? typed = null;
        foreach (var (key, lower, upper) in TypedKeys)
        {
            if (input.WasKeyPressedThisFrame(key))
            {
                typed ??= new System.Text.StringBuilder();
                typed.Append(shift ? upper : lower);
            }
        }

        return typed?.ToString();
    }

    /// <summary>
    /// The fullscreen keys: F11 released, or Enter released while either Alt is held, toggles between borderless
    /// fullscreen and <see cref="DisplayState.Normal"/>; Esc released in borderless fullscreen goes back to Normal.
    /// Anything else, or a check run, gives null (no change). Exclusive fullscreen is never chosen.
    /// </summary>
    public static DisplayState? NextDisplayState(
        DisplayState current, bool f11Released, bool enterReleased, bool altHeld, bool escReleased, bool checkMode)
    {
        if (checkMode)
        {
            return null;
        }

        if (f11Released || (enterReleased && altHeld))
        {
            return current == DisplayState.BorderlessFullScreen ? DisplayState.Normal : DisplayState.BorderlessFullScreen;
        }

        if (escReleased && current == DisplayState.BorderlessFullScreen)
        {
            return DisplayState.Normal;
        }

        return null;
    }

    public bool CreateResources(IServices services)
    {
        // Every non-extra manifest png, point sampled, no mipmaps.
        _renderer = new Yak2DSpriteRenderer();
        _renderer.LoadTextures(services.Surfaces, _textures);
        // The font pages (game-size and _x<K> sets), also point sampled with no mipmaps (fonts asset index.md).
        _renderer.LoadFontPages(services.Surfaces, _fonts);

        _stage = services.Stages.CreateDrawStage();
        // Virtual resolution 300x510, zoom 1: one yak2d unit is one 2009 game pixel (centre origin, y up;
        // CoordinateHelper.GameToScreen maps the 2009 top-left coordinates).
        _camera = services.Cameras.CreateCamera2D((uint)CoordinateHelper.Width, (uint)CoordinateHelper.Height, 1f);
        _scene = services.Surfaces.CreateRenderTarget(
            (uint)_layout.SceneWidth, (uint)_layout.SceneHeight, false, SamplerType.Linear, 1);
        _letterbox = services.Stages.CreateViewport((uint)_layout.X, (uint)_layout.Y, (uint)_layout.W, (uint)_layout.H);
        _layoutStale = true;
        _capture.CreateResources(services);

        // Default size: 300x510 at the largest whole multiple that fits the monitor's usable area after the title-bar
        // allowance, at least 1x, no cap; once, never in a check run. If the
        // monitor can't be queried the window stays 300x510. Nothing is written to disk.
        if (!_window.CheckMode && !_defaultSizeApplied)
        {
            _defaultSizeApplied = true;
            SetMinimumWindowSize();
            var display = services.Display;
            var bounds = UsableBoundsForWindow(
                display.WindowPositionX,
                display.WindowPositionY,
                (int)display.WindowResolutionWidth,
                (int)display.WindowResolutionHeight);
            if (bounds is { } b)
            {
                var (w, h) = WindowLayout.DefaultWindowSize(b.W, b.H);
                display.SetWindowResolution((uint)w, (uint)h);
                // Under Wayland the compositor may ignore the position.
                display.WindowPositionX = b.X + ((b.W - w) / 2);
                display.WindowPositionY = b.Y + ((b.H - h) / 2);
            }
        }

        return true;
    }

    /// <summary>
    /// Sets the SDL window's minimum size to <see cref="WindowLayout.MinWindowWidth"/>×<see cref="WindowLayout.MinWindowHeight"/>
    /// (300×510) in SDL window units (yak2d has no window-size API), so a corner drag can't shrink the window below 1×.
    /// SDL numbers windows from 1 and this app has one, so the first non-null window for ids 1..8 is used. Called only
    /// from <see cref="CreateResources"/>, after the window exists. Any failure (no window, exception) is silent: the
    /// game then runs without a minimum. The default size is never below the minimum (DefaultWindowSize is at least
    /// 300×510).
    /// </summary>
    private static unsafe void SetMinimumWindowSize()
    {
        try
        {
            var sdl = global::Silk.NET.SDL.SdlProvider.SDL.Value;
            for (uint id = 1; id <= 8; id++)
            {
                var window = sdl.GetWindowFromID(id);
                if (window != null)
                {
                    sdl.SetWindowMinimumSize(window, WindowLayout.MinWindowWidth, WindowLayout.MinWindowHeight);
                    return;
                }
            }
        }
        catch
        {
            // Silent by design: no minimum size.
        }
    }

    /// <summary>
    /// The usable area of the monitor holding the window's centre, else display 0, from SDL (yak2d has no
    /// monitor API), in the SDL/X11 window's own pixel units (under Wayland via Xwayland that is Xwayland's scaled
    /// space, not the panel's pixels), clamped to that monitor's bounds by <see cref="WindowLayout.ClampToDisplay"/>.
    /// Called only from <see cref="CreateResources"/>, after the window exists. Any failure or exception gives null.
    /// </summary>
    private static (int X, int Y, int W, int H)? UsableBoundsForWindow(int windowX, int windowY, int windowW, int windowH)
    {
        try
        {
            var sdl = global::Silk.NET.SDL.SdlProvider.SDL.Value;
            var count = sdl.GetNumVideoDisplays();
            if (count < 1)
            {
                return null;
            }

            var cx = windowX + (windowW / 2);
            var cy = windowY + (windowH / 2);
            var chosen = 0;
            for (var i = 0; i < count; i++)
            {
                var rect = default(global::Silk.NET.Maths.Rectangle<int>);
                if (sdl.GetDisplayBounds(i, ref rect) == 0
                    && cx >= rect.Origin.X && cx < rect.Origin.X + rect.Size.X
                    && cy >= rect.Origin.Y && cy < rect.Origin.Y + rect.Size.Y)
                {
                    chosen = i;
                    break;
                }
            }

            var usable = default(global::Silk.NET.Maths.Rectangle<int>);
            if (sdl.GetDisplayUsableBounds(chosen, ref usable) != 0)
            {
                return null;
            }

            var bounds = default(global::Silk.NET.Maths.Rectangle<int>);
            if (sdl.GetDisplayBounds(chosen, ref bounds) != 0)
            {
                return null;
            }

            // Under X11 the usable area can span every monitor; keep only the chosen display's part of it.
            return WindowLayout.ClampToDisplay(
                (usable.Origin.X, usable.Origin.Y, usable.Size.X, usable.Size.Y),
                (bounds.Origin.X, bounds.Origin.Y, bounds.Size.X, bounds.Size.Y));
        }
        catch
        {
            return null;
        }
    }

    public void ProcessMessage(FrameworkMessage msg, IServices services)
    {
        // yak2d resizes the swapchain itself after a resize or display-state change; rebuild the letterbox for it.
        if (msg == FrameworkMessage.SwapChainFramebufferReCreated)
        {
            _layoutStale = true;
        }
    }

    public bool Update(IServices services, float timeSinceLastUpdateSeconds)
    {
        // MiniAudioEx needs AudioContext.Update() every frame; yak2d calls Update at the fixed 1/60 s period.
        _audio.Update(MiniAudioBackend.UpdateContext);

        // Whole fixed 1/60 s steps (Q1); see GameLoop.
        _loop.Frame(timeSinceLastUpdateSeconds, SampleInput(services.Input, _layout));

        // F11 / Alt+Enter / Esc: borderless fullscreen (off in check runs).
        var input = services.Input;
        var next = NextDisplayState(
            services.Display.DisplayState,
            input.WasKeyReleasedThisFrame(KeyCode.F11),
            input.WasKeyReleasedThisFrame(KeyCode.Enter),
            input.IsKeyCurrentlyPressed(KeyCode.AltLeft) || input.IsKeyCurrentlyPressed(KeyCode.AltRight),
            input.WasKeyReleasedThisFrame(KeyCode.Escape),
            _window.CheckMode);
        if (next is { } state)
        {
            services.Display.SetDisplayState(state);
        }

        // False ends the yak2d loop: once the last capture is written and SUITSHOOT_SHOT_EXIT=1, or after the menu's Exit.
        return !_capture.ExitRequested && !_quitRequested;
    }

    /// <summary>
    /// The menu's Exit (frmSuitShoot.cs:6332-6334: <c>running = false; ALIVE = false; this.Dispose();</c>): the next
    /// <see cref="Update"/> returns false, which ends the yak2d loop and closes the window.
    /// </summary>
    public void Quit()
    {
        _quitRequested = true; // frmSuitShoot.cs:6332-6334
    }

    public void PreDrawing(IServices services, float timeSinceLastDrawSeconds, float timeSinceLastUpdateSeconds)
    {
        // Refit the letterbox when the window size changed or the swapchain was re-created; the scene target is
        // rebuilt only when its text scale K changes. The camera stays 300x510.
        var w = (int)services.Display.WindowResolutionWidth;
        var h = (int)services.Display.WindowResolutionHeight;
        if (_layoutStale || w != _layout.WindowWidth || h != _layout.WindowHeight)
        {
            var next = WindowLayout.Fit(w, h);
            services.Stages.DestroyViewport(_letterbox);
            _letterbox = services.Stages.CreateViewport((uint)next.X, (uint)next.Y, (uint)next.W, (uint)next.H);
            if (next.TextScale != _layout.TextScale)
            {
                services.Surfaces.DestroySurface(_scene);
                _scene = services.Surfaces.CreateRenderTarget(
                    (uint)next.SceneWidth, (uint)next.SceneHeight, false, SamplerType.Linear, 1);
            }

            _layout = next;
            _layoutStale = false;
        }

        // The camera stays at the origin: CoordinateHelper.GameToScreen does the 2009 top-left mapping.
        services.Cameras.SetCamera2DFocusAndZoom(_camera, Vector2.Zero, 1f);
    }

    public void Drawing(
        IDrawing drawing,
        IFps fps,
        IInput input,
        ICoordinateTransforms transforms,
        float timeSinceLastDrawSeconds,
        float timeSinceLastUpdateSeconds)
    {
        // The last step's requests, in 2009 call order (painter's), with text from the font set of the scene's K.
        _sprites.TextScale = _layout.TextScale;
        _requests.ReplayInto(_sprites);
        _renderer.Submit(drawing, _stage, _sprites.Flush());
    }

    public void Rendering(IRenderQueue queue, IRenderTarget windowRenderTarget)
    {
        queue.ClearColour(_scene, ClearColour);
        queue.ClearDepth(_scene);
        queue.Draw(_stage, _camera, _scene);
        // Capture reads _scene before the window copy. Check mode keeps the window 300x510, so K = 1 and the shots are
        // the 300x510 scene.
        _capture.Rendering(queue, _scene);
        // The window isn't auto-cleared: clear it so the bars are black.
        queue.ClearColour(windowRenderTarget, ClearColour);
        // Linear sampler: bilinear from 300K x 510K into the centred letterbox viewport.
        queue.SetViewport(_letterbox);
        queue.Copy(_scene, windowRenderTarget);
        queue.RemoveViewport();
    }

    public void Shutdown()
    {
        _audio.Shutdown(MiniAudioBackend.DeinitializeContext);
    }
}
