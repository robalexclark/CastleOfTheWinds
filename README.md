# Castle of the Winds

**[Download the development preview](https://github.com/robalexclark/CastleOfTheWinds/releases/tag/v0.1.0-preview.1)** · [Report a problem](https://github.com/robalexclark/CastleOfTheWinds/issues) · [Credits](CREDITS.md)

Explore the northern pass, trade in the village and descend into the dungeons in two versions of Rick Saada’s *Castle of the Winds*. Both use the same C# simulation. **You need your own English Windows copies of CASTLE1.EXE and CASTLE2.EXE.**

![Northkeep village, with the hero outside the shops](docs/village.png)

| Classic | Northkeep 3D |
| --- | --- |
| ![Classic village map](docs/classic.png) | ![Northkeep dungeon combat](docs/hit.png) |
| Original 2D graphics, Windows-style panels and turn-based controls in your local browser. | A rotating tactical camera, 3D environments, equipment slots, context menus and a spellbook. |
| [Windows x64](https://github.com/robalexclark/CastleOfTheWinds/releases/download/v0.1.0-preview.1/Classic-win-x64.zip) · [Linux x64](https://github.com/robalexclark/CastleOfTheWinds/releases/download/v0.1.0-preview.1/Classic-linux-x64.tar.gz) | [Windows x64](https://github.com/robalexclark/CastleOfTheWinds/releases/download/v0.1.0-preview.1/Northkeep-win-x64.zip) · [Linux x64](https://github.com/robalexclark/CastleOfTheWinds/releases/download/v0.1.0-preview.1/Northkeep-linux-x64.tar.gz) · [macOS universal](https://github.com/robalexclark/CastleOfTheWinds/releases/download/v0.1.0-preview.1/Northkeep-macOS-universal.zip) |

## Start playing

1. Download one player archive above. The GitHub source archives are for development. Extract the entire folder to a writable location. The runtime is included.
2. **Classic** — Open `CastleOfTheWinds.exe` or run `./CastleOfTheWinds` on Linux. Paste each original file’s full path into the terminal when prompted. Keep it open and visit [Episode I](http://127.0.0.1:5080/play.html) or [Episode II](http://127.0.0.1:5080/episode-two.html) in Firefox. Press F1 for help.
3. **Northkeep** — Open Northkeep.exe, Northkeep.app or run `./Northkeep.x86_64`. Select the two files when prompted. Choose **New campaign**. Click to walk, right-click for actions, turn with Q/E and open inventory with I. [Full controls](Desktop/README.md)
4. Leave the game files in place. The clients remember their locations and read them locally. If a file is rejected, check the [supported versions](docs/development.md).

Both Linux builds are tested locally. Windows and macOS builds are cross-built and inspected, with native testing still needed. The builds are unsigned and your operating system may block them.

## How far can I play?

This is an **unfinished, unofficial preview**. You can create a hero, buy equipment, learn spells, fight monsters and explore both episodes. Northkeep supports transferring a victorious Act I hero into Act II. The automated tests use prepared saves for later encounters.

A complete playthrough on one build remains unverified. Some encounters, item effects and transitions can stop progress. Keep backup saves. Classic downloads saves through the browser. Northkeep uses a local checkpoint that F5 replaces and F9 reloads.

![Northkeep equipment and inventory](docs/inventory.png)

## Where the project is going

- Reproduce remaining campaign routes in the original game and compare their results with the shared engine.
- Extend combat, item and dungeon coverage where the simulation stops.
- Improve Northkeep’s visual variety and test the desktop previews on more machines.

When reporting a problem, include the client, operating system, episode, floor, steps and any error text. Check screenshots and saves for personal information before sharing.

[Developer setup and checks](docs/development.md) · [Classic technical notes](CastleOfTheWinds/README.md) · [Progress log](CastleOfTheWinds/INTEGRATION_STATUS.md) · [Recovery methods](CastleOfTheWinds/analysis/README.md)

The current builds and source tree exclude the original executables and Windows environment. Older public commits retain historical files. No licence is currently granted for the project’s own code.
