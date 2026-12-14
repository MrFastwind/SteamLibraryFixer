<p align="center">
  <img src="docs/assets/banner.svg" alt="Steam Library Fixer banner" width="100%">
</p>

<p align="center">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-66c0f2?style=flat-square" alt="MIT License"></a>
  <a href="https://dotnet.microsoft.com/"><img src="https://img.shields.io/badge/.NET-10-512bd4?style=flat-square&logo=dotnet&logoColor=white" alt=".NET 10"></a>
  <a href="https://avaloniaui.net/"><img src="https://img.shields.io/badge/Avalonia-12-8b5cf6?style=flat-square" alt="Avalonia 12"></a>
  <img src="https://img.shields.io/badge/platform-Linux%20%7C%20Windows-2a475e?style=flat-square" alt="Linux and Windows">
  <a href="https://github.com/MrFastwind/SteamLibraryFixer/actions/workflows/build.yml"><img src="https://github.com/MrFastwind/SteamLibraryFixer/actions/workflows/build.yml/badge.svg" alt="Build"></a>
</p>

<p align="center">
  <b>Inspect Steam libraries, repair game manifests, move installations safely, and fix update staging — from one clean desktop app.</b>
</p>

---

## Why this exists

Steam hides most of its library bookkeeping in VDF/ACF text files. When a download gets stuck, an update is staged on the wrong disk, a game folder is moved manually, or a manifest points somewhere odd, the client can show a game as "not installed" or refuse to move it. Steam Library Fixer gives you a clear view of what is on disk and safe, reversible actions to fix it.

- **Safe by design** — Steam-running guard, dry-run plans, path validation, atomic writes, `.bak` + rotated backups, copy-verify-rename, rollback on failure.
- **Fast to use** — capsule grid, live search, library/storage filters, sorting, per-game actions.
- **Linux aware** — Proton/runtime toggle, per-game compatibility tool, correct free space per mount point.

<p align="center">
  <img src="docs/assets/ui-mockup.png" alt="Steam Library Fixer UI" width="92%">
</p>

## Features

| Area | What you get |
|---|---|
| **Library view** | Responsive game grid with capsule previews; card height follows 2:3 ratio and cards fill the window. |
| **Images** | Quality-first chain: cached 600x900 capsule → web 600x900_2x capsule → local Steam `appcache/librarycache` high-res → web store capsule (`capsule_616x353.jpg` from Steam store page) → local low-res → web header → app icon placeholder only as last fallback. |
| **Search & filters** | Live search by name or App ID; one unified storage selector (Windows drive letters, Linux mount points/partitions) defaulting to **All storage**; **Show non-game** (soundtracks/software) checkbox; sort by Name, App ID, Size, or Library; Small / Medium / Large card size; consistent rounded corners across cards, buttons, inputs, and dialogs. |
| **Linux extras** | `Show Proton/Runtime` toggle (hidden by default); compatibility tool read from `config/config.vdf` (`CompatToolMapping`). |
| **Space info** | Target library dropdown shows real free space per mount point. Details panel warns in orange when target free space < game size. |
| **Application icon** | Custom gear-and-wrench icon in the window title/taskbar, top bar, About/notice/guide dialogs, Windows executable, and Linux desktop entry. |

### Actions

| Action | Description |
|---|---|
| **Fix Download State** | Resets stuck download/update state: `StateFlags=4`, zeroes counters, normalizes `StagingFolder`, removes partial `steamapps/downloading/<appid>`. |
| **Force Move to Library** | Preflights free space and conflicts, copies game files, manifest, shader cache, and partial downloads to another library, updates `StagingFolder` + `libraryfolders.vdf`, then removes source. |
| **Force Move Staging** | For when Steam chose the wrong library for an update: moves staged update files (`steamapps/downloading/<appid>` and `steamapps/temp/<appid>`) and sets `StagingFolder`. Shader cache stays untouched. |
| **Browse Files** | Opens the game install folder (or manifest folder) in your file manager. |
| **Verify Files in Steam** | Opens `steam://validate/<appid>` to let Steam revalidate game files. |
| **Restore Manifest Backup** | Restores the newest manifest backup; current file kept as `.pre-restore.bak.<timestamp>`. |
| **Audit Library** | Reports missing library paths, `appid`/filename mismatches, missing game folders, invalid `StagingFolder`, orphaned folders, stale partial downloads, duplicate entries, unsafe `installdir`, and free space. |

<p align="center">
  <img src="docs/assets/architecture.png" alt="Architecture diagram" width="92%">
</p>

## Quick start

### Download

Grab the latest archive from [GitHub Releases](https://github.com/MrFastwind/SteamLibraryFixer/releases):

- **Linux x64** — `SteamLibraryFixer-linux-x64.tar.gz` (includes `steamlibraryfixer.png` and `steamlibraryfixer.desktop` for menu/desktop integration)
- **Windows x64** — `SteamLibraryFixer-win-x64.zip`

Releases are small **framework-dependent** builds (no PDBs, ~25 MB) and require the **.NET 10 Desktop Runtime** (Windows) / **.NET 10 Runtime** (Linux). On Linux, mark executable if required: `chmod +x SteamLibraryFixer.Desktop`. To add a desktop shortcut, copy `steamlibraryfixer.png` to `~/.local/share/icons/hicolor/256x256/apps/` and `steamlibraryfixer.desktop` to `~/.local/share/applications/`.

Prefer a self-contained build (bundles the runtime, ~105 MB, no runtime install required)? Publish with `--self-contained true`; commands below include both variants.

### Build from source

Requires [.NET SDK 10](https://dotnet.microsoft.com/).

```bash
git clone https://github.com/MrFastwind/SteamLibraryFixer.git
cd SteamLibraryFixer
dotnet build
dotnet test
dotnet run --project src/SteamLibraryFixer.Desktop
```

Publish your own small framework-dependent builds (default CI, no PDBs). Each one is a single executable — no folder of DLLs — that needs the .NET 10 runtime installed:

```bash
dotnet publish src/SteamLibraryFixer.Desktop -c Release -r linux-x64 --self-contained false -p:DebugType=None -p:DebugSymbols=false -o publish/linux-x64
dotnet publish src/SteamLibraryFixer.Desktop -c Release -r win-x64 --self-contained false -p:DebugType=None -p:DebugSymbols=false -o publish/win-x64
```

Self-contained builds (still a single executable, no runtime install needed, ~105 MB):

```bash
dotnet publish src/SteamLibraryFixer.Desktop -c Release -r linux-x64 --self-contained true -p:DebugType=None -p:DebugSymbols=false -o publish/linux-x64-selfcontained
dotnet publish src/SteamLibraryFixer.Desktop -c Release -r win-x64 --self-contained true -p:DebugType=None -p:DebugSymbols=false -o publish/win-x64-selfcontained
```

## Usage in 20 seconds

1. **Close Steam** before repairing or moving anything.
2. Accept the first-run notice. The app finds your Steam folder, or pick it with **Change Path...**.
3. Search or filter to find a game, click its card, pick a target library on the right.
4. Review the dry-run plan, then apply the action.

Full guides live in the app under **Guide**, and in [`docs/GUIDES.md`](docs/GUIDES.md) (usage + troubleshooting in a nutshell).

## Safety model

- **Never touch files while Steam runs** — operations refuse to start; process detection fails closed.
- **Manifest `installdir` containment** — empty, rooted, or `..` paths are rejected and flagged by Audit.
- **No blind deletes** — moves copy to a unique temp directory, verify file count/sizes, rename into place, and delete source only after metadata commits. Failures roll back target copies.
- **Atomic writes** — `.acf`, `libraryfolders.vdf`, and config are written to a temp file, flushed, validated, then atomically replaced.
- **Backups** — original `.bak` is preserved; timestamped `.bak.*` copies are rotated (10 kept).
- **Free-space preflight** — moves are blocked with exact requirement/free values when the target cannot fit the game.

> **Disclaimer:** Steam Library Fixer is free software provided **"AS IS"**, without warranty. It modifies local Steam files and can move/delete game data. Use at your own risk and keep independent backups of important data and saves. See the first-run notice, [`LICENSE`](LICENSE), and [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md). Steam is a trademark of Valve Corporation; this project is not affiliated with or endorsed by Valve.

## Project structure

```
SteamLibraryFixer/
├── src/
│   ├── SteamLibraryFixer.Core/        # VDF parser/writer, Steam resolver, operations, safety
│   └── SteamLibraryFixer.Desktop/     # Avalonia UI, dialogs, view models, assets/icon
├── tests/
│   └── SteamLibraryFixer.Core.Tests/  # xUnit tests + VDF fixtures
├── docs/
│   ├── GUIDES.md                      # In-a-nutshell usage and troubleshooting
│   ├── DEVELOPMENT.md                 # Developer reference
│   └── assets/                        # Banner, social preview, architecture, UI mockup
├── packaging/steamlibraryfixer.desktop # Linux desktop entry
├── .github/workflows/build.yml        # CI matrix + tag release automation
├── SteamLibraryFixer.slnx
├── LICENSE
└── THIRD-PARTY-NOTICES.md
```

## GitHub automation

`build.yml` runs on every push, pull request, and manual dispatch:

1. Matrix **Ubuntu + Windows**, .NET 10.
2. Restore, Release build, xUnit tests (TRX artifact).
3. Single-file framework-dependent publish for `linux-x64` and `win-x64` (no PDBs, ~30 MB).
4. Upload build artifacts.
5. On `v*` tags: create/update a GitHub Release with packaged archives.

## Dependencies & license

Licensed under the **MIT License** — compatible with all dependencies:

| Dependency | Version | License |
|---|---|---|
| .NET Runtime | 10.0 | MIT |
| Avalonia / Desktop / Fluent / Fonts.Inter | 12.2.1 | MIT |
| Inter font | bundled | SIL OFL 1.1 |
| xUnit / xunit.runner.visualstudio | 2.9.3 / 3.1.4 | Apache-2.0 |
| coverlet.collector / Microsoft.NET.Test.Sdk | 6.0.4 / 17.14.1 | MIT |

Full attribution in [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md).

## Author

**MrFastwind** — [GitHub profile](https://github.com/MrFastwind)

---

<p align="center">
  <sub>Built with .NET 10 and Avalonia 12 · Icon and repository graphics made for this project</sub>
</p>
