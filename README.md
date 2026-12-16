# Zero Hour Mod Menu

Pick a mod, press Play. A small Windows program for Command & Conquer Generals: Zero Hour (Steam version).

![The mod menu](screenshot.png)

## What it does

- Starts TheSuperHackers community version (`generalszh.exe`) with the mod you pick, or the original game if you tick the box.
- Adds mods from a zip, 7z, rar or `.big` file, or a folder. You can also drag them onto the window.
- Copies your Steam Workshop maps to where the community version can find them, and removes them when you unsubscribe.
- Puts the "Fresh Menus" mod on top of any other mod with one tick box.
- Some mods bring their own computer opponent. The game's own loose script files would override it, so the menu renames those while you play and puts them back afterwards.

## How to use it

1. Install Zero Hour on Steam.
2. Copy the [community version](https://github.com/TheSuperHackers/GeneralsGameCode/releases) into the game folder.
3. Put `Zero Hour Mod Menu.exe` in the same folder, next to `generalszh.exe`.
4. To open it from Steam, set the game's Launch Options to the full path of the program in quote marks, then a space, then `%command%`.

Mods go in `Documents\Command and Conquer Generals Zero Hour Data\Mods`, one folder each.

Keys: up and down choose a mod, Enter plays, Tab moves between buttons, Escape closes a panel.

## Changing it

| File | What it is |
|---|---|
| `ZeroHourModMenu.cs` | The whole program, in C# |
| `art.py` | Draws the frame, buttons and glow into `art/` |
| `Test.cs` | Checks adding mods, Workshop maps and putting files back |
| `build.sh` | Builds the program and the tests on Linux with Mono |

Run the tests with `mono test.exe <empty folder> <any .big file holding Data\Scripts>`.

`art.py` needs Python with `cairocffi`, `opencv-python-headless`, `numpy` and `pillow`, and the fonts in `fonts/` and `art/` installed.

## Not included

No Zero Hour or mod files are in here. This is a fan project and is not connected to Electronic Arts. The Barlow and Saira Stencil One fonts are under the SIL Open Font License; see `licences/`.
