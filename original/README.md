# original/: the 2009 Suit Shoot source (reference only)

This folder holds the original **Suit Shoot**, a 2D shooter written in C# WinForms (.NET 3.5, Visual Studio 2008)
in early 2009. It shipped inside **Pat's Poker Pal**, a poker odds program. Only Suit Shoot's own files are here.
The poker form, odds engine, hand ranker and hand namer are left out.

**This is reference only. Nothing here is built.** No project in this repo includes it, and it has no `.csproj`.
`src/` is a faithful port of this code to Yak2D. Port tickets and code comments cite it as `frmSuitShoot.cs:<line>`.

## Where it came from

Copied byte for byte from the operator's read-only archive, then de-sweared (see below):

```
~/Documents/old_code/old_code/Coding/OldCode/Programming/Pats Poker Pal/PatsPokerPalLite - Send To Dan/PatsPokerPalLite/
```

- The code and art are dated **8 March 2009**. This is the "Send To Dan" build, the newest Suit Shoot, and it starts
  straight into the game.
- `frmSuitShoot.cs` has 7,799 lines. The archive copy's md5 is `8299b507d60cc820caa0c086ed6d468f`; this one differs only
  by the de-swearing.
- `Music/happy.wav` and `Music/git.wav` come from that folder's `bin/Debug/`. Identical copies (same md5) are in
  `SuitShoot Port/Previous Builds/Original Version/`.
- The source files keep their original bytes: UTF-8 with BOM (except `FastRandom.cs`, which has none) and CRLF line endings.
  Line numbers quoted anywhere in the port refer to these files.
- **De-sweared (2026-11-14):** swear words in comments, the `t` test key's message and one high-score name were
  replaced with asterisks of the same length, and one brush variable was renamed to `grey`. No line was added or
  removed, so every line number still matches. `HScore.ppp`'s first entry is now `****yeh` with its validation code
  recomputed (353133), so the table still loads. Nothing else was changed.

## What's here

| Path | What it is |
|---|---|
| `frmSuitShoot.cs` | The whole game: game loop, title, menu, stages, AI, drawing, input, and six helper classes |
| `frmSuitShoot.Designer.cs`, `frmSuitShoot.resx` | Form setup. The `.resx` holds only the form's heart icon and an unused, hidden 300×60 bar image |
| `HighScoreTable.cs`, `HScore.ppp` | High-score file reader/writer with its checksum, and the sample table from the source folder (10 entries from 2009) |
| `FlashingTextDisplay.cs` | Timed flashing on-screen messages |
| `FastRandom.cs` | Colin Green's xorshift RNG (2005, third party). The poker form used it too; this is the same file |
| `Program.cs` | Entry point: `Application.Run(new frmSuitShoot())` |
| `Bitmaps/` | The 52 BMPs the game loads, as embedded resources, in the original folder layout |
| `WAVS/Test.wav` | Embedded test sound, played only by the debug key `i` |
| `Music/happy.wav`, `Music/git.wav` | Title/menu loop and in-game loop |

## Things that tie it to Pat's Poker Pal

The game code never calls any poker code. Compiled on its own, with only these six `.cs` files against .NET Framework
4.8 reference assemblies at C# 3, it builds with no errors. The remaining ties are names and layout:

- **Namespace `PatsPokerPal`.** Every `.cs` file is in it.
- **Embedded resource names** such as `PatsPokerPal.Bitmaps.TitleScreen.MM.bmp` (`frmSuitShoot.cs:984-1070`) and
  `PatsPokerPal.WAVS.Test.wav` (`:28`). These came from the poker project's `RootNamespace` and its `EmbeddedResource`
  list. The project file isn't included here. To rebuild, each file under `Bitmaps/` and `WAVS/` is embedded with the
  name `PatsPokerPal.` + its path with `/` replaced by `.`.
- **Files beside the exe.** `happy.wav`, `git.wav` and `HScore.ppp` were read from `Application.StartupPath` (`:29`, `:30`, `:40`).
  The music is kept here under `Music/`.
- **How the poker program opened it.** `Program.cs` in this build starts the game directly. In the poker-first builds,
  the poker form's game button did `new frmSuitShoot().Show()` (in `frmPPP.cs`, `btnGame_Click`) and checked the game's
  public `ALIVE` field (`frmSuitShoot.cs:25`) to reopen it. That is the only link, and it runs from poker to game.
- **Assembly name.** The 2009 exe was `PatsPokerPal.exe`, with assembly title "PatsPokerPalLite".

## Not included

The poker files (`frmPPP.*`, `HandNamer.cs`, `PokerHandRanker.cs`, `Properties/*`), the poker project and solution files,
build output (`bin/`, `obj/`, exes, pdbs, `.suo`, `.user`), and two BMPs the game never loads (`ShipLargeHit.bmp`, `Stars.bmp`).

## Licensing (what's known)

- **Code and art:** written by AlzPatz in 2009. Exceptions: `FastRandom.cs` is by Colin Green (2005)
  and carries no licence text. The origin of the ship and explosion sprites is not recorded.
- **Music:** `happy.wav` and `git.wav` carry no metadata. The title screen shows an "MM / mistamerlin" logo
  (`Bitmaps/TitleScreen/MM.bmp`), and a 2009 music file in the same build folder is tagged "Engineer: MistaMerlin". That
  points to MistaMerlin as the music's maker. Who MistaMerlin is, and the music's terms, are not recorded here.
- **Fonts:** the game draws with Arial and Xirod, which are installed system fonts and not part of this folder. Xirod (Typodermic) has been
  CC0 since 2024. Some title bitmaps have Xirod-style lettering baked into the art.
