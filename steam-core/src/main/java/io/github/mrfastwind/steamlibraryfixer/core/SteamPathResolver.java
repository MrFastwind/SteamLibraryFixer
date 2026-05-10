package io.github.mrfastwind.steamlibraryfixer.core;

import io.github.mrfastwind.vdf.nodes.Node;

import java.io.File;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

public class SteamPathResolver {

    public enum OS { WINDOWS, MACOS, LINUX, UNKNOWN }

    public static OS detectOS() {
        String os = System.getProperty("os.name", "").toLowerCase();
        if (os.contains("win")) return OS.WINDOWS;
        if (os.contains("mac")) return OS.MACOS;
        if (os.contains("nix") || os.contains("nux") || os.contains("aix")) return OS.LINUX;
        return OS.UNKNOWN;
    }

    public static List<String> getDefaultLibraryPaths() {
        OS os = detectOS();
        List<String> paths = new ArrayList<>();
        String home = System.getProperty("user.home");

        if (os == OS.WINDOWS) {
            String programFiles = System.getenv("ProgramFiles(x86)");
            if (programFiles == null) programFiles = System.getenv("ProgramFiles");
            if (programFiles != null) {
                paths.add(programFiles + "\\Steam");
            }
        } else if (os == OS.MACOS) {
            paths.add(home + "/Library/Application Support/Steam");
        } else {
            paths.add(home + "/.local/share/Steam");
            paths.add(home + "/.steam/steam");
        }
        return paths;
    }

    public static SteamLibraryIndex createLibraryIndex(String steamRootPath) {
        SteamLibraryIndex index = new SteamLibraryIndex(steamRootPath);
        if (steamRootPath == null || steamRootPath.isEmpty()) {
            steamRootPath = getDefaultLibraryPaths().isEmpty() ? null : getDefaultLibraryPaths().get(0);
        }
        if (steamRootPath == null) return index;

        File root = new File(steamRootPath);
        if (!root.exists()) return index;

        File libraryFoldersFile = new File(root, "config/libraryfolders.vdf");
        if (!libraryFoldersFile.exists()) {
            libraryFoldersFile = new File(root, "steamapps/libraryfolders.vdf");
        }

        if (libraryFoldersFile.exists()) {
            Node libraryFolders = SteamVDFWrapper.readLibraryFolders(libraryFoldersFile);
            if (libraryFolders != null) {
                List<SteamVDFWrapper.LibraryEntry> libraries = SteamVDFWrapper.extractLibraries(libraryFolders);
                for (SteamVDFWrapper.LibraryEntry entry : libraries) {
                    SteamLibrary lib = new SteamLibrary(entry.libraryId, entry.path);
                    index.addLibrary(lib);
                }
            }
        }

        for (SteamLibrary lib : index.getAllLibraries()) {
            loadAppsForLibrary(lib, index);
        }

        return index;
    }

    public static List<SteamLibrary> resolveLibraries(String steamRootPath) {
        List<SteamLibrary> libraries = new ArrayList<>();
        if (steamRootPath == null || steamRootPath.isEmpty()) {
            steamRootPath = getDefaultLibraryPaths().isEmpty() ? null : getDefaultLibraryPaths().getFirst();
        }
        if (steamRootPath == null) return libraries;

        File root = new File(steamRootPath);
        if (!root.exists()) return libraries;

        File libraryFoldersFile = new File(root, "config/libraryfolders.vdf");
        if (!libraryFoldersFile.exists()) {
            libraryFoldersFile = new File(root, "steamapps/libraryfolders.vdf");
        }

        if (libraryFoldersFile.exists()) {
            Node libraryFolders = SteamVDFWrapper.readLibraryFolders(libraryFoldersFile);
            if (libraryFolders != null) {
                List<SteamVDFWrapper.LibraryEntry> entries = SteamVDFWrapper.extractLibraries(libraryFolders);
                for (SteamVDFWrapper.LibraryEntry entry : entries) {
                    libraries.add(new SteamLibrary(entry.libraryId, entry.path));
                }
            }
        }

        return libraries;
    }

    public static List<SteamApp> loadAppsForLibrary(SteamLibrary library, SteamLibraryIndex index) {
        List<SteamApp> apps = new ArrayList<>();
        if (library == null || library.getPath() == null) return apps;

        File steamAppsDir = new File(library.getPath(), "steamapps");
        if (!steamAppsDir.exists()) return apps;

        File[] manifestFiles = steamAppsDir.listFiles((dir, name) -> name.startsWith("appmanifest_") && name.endsWith(".acf"));
        if (manifestFiles == null) return apps;

        for (File manifest : manifestFiles) {
            Node appState = SteamVDFWrapper.readAppManifest(manifest);
            if (appState == null) continue;

            Optional<String> appIdStr = appState.getValue("appid");
            Optional<String> name = appState.getValue("name");
            Optional<String> installDir = appState.getValue( "installdir");

            if (appIdStr.isEmpty()|| name.isEmpty()||installDir.isEmpty()) continue;

            try {
                int appId = Integer.parseInt(appIdStr.get());
                SteamApp app = new SteamApp(appId, name.get(), installDir.get(), manifest.getAbsolutePath());
                app.setLibraryId(library.getLibraryId());
                String installPath = library.getPath() + File.separator + "steamapps" + File.separator + "common" + File.separator + installDir.get();
                app.setInstallPath(installPath);
                app.setInstalled(new File(installPath).exists());
                apps.add(app);
                if (index != null) {
                    index.registerApp(app);
                }
            } catch (NumberFormatException ignored) {}
        }

        library.setApps(apps);
        return apps;
    }

    public static List<SteamApp> loadAppsForLibrary(SteamLibrary library) {
        return loadAppsForLibrary(library, null);
    }
}
