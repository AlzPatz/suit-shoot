# Suit Shoot

Reviving some old rotten code.

Suit Shoot was a silly game I made when I got distracted half way through making the original poker odds calculator circa 2009.

Originally C#, WinForms and GDI for graphics. Ported to yak2d graphics framework.

Includes some cool music by MistaMerlin : (boxsie.co.uk)[https://boxsie.co.uk/] : (github)[https://github.com/boxsie]

## Controls

Keyboard and mouse options

Left / Right Arrow Keys -> Move Ship (or mouse)
Space / Left Mouse Button -> Fire
Left Ctrl / Right Mouse Button -> Thrust
A -> Fire "super gun"
P -> Pause

## Build and check

Building needs the .NET 10 SDK 

## Assets

`assets/` holds the 2009 art (straight-alpha PNGs, described by `assets/manifest.json` from the art asset) and music
(`assets/audio/*.wav`). The build copies it to the output folder as `assets/**`. `assets/fonts/` holds the 2009 text
fonts as BMFont files (`.fnt` plus one page PNG each, Arial as Liberation Sans and Xirod), with their licences in
`assets/fonts/licences/`. The eight game-size sets have 256×256 pages; their `_x2`…`_x6` window-resolution sets
(baked at 2–6× the game size, antialiased) have 256–1024 px pages, the side given by each `.fnt`'s `scaleW`.

## License

- MIT
- Xirod is CC0 (`assets/fonts/licences/Xirod-CC0.txt`).
- Liberation Sans stands in for the 2009 Arial, under the SIL Open Font License 1.1
  (`assets/fonts/licences/LiberationSans-LICENSE.txt`).
