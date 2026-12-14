# Development

Cross-platform (Linux + Windows) Steam library utility written in C# / .NET 10 with Avalonia 12.

## Layout

- `src/SteamLibraryFixer.Core` — VDF lexer/parser/writer, Steam path resolution, manifest model, compatibility tool lookup, image cache, safety helpers, maintenance operations.
- `src/SteamLibraryFixer.Desktop` — Avalonia UI (responsive capsule grid, search/filter/sort, details, dialogs, guides).
- `tests/SteamLibraryFixer.Core.Tests` — xUnit tests and fixtures.
- `SteamLibraryFixer.slnx` — solution file.
- `docs/` — guides and graphics. `docs/assets/` holds banner, social preview, architecture and UI mockup.

## Features

- Game grid with capsule previews, quality-first: cached high-res capsule → web 600x900_2x capsule → local Steam cache high-res → web store capsule (616x353 from Steam store page) → local low-res → web header fallback → app icon placeholder only when nothing else exists.
- Responsive grid: card widths fill available space, heights at 2:3 ratio, size selector (Small / Medium / Large).
- Linux: "Show Proton/Runtime" toggle, compatibility tool read from `config/config.vdf` (`CompatToolMapping`).
- Search by name/App ID; single merged storage selector (Windows drive letters, Linux mount points/partitions; defaults to All storage); Show non-game filter (soundtracks/software heuristics in AppClassifier); sort by name, App ID, size, library.
- Consistent corner radii via App.axaml styles (buttons/inputs 6, cards/list items 10, images 8-10).
- **Fix Download State** — `StateFlags=4`, zero download/update counters, normalize `StagingFolder`, remove partial `steamapps/downloading/<appid>`.
- **Force Move to Library** — free-space preflight (game + caches), copies game files/manifest/shadercache/downloading, updates `StagingFolder` and `libraryfolders.vdf`; deletes source after commit.
- **Force Move Staging** — copies `steamapps/downloading/<appid>` and `steamapps/temp/<appid>` to target library and sets `StagingFolder`; leaves shader cache untouched.
- **Browse Files**, **Verify Files in Steam** (`steam://validate/<appid>`), **Restore Manifest Backup**, **Audit Library**.
- Space info in details panel; warns when target free space is below game size.
- Steam-running guard (fails closed), path containment validation, temp-copy+verify+rename, rollback on failure, atomic VDF/config writes, original `.bak` + rotated backups.
- First-run disclaimer notice, About dialog with GitHub profile and dependency licenses, in-app guides.
- Steam path and notice acceptance in platform config (`steamlibraryfixer/config.properties`).

## Build, test, run

Requires .NET SDK 10+.

```bash
dotnet build
dotnet test
dotnet run --project src/SteamLibraryFixer.Desktop
```

Publish small framework-dependent builds (one executable per platform, no PDBs, ~30 MB, requires .NET 10 runtime). Single-file settings live in the Desktop project file; native libraries are bundled and extracted on first run:

```bash
dotnet publish src/SteamLibraryFixer.Desktop -c Release -r linux-x64 --self-contained false -p:DebugType=None -p:DebugSymbols=false -o publish/linux-x64
dotnet publish src/SteamLibraryFixer.Desktop -c Release -r win-x64 --self-contained false -p:DebugType=None -p:DebugSymbols=false -o publish/win-x64
```

For a self-contained bundle, switch to `--self-contained true` (~105 MB, no runtime install required).

## CI

`.github/workflows/build.yml` builds and tests on Ubuntu and Windows, uploads artifacts, and creates GitHub Release assets on `v*` tags.
