package io.github.mrfastwind.steamlibraryfixer.ui;

import io.github.mrfastwind.steamlibraryfixer.core.SteamPathResolver;

import java.io.File;

public class PathValidator {

    private PathValidator() {}

    public static boolean isValidSteamPath(String path) {
        if (path == null || path.isEmpty()) {
            return false;
        }

        File dir = new File(path);
        if (!dir.exists() || !dir.isDirectory()) {
            return false;
        }

        SteamPathResolver.OS os = SteamPathResolver.detectOS();

        if (os == SteamPathResolver.OS.WINDOWS) {
            File steamExe = new File(dir, "steam.exe");
            File steamDll = new File(dir, "steamclient.dll");
            return steamExe.exists() || steamDll.exists();
        } else if (os == SteamPathResolver.OS.MACOS) {
            File steamBundle = new File(dir, "Steam.app");
            File steamExec = new File(dir, "steam");
            return steamBundle.exists() || steamExec.exists();
        } else {
            File steamBinary = new File(dir, "steam");
            File steamSh = new File(dir, "steam.sh");
            return steamBinary.exists() || steamSh.exists();
        }
    }
}
