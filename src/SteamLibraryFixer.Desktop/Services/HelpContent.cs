namespace SteamLibraryFixer.Desktop.Services;

public sealed record DependencyInfo(string Name, string Version, string License, string Url);

/// <summary>Static text for the first-run notice, About dialog, and in-app guides.</summary>
public static class HelpContent
{
    public const string AppName = "Steam Library Fixer";
    public const string Version = "1.0.0";
    public const string Author = "MrFastwind";
    public const string RepositoryUrl = "https://github.com/MrFastwind/SteamLibraryFixer";
    public const string LicenseName = "MIT License";

    public static readonly IReadOnlyList<DependencyInfo> Dependencies = new[]
    {
        new DependencyInfo(".NET Runtime", "10.0", "MIT", "https://github.com/dotnet/runtime/blob/main/LICENSE.TXT"),
        new DependencyInfo("Avalonia", "12.2.1", "MIT", "https://github.com/AvaloniaUI/Avalonia/blob/master/licence.md"),
        new DependencyInfo("Avalonia.Desktop", "12.2.1", "MIT", "https://github.com/AvaloniaUI/Avalonia/blob/master/licence.md"),
        new DependencyInfo("Avalonia.Themes.Fluent", "12.2.1", "MIT", "https://github.com/AvaloniaUI/Avalonia/blob/master/licence.md"),
        new DependencyInfo("Inter font (Avalonia.Fonts.Inter)", "12.2.1 / SIL OFL 1.1", "SIL OFL 1.1", "https://github.com/rsms/inter/blob/master/LICENSE.txt"),
        new DependencyInfo("xUnit", "2.9.3 (tests only)", "Apache-2.0", "https://github.com/xunit/xunit/blob/main/LICENSE"),
        new DependencyInfo("xUnit runner (visualstudio)", "3.1.4 (tests only)", "Apache-2.0", "https://github.com/xunit/visualstudio.xunit/blob/main/LICENSE"),
        new DependencyInfo("coverlet.collector", "6.0.4 (tests only)", "MIT", "https://github.com/coverlet-coverage/coverlet/blob/master/LICENSE"),
        new DependencyInfo("Microsoft.NET.Test.Sdk", "17.14.1 (tests only)", "MIT", "https://github.com/microsoft/vstest/blob/main/LICENSE")
    };

    public const string Disclaimer = """
        DISCLAIMER AND LIMITATION OF LIABILITY

        Steam Library Fixer is free, open-source software provided "AS IS", without warranty of any kind, express or implied, including but not limited to the warranties of merchantability, fitness for a particular purpose, and non-infringement.

        The application reads and modifies local Steam files, including app manifest files (appmanifest_*.acf), libraryfolders.vdf, and config.vdf, and can copy, move, or delete game data, shader caches, and partial download folders. These operations are performed entirely at your own risk.

        To the maximum extent permitted by applicable law, the author and contributors shall not be liable for any claim, damages, or other liability, whether in an action of contract, tort, or otherwise, arising from, out of, or in connection with the software or the use or other dealings in the software. This includes, without limitation, loss of game data, lost downloads, corrupted manifests, broken installations, loss of saves, or any other direct, indirect, incidental, special, consequential, or punitive damages.

        Before using any repair or move operation:
        - Close the Steam client completely.
        - Keep independent backups of important game data and saves.
        - Review the dry-run plan shown in each confirmation dialog.

        The application creates .bak backups before modifying manifests and libraryfolders.vdf, but backups are not a substitute for your own backups. Steam and all game titles are trademarks of Valve Corporation and their respective owners. This project is not affiliated with or endorsed by Valve Corporation.

        By clicking "I Understand and Accept" you acknowledge that you have read this notice and agree to use the software at your own risk.
        """;

    public const string UsageGuide = """
        USAGE — IN A NUTSHELL

        1. Close Steam before repairing or moving anything.
        2. On first launch the app detects your Steam folder (or choose it with "Change Path...").
        3. Browse the grid. Use the search box for a game name or App ID.
        4. Narrow the list with the Storage selector (default All storage; Windows drive letters, Linux mount points) and Sort dropdown. Card size controls grid density. Toggle "Show non-game" to reveal soundtracks/software.
        5. Click a card to open its details and action buttons on the right.
        6. Choose a target library in the dropdown (free space is shown for each library). The details panel warns when the target disk has less free space than the game size, and moves are refused if space is insufficient.

        ACTIONS
        - Fix Download State: resets a stuck download to installed (StateFlags=4, zero counters, removes partial downloading folder).
        - Force Move to Library: copies game files, manifest, shader cache, and partial download to the target library; updates libraryfolders.vdf. Source data is removed only after metadata is written.
        - Force Move Staging: for when Steam chose the wrong library to stage an update. Copies staged update files (downloading/<appid> and temp/<appid>) to the target library and sets StagingFolder. Shader cache is not moved.
        - Browse Files: opens the game folder in your file manager.
        - Verify Files in Steam: asks Steam to validate the game files (steam://validate/<appid>).
        - Restore Manifest Backup: restores the newest manifest backup.
        - Audit Library: checks libraries, manifests, folders, duplicates, and free space.

        LINUX
        - "Show Proton/Runtime" reveals Proton and Steam Linux Runtime entries (hidden by default).
        - The compatibility tool configured for a game is shown in its details.

        BACKUPS
        Every modified manifest and libraryfolders.vdf gets a .bak file plus timestamped .bak.* copies in the same folder.
        """;

    public const string TroubleshootGuide = """
        FIX PROBLEMS — IN A NUTSHELL

        STEAM IS RUNNING / BUTTON REFUSED
        Close Steam completely, then retry. The app blocks edits while Steam runs to avoid Steam overwriting changes.

        GAME SHOWS "NOT INSTALLED" AFTER MOVING FILES MANUALLY
        Use Audit Library to find orphaned folders or mismatched manifests. Move the game with Force Move to Library, then start Steam and use Verify Files in Steam. Do not delete the old folder until Steam recognizes the game.

        STUCK DOWNLOAD OR "DOWNLOAD INCOMPLETE" STATE
        Close Steam, select the game, click Fix Download State, then start Steam and verify files.

        MOVE FAILS: NOT ENOUGH FREE SPACE
        The target library needs at least the size of the game plus staging files/caches. The details panel shows game size vs target free space (orange warning when insufficient); apply is blocked with the exact requirement. Free space or choose another library.

        MOVE FAILS: TARGET ALREADY EXISTS
        The target library already contains the game folder, manifest, shader cache, or partial download. Remove the stale copy or choose a different library. The app never overwrites an existing target.

        "UNSAFE INSTALLDIR" IN AUDIT
        The manifest's installdir is empty or points outside steamapps/common. Do not move the game automatically. Inspect the manifest and repair it manually or let Steam revalidate it.

        RESTORE A BAD EDIT
        Select the game, click Restore Manifest Backup. Current manifest is saved as .pre-restore.bak.<timestamp>; the original .bak is kept. For libraryfolders.vdf, copy libraryfolders.vdf.bak (or a .bak.* copy) back to config/ while Steam is closed.

        NO PREVIEW IMAGES
        Image order: cached 600x900 capsule → web request to Steam's public CDN for the high-res capsule → local Steam librarycache high-res → web store capsule (616x353 from the Steam store page) → local low-res → web header → app icon placeholder as last fallback. Downloaded art is cached under local app data (steamlibraryfixer/cache/capsules). Offline/missing art ends with the app icon.

        WRONG FREE SPACE DISPLAYED
        Free space is resolved from the real mount point of each library path (including separate Linux mounts). Refresh after mounting or unmounting a disk.

        STEAM PATH NOT FOUND
        Use Change Path... and select the folder containing the Steam binary (steam/steam.sh on Linux, steam.exe on Windows, Steam.app on macOS).

        GENERAL SAFETY
        Review the dry-run plan before applying. Close Steam. Keep independent backups of saves and important data. The software is provided without warranty; see the first-run notice and LICENSE.
        """;
}
