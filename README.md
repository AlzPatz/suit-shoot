# Suit Shoot

Reviving some old rotten code.

Suit Shoot was a silly game I made when I got distracted halfway through making the original poker odds calculator,
circa 2009.

Originally C#, WinForms and GDI for graphics. Now ported to the Yak2D graphics framework.

Includes some cool music by MistaMerlin: [boxsie.co.uk](https://boxsie.co.uk/) · [GitHub](https://github.com/boxsie)

## Controls

Keyboard and mouse options:

| Key / button | Action |
|---|---|
| Left / Right arrow keys (or the mouse) | Move the ship |
| Space / left mouse button | Fire |
| Left Ctrl / right mouse button | Thrust |
| A | Fire the "super gun" |
| P | Pause |

## Screenshots

<table>
  <tr>
    <td align="center"><img src="docs/screenshots/menu.png" width="200" alt="Main menu"><br>Main menu</td>
    <td align="center"><img src="docs/screenshots/action.png" width="200" alt="Wave Ten: shooting into a storm of suits"><br>Wave Ten: shooting into a storm of suits</td>
    <td align="center"><img src="docs/screenshots/thrust.png" width="200" alt="Thrusting, weapon upgraded"><br>Thrusting, weapon upgraded</td>
    <td align="center"><img src="docs/screenshots/explosion.png" width="200" alt="Game over: the ship goes up"><br>Game over: the ship goes up</td>
  </tr>
</table>

## Build and check

Building needs the .NET 10 SDK.

Build and run the tests:

```
dotnet test SuitShoot.slnx -p:NuGetAudit=false
```

Play:

```
dotnet run --project src/SuitShoot -c Release
```

## Assets

`assets/` holds the 2009 art (straight-alpha PNGs, described by `assets/manifest.json` from the art asset) and music
(`assets/audio/*.wav`). The build copies it to the output folder as `assets/**`. `assets/fonts/` holds the 2009 text
fonts as BMFont files (`.fnt` plus one page PNG each, Arial as Liberation Sans and Xirod), with their licences in
`assets/fonts/licences/`. The eight game-size sets have 256×256 pages; their `_x2`…`_x6` window-resolution sets
(baked at 2–6× the game size, antialiased) have 256–1024 px pages, the side given by each `.fnt`'s `scaleW`.

## License

The code and the 2009 art are MIT-licensed (see [LICENSE](LICENSE)). The rest is licensed separately:

- Xirod is CC0 (`assets/fonts/licences/Xirod-CC0.txt`).
- Liberation Sans stands in for the 2009 Arial, under the SIL Open Font License 1.1
  (`assets/fonts/licences/LiberationSans-LICENSE.txt`).
- The music (`assets/audio/`) is by MistaMerlin and is not covered by the MIT licence; all rights stay with him.
- `original/FastRandom.cs` is Colin Green's (2005), kept as it was found.

## Developer notes

Building, environment switches and porting notes are in [docs/DEVELOPING.md](docs/DEVELOPING.md).
