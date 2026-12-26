# Athena's Armor Set Search for MH4U / MH4G

Cross-platform desktop port of [Athena's Armor Set Search](https://github.com/AthenaADP/MH4U-ASS) (commit `4837fe4`). The original Windows C++/CLI WinForms program is rewritten in C# on .NET 8 with Avalonia 11.3 so it can run on Linux, Windows, and macOS.

The search algorithm, armor and skill data, charm generation tables, save-file charm import, languages, and user-facing tools follow the original program. Game values come from the original `Data` files.

This repository is a fork of the original project. The `master` branch keeps the original C++/CLI history. The Avalonia port is on `feat/avalonia-port`, with that work committed on top of original master commit `4837fe40248eef5fea71a2eeabb31e0fd915ab69`.

## Changes from the original

### Platform and project layout

- The Windows C++/CLI WinForms application is rewritten as a C# solution:
  - `src/Mh4uAss.Core` — data loading, search, charm generation, save import
  - `src/Mh4uAss.App` — Avalonia desktop UI
  - `tests/Mh4uAss.Tests` — data, search, charm-import, and portable-feature tests
- The UI uses Avalonia Fluent styling, a results `DataGrid`, native file pickers, and packaged assets so the same build runs on Linux, Windows, and macOS.
- Original `Data`, language packs, `LICENSE`, and `credits.txt` are kept. Armor preview PNGs were restored from the original repository history (commit `36c468f`); later original commits had removed those images.

### Search and data

- Quick search, advanced search, charm modes, relic gear, skill help, options, sorting, and result filters follow the original program.
- Charm generation still uses the original tables and RNG (`n * 176 % 65363`, reverse `n * 7799 % 65363`).
- Save import still decrypts MH4U (`0x13E00` bytes) and MH4G (`0x13DF8` bytes) equipment boxes and reads charm type `0x06`.
- Settings stay in `settings.cfg` version 8, including the last searched skills and the previous result list.

### Features restored in this port

- **Armor preview.** Selecting a result composites the original male or female armor PNGs in the original draw order.
- **Ctrl+F find.** Find searches the current result details. The original dialog searched one results text box.
- **Previous search results.** Opening the app, or loading a `.ass` file, restores the saved solutions.
- **Charm table lookup.** Right-click a charm to see which tables can generate it.
- **One-skill charm locations.** MH4U left the one-skill table walk commented out and marked most tables `64000+`. This port runs that full search and counts a generated charm only when it actually contains the requested skill at enough points and slots.
- **Clipboard copy.** The original Ping/Dex path copied the selected name and then returned. This port does the same clipboard copy from the result context menu.

### Results grid

- Results are shown in a grid with Helm, Torso, Arms, Waist, Legs, Charm, Def, and Spare columns, plus a details pane for decorations, spare slots, extra skills, and the armor preview.
- Columns are wide enough for names such as `Diablos Vambraces Z`. At a normal window size, Charm, Def, and Spare are reached by horizontal scrolling.
- The Charm column shows the charm name. When **Use slotted charms** can satisfy the query from armor slots alone, the original search reduces the unused charm away; those rows show `---`, matching the original result text, which omitted the charm line.

### Left out

- Starting `MH3G Dex` / `MH3U Dex` and posting `user32` messages. Those steps need Windows executables. The reachable original behavior was the clipboard copy, which is ported.
- The last five head pieces (Craftsman's Specs, Amplifeathers, Hawkeye Earring, Sword Saint Earring, Barrage Earring) have no preview PNGs in the historical image set. The original preview skipped missing files the same way.

### Other differences

- Saved relic pieces use a `100000` index offset so they restore from excavated gear instead of the static armor list.
- The result context menu uses submenus for copy and charm-table lookup.

## Features

- Quick search and advanced search with per-piece armor and decoration selection
- Seven skill slots with tag filters and related-skill filtering
- Blademaster / Gunner, male / female, HR, village rank, and weapon slots
- Charm modes: no charms, my charms, slotted charms, one-skill charms, two-skill charms
- Charm manager, charm import from MH4U / MH4G saves and `mycharms.txt`
- Relic / excavated equipment manager
- Skill help with descriptions and armor lists
- Languages: Deutsch, English, Español, Français, Italiano, Japanese
- Result sorting and filtering by charm and extra skill
- Original options: bad skills, arena, event armor, Japanese DLC, lower-tier armor, gunner helms, excavated gear, spare slots, decoration names, alphabetical skills, required points, max results
- Armor preview images, Ctrl+F find, charm table lookup, and restore of previous search results
- Right-click result rows to copy armor, decoration, material, and charm names

## Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- A desktop session (the app is a GUI)

## Linux (Manjaro)

```bash
sudo pacman -S dotnet-sdk
git clone https://github.com/FluxMaster/MH4U-ASS.git
cd MH4U-ASS
git checkout feat/avalonia-port
dotnet restore Mh4uAss.sln
dotnet build Mh4uAss.sln -c Release
dotnet test tests/Mh4uAss.Tests/Mh4uAss.Tests.csproj -c Release
dotnet run --project src/Mh4uAss.App/Mh4uAss.App.csproj -c Release
```

If the window does not appear, confirm that a graphical session is running and that `DISPLAY` or `WAYLAND_DISPLAY` is set.

## Windows

1. Install the .NET 8 SDK.
2. Open a terminal in the repository folder.
3. Run:

```bat
git clone https://github.com/FluxMaster/MH4U-ASS.git
cd MH4U-ASS
git checkout feat/avalonia-port
dotnet restore Mh4uAss.sln
dotnet build Mh4uAss.sln -c Release
dotnet test tests\Mh4uAss.Tests\Mh4uAss.Tests.csproj -c Release
dotnet run --project src\Mh4uAss.App\Mh4uAss.App.csproj -c Release
```

You can also open `Mh4uAss.sln` in Visual Studio 2022 and start `Mh4uAss.App`.

## macOS

```bash
brew install --cask dotnet-sdk
git clone https://github.com/FluxMaster/MH4U-ASS.git
cd MH4U-ASS
git checkout feat/avalonia-port
dotnet restore Mh4uAss.sln
dotnet build Mh4uAss.sln -c Release
dotnet test tests/Mh4uAss.Tests/Mh4uAss.Tests.csproj -c Release
dotnet run --project src/Mh4uAss.App/Mh4uAss.App.csproj -c Release
```

On Apple Silicon, use the ARM64 .NET 8 SDK. On Intel Macs, use the x64 SDK.

## Using the app

1. Choose Blademaster or Gunner, gender, HR, village rank, and weapon slots.
2. Pick up to seven skills. Use the filter boxes to narrow the skill lists.
3. Choose a charm mode. Manage personal charms and relic gear from the buttons under the charm list.
4. Click **Quick Search**, or **Advanced Search** to enable or disable individual armor pieces and decorations.
5. Sort and filter the result grid, then select a row to see decorations, spare slots, extra skills, and the armor preview.
6. Press Ctrl+F to find text in the current results. Right-click a result to copy item names or look up charm tables.

Charm import accepts a decrypted or encrypted MH4U save (`0x13E00` bytes) or MH4G save (`0x13DF8` bytes), or a `mycharms.txt` file. Personal charms are stored in `Data/mycharms.txt`. Relic gear is stored in `Data/mygear.txt`. Settings and the previous search results are stored in `settings.cfg`.

## Project layout

- `src/Mh4uAss.Core` — data loading, search, charm generation, save import
- `src/Mh4uAss.App` — Avalonia desktop UI
- `tests/Mh4uAss.Tests` — data, search, charm-import, and portable-feature tests
- `Data` — original Athena ASS data, language packs, and restored armor preview images
- `LICENSE` and `credits.txt` — original MIT license and attribution

## Attribution

Original program, data, and icon: AthenaADP, MIT License, copyright 2017. See `LICENSE` and `credits.txt`.

This repository is a separate port of that program. It is not the original GitHub project.
