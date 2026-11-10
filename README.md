# Suit Shoot

A port of the 2009 WinForms game Suit Shoot to C# on [Yak2D](https://www.nuget.org/packages/Yak2D) (with MiniAudioEx
for audio). The game starts on the title and runs the whole 2009 loop: title → menu → game → game over → name entry →
high-score table → retry or back to the title. Q skips the title; in the menu Up/Down and Enter choose Start, High
Scores or Exit. In play the ship is steered with the arrow keys (Up thrusts), Space fires and A fires the super gun, or
with the mouse (the ship follows the mouse X, left button fires, right button thrusts). P pauses. Esc destroys every
suit on screen, as in 2009. After game over a score that makes the table asks for a name (up to 9 characters,
Backspace deletes, Enter confirms); at the table Enter retries and Esc or Q returns to the title. The high-score table
is `HScore.ppp`, written beside the executable.

## Build and check

From the repo root (works offline once the pinned packages are in the local NuGet cache):

```
dotnet test SuitShoot.slnx -p:NuGetAudit=false
```

`-p:NuGetAudit=false` only silences a transitive advisory warning.

## Run

```
dotnet run --project src/SuitShoot
```

The app can be started from any directory: it switches to its own output folder first, because Yak2D resolves its
asset folders against the current directory. Without a working audio device the game runs silent and prints one
`audio unavailable: …` line to stderr.

## Assets

`assets/` holds the 2009 art (straight-alpha PNGs, described by `assets/manifest.json` from the art asset) and music
(`assets/audio/*.wav`). The build copies it to the output folder as `assets/**`. `assets/fonts/` holds the 2009 text
fonts as BMFont files (`.fnt` plus one 256×256 page PNG each, Arial as Liberation Sans and Xirod), with their licences
in `assets/fonts/licences/`.

## Window

- The game draws a 300×510 logical screen (the 2009 300×450 play area plus its 60 px bottom bar), with top-left,
  y-down coordinates as in 2009.
- The picture is scaled "sharp bilinear": a nearest-pixel whole-number upscale, then a bilinear fit into a centred
  viewport with black bars.
- The window opens at 2× (600×1020) when that fits the monitor's usable area (leaving 64 px for the title bar),
  otherwise at the largest whole multiple that fits, at least 1×.
- The window is resizable, with a minimum size of 300×510.
- F11 or Alt+Enter toggles borderless fullscreen; Esc leaves it. Nothing is remembered between runs.

## Environment variables

| Variable | Value | Effect |
|---|---|---|
| `SUITSHOOT_SHOT_DIR` | a directory | Turns frame capture on; PNGs are written there (the directory is created). |
| `SUITSHOOT_SHOT_TICKS` | `t1,t2,…` | The fixed steps to capture: `<dir>/tick_<N>.png` is the 300×510 offscreen picture after N steps. Bad entries are ignored. No step runs while a listed tick waits for its read-back. |
| `SUITSHOOT_SHOT_EXIT` | `1` | Exit once every listed tick has been written. |
| `SUITSHOOT_AUTOCLICK_TICKS` | `t1,t2,…` | A left-button release at the window centre (game px 150, 255) on each listed step. |
| `SUITSHOOT_INPUT_SCRIPT` | `tick:press\|release\|move=X/Y,…` | A scripted mouse track, e.g. `91:move=150/400,100:press,160:release`. Positions are in 300×510 game pixels, top-left origin. From the first move on, the scripted position replaces the real mouse. |
| `SUITSHOOT_DEBUG` | `1` exactly | Shows the 2009 FPS counter in the top bar and turns on the 2009 debug keys (see "Debug keys", decision O1). The game starts on the title either way (the smoke screen is no longer shown). Any other value is off. |

**Check mode:** setting any of `SUITSHOOT_SHOT_DIR`, `SUITSHOOT_SHOT_TICKS`, `SUITSHOOT_SHOT_EXIT`,
`SUITSHOOT_AUTOCLICK_TICKS` or `SUITSHOOT_INPUT_SCRIPT` to a non-empty value keeps the window at 1× (300×510) and
turns the fullscreen keys off. `SUITSHOOT_DEBUG` does not.

Example: capture the picture after 60 and 120 steps, then exit:

```
SUITSHOOT_SHOT_DIR=/tmp/suitshoot-shots SUITSHOOT_SHOT_TICKS=60,120 SUITSHOOT_SHOT_EXIT=1 dotnet run --project src/SuitShoot
```

## Debug keys

The 2009 build shipped its test keys live. In the port they work only in play and only with `SUITSHOOT_DEBUG=1`
(exactly `1`, decision O1). Each key is the typed character, read through the same key-down mapping as name entry, so
it is the lower-case letter (Shift+T types `T`, not `t`, as in 2009); `-` is the minus key. `+` has no key in the
port's typed-key table yet (the Yak2D key name for it is not confirmed), so it cannot be typed from a real keyboard;
the screen handles a typed `+` as 2009 did. While a high-score name is being entered the keys type into the name and
do nothing else, except `i` and `n`, which 2009 kept outside that branch. Without the flag `p` only pauses; with it `p`
also sets the 2009 `boolMoveLevel` flag, which 2009 never read, so nothing more visible happens.

| Key | 2009 effect | Line |
|---|---|---|
| `t` | Shows a test flashing message at the screen centre (grey, `fontBottomBorder`, 1500 ms) | `frmSuitShoot.cs:6660-6677` |
| `k` | Toggles `ExhaustParticle.EXHAUSTFOLLOWSSHIP` | `frmSuitShoot.cs:6679-6683` |
| `o` | Spawns a SUPERWEAPON power-up at (150, -100) if fewer than 4 are out | `frmSuitShoot.cs:6685-6693` |
| `f` | Starts a fade, flipping the direction between in and out | `frmSuitShoot.cs:6695-6713` |
| `d` | Kills the player (`PlayerALIVE = false`) | `frmSuitShoot.cs:6715` |
| `j` | Jumps to the title screen | `frmSuitShoot.cs:6716` |
| `w` | Sets health to 0 (the player dies on that step and the game is over) | `frmSuitShoot.cs:6717` |
| `r` | Revives the player (`PlayerALIVE = true`, explosion frame 0) | `frmSuitShoot.cs:6718-6722` |
| `+` | Raises the power level (BLUE → RED → YELLOW, max 2); no key types `+` yet, see above | `frmSuitShoot.cs:6724-6729` |
| `-` | Lowers the power level (min BLUE 0) | `frmSuitShoot.cs:6731-6736` |
| `q` | Cycles the gun type SINGLE → DOUBLE → TRIPLE → SINGLE (on the title `q` goes to the menu, `frmSuitShoot.cs:6618`, whatever the flag) | `frmSuitShoot.cs:6738-6754` |
| `p` | Sets `boolMoveLevel` (never read, so no stage change); `p` also pauses, whatever the flag (`frmSuitShoot.cs:6608-6614`) | `frmSuitShoot.cs:6756` |
| `i` | Plays `Test.wav` (`test` in the SoundTable) | `frmSuitShoot.cs:6606` |
| `n` | Toggles `boolAA` (anti-aliasing); no visible effect, the port has no AA setting | `frmSuitShoot.cs:6625-6635` |

## Porting notes

- **The debug keys read the same typed characters as name entry** (2009's `KeyPress`), so they follow the key-down
  mapping below.

- **High-score name entry uses key-down mapping, not a text-input event.** 2009 read typed characters from the WinForms
  `KeyPress` event. The port reads Yak2D's per-frame key queries (`WasKeyPressedThisFrame`, `IsKeyCurrentlyPressed`)
  and maps the key-down of a letter (upper case while either Shift is held), a digit or `-` `.` `,` (`_` `>` `<` with
  Shift) to that character. Other keys type nothing, and Space types nothing (2009 removed a typed space again).
  Whether a held key repeats depends on Yak2D's key-pressed query.
- Backspace removes one character. Enter confirms a name only when it is not empty.
- 2009's `KeyPress` also appended the control characters of Enter, Backspace and Space, which its `KeyUp` then removed
  again. Those side effects are not reproduced: in 2009 Enter on an empty name confirmed an empty name (and the
  validation code then divided by zero), and Backspace at a full 9-character name removed two characters.
- Esc in play destroys every suit, as in 2009, and in borderless fullscreen the same press also leaves fullscreen.
- 2009 quirk, kept: a score that would only take 10th place does not make the table (the position must be below 10).
