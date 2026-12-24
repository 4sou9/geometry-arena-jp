# Third-party components

The MIT licence in [LICENSE](LICENSE) covers this mod's code and translation only.
The components below are licensed separately.

## Noto Sans JP

The installer embeds two static instances cut from the Noto Sans JP variable font published by
Google Fonts, renamed to **Noto Sans JP GA** because they are modified. The modifications are:

- instanced at weight 400 and weight 700, since the variable font's default instance is Thin
- vertical metrics overwritten to match the Source Han Sans CN the game embeds, so that Unity keeps
  the line height the game was laid out with

Noto Sans JP is © 2014-2021 Adobe, with Reserved Font Name 'Source', and is licensed under the
SIL Open Font License, Version 1.1. The full licence text is in [fonts/OFL.txt](fonts/OFL.txt).
The reserved name is not used by the renamed instances.

`fonts/build_fonts.py` reproduces the instances from a fixed commit of the Google Fonts repository.

## Mono.Cecil

The installer uses [Mono.Cecil](https://github.com/jbevain/cecil) to add the loader calls to the
game assembly. Mono.Cecil is © Jb Evain and licensed under the MIT licence.

## Geometry Arena

Geometry Arena is a game by 011 Games. This mod is unofficial and unaffiliated. No file from the
game is redistributed here: the installer edits the copy already on the player's disk, keeping a
backup of everything it touches.
