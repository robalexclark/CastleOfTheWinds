# Developer setup

Use master for shared engine and Classic work. Merge master into experimental/desktop-3d for Northkeep development. Integrate tested desktop changes back into master. Neither branch needs a second copy of the simulation.

The repository includes substantial recovery evidence. For a smaller history use a shallow clone. Players only need the release packages.

## Game data

For development, put the English Windows originals in these ignored locations, relative to the checkout. The first-launch pickers in player builds check these SHA-256 identities.

| File | SHA-256 |
|---|---|
| castwind/castle1/CASTLE1.EXE | `e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0` |
| castwind/castle2/CASTLE2.EXE | `a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e` |

## Private builds without the original EXEs at runtime

On Linux, install the tools and export templates below plus `zip`, then run `Tools/build-local`. It reads the two originals above once during packaging. Pass a different `castwind` directory as the first argument if needed. The five builds go into `archives/local`.

Keep `episode1.cotw` and `episode2.cotw` beside the executable or beside the macOS app bundle. Both clients verify the packs before loading them. To add them to a compatible local build, run `dotnet run --project Tools/GameData -- castwind /path/to/build`.

The packs contain original resources and binary segments used by the engine. Keep them and the packed builds private. Use clean output directories for public releases, which still ask players for the originals.

## Build and test

Use .NET 10, Python 3, Node.js and Godot 4.6.1 .NET. From the repository root run `./check-public` for clean builds, engine comparison, setup cancellation and browser control tests. This is the public CI check. It needs no original data files.

With the local originals, run `dotnet run --project CastleOfTheWinds` or open Desktop/Game/project.godot in the Godot .NET editor. For the Linux scripts, extract the Godot editor under ~/.local/opt/cotw with its original directory name. Install matching export templates for packaging.

Run `Desktop/check-engine` for simulation and save parity. Follow the [Northkeep checks](../Desktop/README.md) for campaign and camera tests. To exercise setup with the real game files still in their ignored locations, use:

```sh
XDG_DATA_HOME="$(mktemp -d)" COTW_ROOT="$(mktemp -d)" Desktop/run --headless --script ../Checks/setup.gd
```

For full research validation use the [analysis environment](../CastleOfTheWinds/analysis/README.md). Some native tests read local Windows 3.1 files including WINDOWS/SYSTEM/KRNL386.EXE and GDI.EXE. Keep that environment private. Regenerate the large ignored fixture with `python CastleOfTheWinds/analysis/check_episode_two_level_seven_southwest_fifth_movement.py` in the analysis environment. Run the following from a clean tree with those prerequisites:

```sh
cd CastleOfTheWinds
analysis/venv/bin/python analysis/validate_recovery.py --suite all
```

The [technical notes](../CastleOfTheWinds/README.md) describe Classic publishing. Desktop/export creates Northkeep builds. Keep PLAY.txt, credits and runtime notices with each package. Ship neither locally supplied game files nor research fixtures.
