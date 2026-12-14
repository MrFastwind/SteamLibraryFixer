# Guides — In a Nutshell

The same guides are available inside the app via the **Guide** button.

## Usage — in a nutshell

1. Close Steam before repairing or moving anything.
2. On first launch, accept the notice. The app detects your Steam folder, or choose it with **Change Path...**.
3. Browse the grid. Search by game name or App ID.
4. Narrow the list with the Storage selector (default All storage; Windows uses drive letters, Linux uses mount points) and Sort dropdown. Use Show non-game for soundtracks/software. Card size controls grid density; cards fill the available width.
5. Click a card to open details and actions on the right.
6. Pick a target library in the dropdown (free space is shown per library).

### Actions

- **Fix Download State** — resets a stuck download to installed: `StateFlags=4`, zeroes download/update counters, removes partial `downloading/<appid>` folders.
- **Force Move to Library** — copies game files, manifest, shader cache, and partial download to the target library, then updates `StagingFolder` and `libraryfolders.vdf`. Source data is removed only after metadata is written.
- **Force Move Staging** — for when Steam chooses a different library to stage an update: copies staged update files (`steamapps/downloading/<appid>` and `steamapps/temp/<appid>`) to the target library and sets `StagingFolder`. Shader cache is not moved.
- **Browse Files** — opens the game install folder (or manifest folder) in the file manager.
- **Verify Files in Steam** — opens `steam://validate/<appid>`.
- **Restore Manifest Backup** — restores the newest manifest backup.
- **Audit Library** — checks missing libraries, `appid` mismatches, missing game folders, invalid `StagingFolder`, orphaned folders, stale partial downloads, duplicate entries, and free space.

### Linux

- **Show Proton/Runtime** reveals Proton and Steam Linux Runtime entries (hidden by default).
- The configured compatibility tool is shown in game details.

### Backups

Every modified manifest and `libraryfolders.vdf` gets a `.bak` file plus timestamped `.bak.*` copies in the same folder (10 rotated copies kept). Restore before edits are unique `.pre-restore.bak.*` files.

## Fix problems — in a nutshell

| Problem | Fix |
|---|---|
| Steam is running / action refused | Close Steam completely, then retry. |
| Game shows "not installed" after manual move | Audit Library. Move with Force Move to Library, start Steam, then Verify Files in Steam. Keep the old folder until Steam recognizes it. |
| Stuck download / "Download incomplete" | Close Steam, click Fix Download State, start Steam, verify files. |
| Move fails: not enough free space | Details panel shows game size vs target free space (orange warning if target is smaller). Free space on target or choose another library; copy + staging files/caches need full size free. |
| Move fails: target already exists | Remove the stale target folder/manifest/cache or choose another library. The app never overwrites an existing target. |
| "Unsafe installdir" in audit | Manifest `installdir` is empty or escapes `steamapps/common`. Do not move automatically; repair the manifest or let Steam revalidate. |
| Restore a bad edit | Use Restore Manifest Backup. For `libraryfolders.vdf`, copy `libraryfolders.vdf.bak` (or `.bak.*`) back to `config/` while Steam is closed. |
| No preview images | App checks local `appcache/librarycache`, then downloads 600x900 capsules from Steam's CDN into local app data (`steamlibraryfixer/cache/capsules`). Offline shows "No preview". |
| Wrong free space shown | Free space comes from each library's real mount point, including separate Linux mounts. Refresh after mounting/unmounting. |
| Steam path not found | Change Path... and select the folder containing `steam`/`steam.sh` (Linux), `steam.exe` (Windows), or `Steam.app` (macOS). |

General safety: review the dry-run plan, close Steam, keep independent backups of saves and important data. Software is provided without warranty; see the first-run notice and `LICENSE`.
