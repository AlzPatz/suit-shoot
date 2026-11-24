# Suit Shoot

[Legacy Code Ported to Yak2D (which is also hand crafted old school style ... archaic) with the lovely LLM minds helping port and connect with ease]

Suit Shoot was a silly game made when i got distracted half way through making the original poker pal :)

AI Gen bits below:

A port of the 2009 WinForms game Suit Shoot to C# on [Yak2D](https://www.nuget.org/packages/Yak2D) (with MiniAudioEx
for audio). The game starts on the title and runs the whole 2009 loop: title → menu → game → game over → name entry →
high-score table → retry or back to the title.

## Controls

Keyboard and mouse, as in 2009, except that thrust is Left Ctrl (see "Porting notes"):

| Where | Input | Effect | 2009 line |
|---|---|---|---|
| Title | `Q` | Skips the title sequence and goes to the menu | `frmSuitShoot.cs:6618` |
| Menu | Up / Down | Choose Start, High Scores or Exit (wraps round) | `frmSuitShoot.cs:6246-6297` |
| Menu | Enter | Confirm the choice | `frmSuitShoot.cs:6300` |
| Menu | any key | Leaves the high-score view and the instruction screen | `frmSuitShoot.cs:6238-6241` |
| Play | Left / Right | Steer the ship | `frmSuitShoot.cs:6244-6245` |
| Play | Left Ctrl | Thrust (2009 used Up; Up does nothing in play) | `frmSuitShoot.cs:6246-6248`, `:6373` |
| Play | Space | Fire | `frmSuitShoot.cs:6354` |
| Play | `A` | Fire the super gun | `frmSuitShoot.cs:6355` |
| Play | mouse move | The ship follows the mouse X | `frmSuitShoot.cs:6761-6780` |
| Play | left button | Fire | `frmSuitShoot.cs:6782-6796` |
| Play | right button | Thrust | `frmSuitShoot.cs:6782-6796` |
| Play | `P` | Pause / resume | `frmSuitShoot.cs:6610` |
| Play | Esc | Destroys every suit on screen, only with `SUITSHOOT_DEBUG=1` (a 2009 test key, see "Debug keys") | `frmSuitShoot.cs:6356-6364` |
| Name entry | letters, digits, `-` `.` `,` | Type the high-score name (up to 9 characters, see "Porting notes") | `frmSuitShoot.cs:6637-6654` |
| Name entry | Backspace / Enter | Delete one character / confirm a non-empty name | `frmSuitShoot.cs:6381`, `:6390` |
| High-score table after a game | Enter | Retry | `frmSuitShoot.cs:6227` |
| High-score table after a game | Esc or `Q` | Back to the title | `frmSuitShoot.cs:6219` |
| Anywhere | F11 or Alt+Enter / Esc | Toggle borderless fullscreen / leave it (port only, see "Window") | |

## Build and check

Building needs the .NET 10 SDK (package `dotnet-sdk-10.0`). From the repo root (works offline once the pinned
packages are in the local NuGet cache):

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

## Install

A framework-dependent Linux release (no runtime bundled). Build it from the repo root:

```
bash packaging/publish.sh [outdir]
```

- The default `outdir` is `dist/suit-shoot` in the repo (ignored by git). The script works from any current directory
  and prints `published <outdir>` last.
- It empties `outdir` first, but only when the folder is empty or holds the `.suitshoot-release` marker an earlier run
  wrote. It refuses (exit 2, nothing deleted) `/`, your home folder and any other non-empty folder.
- It runs `dotnet publish` on `src/SuitShoot/SuitShoot.csproj` in Release with no RID, keeps only the `linux-*`
  native libraries, and makes the launcher and install script executable.

Then add the per-user menu entry (no root needed):

```
bash dist/suit-shoot/install-desktop.sh
```

It writes `suit-shoot.desktop` into `${XDG_DATA_HOME:-$HOME/.local/share}/applications`, pointing at the release folder it
sits in; run it again after moving the folder. `bash dist/suit-shoot/install-desktop.sh --uninstall` removes the entry.

Running needs the .NET 10 runtime (package `dotnet-runtime-10.0`; on Fedora `sudo dnf install dotnet-runtime-10.0`).
The launcher `suit-shoot` in the release folder can also be run directly or symlinked onto your `PATH`; it resolves the
link and starts `SuitShoot.dll`. The menu icon is `suit-shoot.png`, a copy of `assets/images/ShipLarge.png`.

## High scores

The table is `HScore.ppp` beside `SuitShoot.dll`, as 2009 kept it beside the exe (`frmSuitShoot.cs:40`): in a release
it is in the release folder, in a dev build in the output folder (`src/SuitShoot/bin/<config>/net10.0`). It is created
as a blank table on first use, rewritten blank when its validation codes don't match (a tampered file), and written
after every score that makes the table, so the folder must be writable. The format is the 2009 one: CRLF text, the
count on the first line, then one `NAME SCORE CODE` line per entry.

## Assets

`assets/` holds the 2009 art (straight-alpha PNGs, described by `assets/manifest.json` from the art asset) and music
(`assets/audio/*.wav`). The build copies it to the output folder as `assets/**`. `assets/fonts/` holds the 2009 text
fonts as BMFont files (`.fnt` plus one page PNG each, Arial as Liberation Sans and Xirod), with their licences in
`assets/fonts/licences/`. The eight game-size sets have 256×256 pages; their `_x2`…`_x6` window-resolution sets
(baked at 2–6× the game size, antialiased) have 256–1024 px pages, the side given by each `.fnt`'s `scaleW`.

## Window

- The game draws a 300×510 logical screen (the 2009 300×450 play area plus its 60 px bottom bar), with top-left,
  y-down coordinates as in 2009.
- The stage is rendered at K × 300×510, where K is the letterbox scale rounded up (1–6). Text is drawn from the
  matching per-K antialiased font set at one texel per K× pixel, and the K× picture is fitted bilinear into a
  centred viewport with black bars. Layout and text measurement stay in 300×510 game pixels.
- The window opens at the largest whole multiple of 300×510 that fits the monitor's usable area, after 64 px for
  the title bar, with no upper cap; at least 1× (300×510). For example, a 2880×1750 usable area gives 3× (900×1530)
  and a 1920×1080 one gives 1×.
- The window is resizable, with a minimum size of 300×510.
- F11 or Alt+Enter toggles borderless fullscreen; Esc leaves it. Nothing is remembered between runs.

## Environment variables

| Variable | Value | Effect |
|---|---|---|
| `SUITSHOOT_SHOT_DIR` | a directory | Turns frame capture on; PNGs are written there (the directory is created). |
| `SUITSHOOT_SHOT_TICKS` | `t1,t2,…` | The fixed steps to capture: `<dir>/tick_<N>.png` is the 300×510 picture after N steps (check mode keeps the window at 1×, so the shot is the 300×510 scene). Bad entries are ignored. No step runs while a listed tick waits for its read-back. |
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
| `Esc` | Kills every enemy suit (a KeyDown key, in play). Without the flag Esc still leaves fullscreen and quits from the game-over table (`frmSuitShoot.cs:6219-6231`) | `frmSuitShoot.cs:6356-6364` |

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
- Esc in play destroys every suit, as in 2009, only with `SUITSHOOT_DEBUG=1` (decision O1); in borderless fullscreen
  Esc leaves fullscreen whatever the flag.
- **Deviation: thrust moved from Up to Left Ctrl** for keyboards that ghost Up + Space + Left (decision 2026-11-11).
  Left Ctrl thrusts while held, as Up did in 2009 (`frmSuitShoot.cs:6246-6248`, `:6373`); Up only moves the menu
  selection. Left Ctrl does nothing outside play: it does not move the menu selection, type a name character or count
  as the menu's "any key".
- 2009 quirk, kept: a score that would only take 10th place does not make the table (the position must be below 10).
- **Deviation: the engine exhaust is clearly longer under thrust.** `tailextensionscalefactor` in
  `src/SuitShoot/Game/ExhaustParticle.cs` is raised from 2009's 0.00055 (`frmSuitShoot.cs:7677`) to 0.0015. At full
  speed (270) a centre particle now travels about 77 px instead of about 41 px; idle stays at about 20 px. The 2009
  colours are kept (red→yellow idle, blue→green while thrusting).
- **Deviation: the music fades between screens, where 2009 cut hard.** On menu Start, happy.wav fades out over 500 ms
  and then stops (2009: `HP.Stop()`, `frmSuitShoot.cs:2466`); git.wav fades in from 0 over 1000 ms (`:1736`). Back at
  the title, git.wav fades out over 500 ms and happy.wav fades in over 1000 ms (`:2547`, `:2618`). git.wav is levelled
  down to volume 0.5 (about −6 dB), as it is about 10 dB louder than happy.wav; happy.wav stays at 1.0
  (`SoundTable.GitTargetVolume`, `HappyTargetVolume`).
- **Deviation: the ship's centre reaches x 0..300** (2009 walled it at 21..272, `frmSuitShoot.cs:6455-6463`), so
  suits spawned near the edges (`rnd(5, 295)`) can be shot (decision 2026-11-11). The wall bounce (`−PlayerXSpeed/2`)
  is kept, and the ship draws half off-screen at a wall. The mouse reaches both walls: the letterbox's left column maps
  to 0, and its right column (game x 299..300, as x 300 itself is past the picture) is taken as 300
  (`PlayerXMinimum`/`PlayerXMaximum` in `GameConstants`, `GameScreen.RightEdgeToWall`).

## Credits and licences

- The game, its art and its music are the author's own 2009 work.
- Xirod is CC0 (`assets/fonts/licences/Xirod-CC0.txt`).
- Liberation Sans stands in for the 2009 Arial, under the SIL Open Font License 1.1
  (`assets/fonts/licences/LiberationSans-LICENSE.txt`).
