package io.github.mrfastwind.steamlibraryfixer.core;

import java.io.File;

public class PathUtility {

    private PathUtility() {}

    public static String compileDownloadPath(String steamRootPath, int appId) {
        if (steamRootPath == null) {
            return null;
        }
        return steamRootPath + File.separator + "steamapps" + File.separator + "downloading" + File.separator + appId;
    }

    public static String compileLibraryFoldersPath(String steamRootPath) {
        if (steamRootPath == null) {
            return null;
        }
        String path1 = steamRootPath + File.separator + "config" + File.separator + "libraryfolders.vdf";
        if (new File(path1).exists()) {
            return path1;
        }
        return steamRootPath + File.separator + "steamapps" + File.separator + "libraryfolders.vdf";
    }

}
