using System.Numerics;
using SuitShoot.Tools;

namespace SuitShoot.Engine;

/// <summary>
/// One engine frame's game keys: this frame's pressed edges and the held flags of Left/Right (frmSuitShoot.cs:6244-6245),
/// Up (the menu, :6246), Space (fire, :6354) and A (super gun, :6355), the pressed edge of P (pause, :6610) and the
/// pressed edge of Q (skip the title, :6618), and the menu's pressed edges of Down (:6273), Enter (:6300) and any key at
/// all (the KeyDown of any key, :6238); the game-over pressed edges of Escape (:6219, :6358) and Backspace (:6381), and
/// the characters typed this frame (the KeyPress of name entry, :6604, :6637-6653), null when none.
/// <see cref="ThrustPressed"/>/<see cref="ThrustHeld"/> are Left Ctrl: thrust (2009's Up, :6246-6248, :6373; moved to
/// Left Ctrl by decision 2026-11-11 for keyboards that ghost Up + Space + Left). Left Ctrl is thrust only: it is not
/// Up, not a typed character and not part of AnyPressed.
/// </summary>
public readonly record struct KeyboardFrame(
    bool LeftPressed,
    bool LeftHeld,
    bool RightPressed,
    bool RightHeld,
    bool UpPressed,
    bool UpHeld,
    bool SpacePressed,
    bool SpaceHeld,
    bool APressed,
    bool AHeld,
    bool PPressed,
    bool QPressed = false,
    bool DownPressed = false,
    bool EnterPressed = false,
    bool AnyPressed = false,
    bool EscapePressed = false,
    bool BackspacePressed = false,
    string? Typed = null,
    bool ThrustPressed = false,
    bool ThrustHeld = false);

/// <summary>
/// The game keys one step sees: each of Left/Right/Up/Space/A is "held now, or pressed since the last step" (a tap
/// shorter than a step is not lost); <see cref="PausePressed"/> is the latched edge of P (frmSuitShoot.cs:6610) and
/// <see cref="QPressed"/> the latched edge of Q (the title skip, frmSuitShoot.cs:6618); the menu's KeyDown edges
/// <see cref="UpPressed"/> (:6246), <see cref="DownPressed"/> (:6273), <see cref="EnterPressed"/> (:6300) and
/// <see cref="AnyPressed"/> (any key went down, :6238); the game-over edges <see cref="EscapePressed"/> (:6219, :6358)
/// and <see cref="BackspacePressed"/> (:6381); each edge lives for exactly one step. <see cref="Typed"/> is every
/// character typed since the last step, in order (name entry, :6637-6653), null when none. <see cref="Thrust"/> is
/// Left Ctrl held or pressed since the last step: the game's THRUST (2009's Up, :6246-6248; decision 2026-11-11).
/// </summary>
public readonly record struct KeyboardState(
    bool Left, bool Right, bool Up, bool Space, bool A, bool PausePressed, bool QPressed = false,
    bool UpPressed = false, bool DownPressed = false, bool EnterPressed = false, bool AnyPressed = false,
    bool EscapePressed = false, bool BackspacePressed = false, string? Typed = null, bool Thrust = false);

/// <summary>
/// What one engine frame reports for the mouse: this frame's edges, the held state, the position in game pixels (the
/// real mouse is mapped from window pixels through <see cref="WindowLayout"/> first; 300×510, top-left origin, y down)
/// and whether the mouse is over the game picture (false in the letterbox bars); plus the frame's game keys.
/// </summary>
public readonly record struct FrameInput(
    bool LeftPressed,
    bool LeftReleased,
    bool LeftHeld,
    bool RightPressed,
    bool RightReleased,
    bool RightHeld,
    Vector2 MousePosition,
    bool MouseOverWindow = false,
    KeyboardFrame Keys = default);

/// <summary>
/// The input one fixed step sees: the pressed/released flags live for exactly one step. <see cref="MousePosition"/> is
/// in game pixels (300×510, top-left origin, y down), the game's own coordinates. <see cref="Keys"/> are the game keys.
/// </summary>
public readonly record struct StepInputState(
    bool LeftPressed,
    bool LeftReleased,
    bool LeftHeld,
    bool RightPressed,
    bool RightReleased,
    bool RightHeld,
    Vector2 MousePosition,
    bool MouseOverWindow = false,
    KeyboardState Keys = default);

/// <summary>
/// Per-step input latch. Each frame ORs its pressed/released edges into the latch and overwrites the held flags, the
/// position and the over-window flag; the first step that runs consumes the edges. An edge seen in a frame that runs no
/// step is kept for the next step; in a frame that runs two steps only the first sees it. Pure: no yak2d types.
/// </summary>
public sealed class StepInput
{
    /// <summary>Where a scripted click is released: the picture centre, in game pixels (300×510, top-left origin).</summary>
    public static readonly Vector2 AutoclickPosition = new(CoordinateHelper.HalfWidth, CoordinateHelper.HalfHeight);

    private readonly HashSet<int> _autoclick;
    private readonly Dictionary<int, List<InputScriptEvent>> _script = new();

    private bool _leftPressed;
    private bool _leftReleased;
    private bool _rightPressed;
    private bool _rightReleased;
    private bool _leftHeld;
    private bool _rightHeld;
    private Vector2 _mouse;
    private bool _overWindow;

    // Game keys: pressed edges latch until a step consumes them; held flags are overwritten each frame (as the mouse).
    private bool _keyLeftPressed;
    private bool _keyRightPressed;
    private bool _keyUpPressed;
    private bool _keyThrustPressed; // Left Ctrl (decision 2026-11-11; 2009's Up, :6246-6248)
    private bool _keySpacePressed;
    private bool _keyAPressed;
    private bool _keyPPressed;
    private bool _keyQPressed; // frmSuitShoot.cs:6618 (q skips the title)
    private bool _keyDownPressed; // frmSuitShoot.cs:6273 (menu selection)
    private bool _keyEnterPressed; // frmSuitShoot.cs:6300 (menu choice)
    private bool _keyAnyPressed; // frmSuitShoot.cs:6238 (any KeyDown leaves the instructions and the high scores)
    private bool _keyEscapePressed; // frmSuitShoot.cs:6219, :6358 (quit at the table; kill every suit)
    private bool _keyBackspacePressed; // frmSuitShoot.cs:6381 (name entry)
    private readonly System.Text.StringBuilder _typed = new(); // frmSuitShoot.cs:6604, :6644 (name entry KeyPress)
    private bool _keyLeftHeld;
    private bool _keyRightHeld;
    private bool _keyUpHeld;
    private bool _keyThrustHeld;
    private bool _keySpaceHeld;
    private bool _keyAHeld;

    // SUITSHOOT_INPUT_SCRIPT state: held from a scripted press until a scripted release; the position from the first move.
    private bool _scriptHeld;
    private bool _scriptPositionActive;
    private Vector2 _scriptPosition;

    /// <param name="autoclickTicks">
    /// Steps (numbered by the tick they complete, as FrameCapture counts) that report a scripted left release at the
    /// window centre (SUITSHOOT_AUTOCLICK_TICKS).
    /// </param>
    /// <param name="script">
    /// Scripted events (SUITSHOOT_INPUT_SCRIPT, <see cref="InputScriptSettings"/>), on the steps numbered the same way.
    /// </param>
    public StepInput(IReadOnlyCollection<int> autoclickTicks, IReadOnlyList<InputScriptEvent> script)
    {
        _autoclick = [.. autoclickTicks];
        foreach (var e in script)
        {
            if (!_script.TryGetValue(e.Tick, out var list))
            {
                list = [];
                _script[e.Tick] = list;
            }

            list.Add(e);
        }
    }

    public StepInput(IReadOnlyCollection<int> autoclickTicks)
        : this(autoclickTicks, [])
    {
    }

    public StepInput()
        : this([])
    {
    }

    /// <summary>Records one engine frame's input.</summary>
    public void Frame(FrameInput f)
    {
        _leftPressed |= f.LeftPressed;
        _leftReleased |= f.LeftReleased;
        _rightPressed |= f.RightPressed;
        _rightReleased |= f.RightReleased;
        _leftHeld = f.LeftHeld;
        _rightHeld = f.RightHeld;
        _mouse = f.MousePosition;
        _overWindow = f.MouseOverWindow;

        var k = f.Keys;
        _keyLeftPressed |= k.LeftPressed;
        _keyRightPressed |= k.RightPressed;
        _keyUpPressed |= k.UpPressed;
        _keyThrustPressed |= k.ThrustPressed;
        _keySpacePressed |= k.SpacePressed;
        _keyAPressed |= k.APressed;
        _keyPPressed |= k.PPressed;
        _keyQPressed |= k.QPressed;
        _keyDownPressed |= k.DownPressed;
        _keyEnterPressed |= k.EnterPressed;
        _keyAnyPressed |= k.AnyPressed;
        _keyEscapePressed |= k.EscapePressed;
        _keyBackspacePressed |= k.BackspacePressed;
        if (k.Typed is not null) _typed.Append(k.Typed);
        _keyLeftHeld = k.LeftHeld;
        _keyRightHeld = k.RightHeld;
        _keyUpHeld = k.UpHeld;
        _keyThrustHeld = k.ThrustHeld;
        _keySpaceHeld = k.SpaceHeld;
        _keyAHeld = k.AHeld;
    }

    /// <summary>
    /// The input for the step that completes tick <paramref name="stepTick"/>. Clears the pressed/released latch;
    /// held flags, position and over-window persist.
    /// </summary>
    public StepInputState Consume(int stepTick)
    {
        var keys = new KeyboardState(
            Left: _keyLeftPressed || _keyLeftHeld,
            Right: _keyRightPressed || _keyRightHeld,
            Up: _keyUpPressed || _keyUpHeld,
            Space: _keySpacePressed || _keySpaceHeld,
            A: _keyAPressed || _keyAHeld,
            PausePressed: _keyPPressed,
            QPressed: _keyQPressed,
            UpPressed: _keyUpPressed,
            DownPressed: _keyDownPressed,
            EnterPressed: _keyEnterPressed,
            // Any key edge of the step counts, whether the frame reported AnyPressed itself or only a named key; a typed
            // character is a KeyDown too (:6238).
            AnyPressed: _keyAnyPressed || _keyLeftPressed || _keyRightPressed || _keyUpPressed || _keySpacePressed
                || _keyAPressed || _keyPPressed || _keyQPressed || _keyDownPressed || _keyEnterPressed
                || _keyEscapePressed || _keyBackspacePressed || _typed.Length > 0,
            EscapePressed: _keyEscapePressed,
            BackspacePressed: _keyBackspacePressed,
            Typed: _typed.Length > 0 ? _typed.ToString() : null,
            // Left Ctrl is not in AnyPressed: the port's any-key is the named keys and typed characters, as before.
            Thrust: _keyThrustPressed || _keyThrustHeld);
        var state = new StepInputState(
            _leftPressed, _leftReleased, _leftHeld, _rightPressed, _rightReleased, _rightHeld, _mouse, _overWindow, keys);
        _leftPressed = false;
        _leftReleased = false;
        _rightPressed = false;
        _rightReleased = false;
        _keyLeftPressed = false;
        _keyRightPressed = false;
        _keyUpPressed = false;
        _keyThrustPressed = false;
        _keySpacePressed = false;
        _keyAPressed = false;
        _keyPPressed = false;
        _keyQPressed = false;
        _keyDownPressed = false;
        _keyEnterPressed = false;
        _keyAnyPressed = false;
        _keyEscapePressed = false;
        _keyBackspacePressed = false;
        _typed.Clear();

        if (_autoclick.Contains(stepTick))
        {
            state = state with { LeftReleased = true, MousePosition = AutoclickPosition };
        }

        if (_script.TryGetValue(stepTick, out var events))
        {
            foreach (var e in events)
            {
                switch (e.Kind)
                {
                    case InputScriptKind.Press:
                        state = state with { LeftPressed = true };
                        _scriptHeld = true;
                        break;
                    case InputScriptKind.Release:
                        state = state with { LeftReleased = true };
                        _scriptHeld = false;
                        break;
                    case InputScriptKind.Move:
                        _scriptPosition = e.Position;
                        _scriptPositionActive = true;
                        break;
                }
            }
        }

        // From the first scripted move on, the scripted position is reported with the mouse over the window; before
        // it, the real mouse.
        if (_scriptPositionActive)
        {
            state = state with { MousePosition = _scriptPosition, MouseOverWindow = true };
        }

        if (_scriptHeld)
        {
            state = state with { LeftHeld = true };
        }

        return state;
    }
}
