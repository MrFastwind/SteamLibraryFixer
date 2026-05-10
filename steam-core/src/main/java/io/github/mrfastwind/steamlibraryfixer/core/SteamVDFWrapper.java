package io.github.mrfastwind.steamlibraryfixer.core;

import io.github.mrfastwind.vdf.io.VDFReader;
import io.github.mrfastwind.vdf.nodes.Node;
import io.github.mrfastwind.vdf.nodes.StringMapper;

import java.io.File;
import java.util.ArrayList;
import java.util.List;

public class SteamVDFWrapper {

    private SteamVDFWrapper() {}

    public static class LibraryEntry {
        public final int libraryId;
        public final String path;
        
        public LibraryEntry(int libraryId, String path) {
            this.libraryId = libraryId;
            this.path = path;
        }
    }

    public static Node readLibraryFolders(File vdfFile) {
        return VDFReader.read(vdfFile);
    }

    public static Node readAppManifest(File acfFile) {
        return VDFReader.read(acfFile);
    }

    public static List<String> extractLibraryPaths(Node libraryFolders) {
        List<String> paths = new ArrayList<>();
        if (libraryFolders == null) return paths;

        for (Node entry : libraryFolders.children) {
            var path = entry.getValue("path");
            if (path.isPresent() && !path.get().isEmpty()) paths.add(path.get());
        }
        return paths;
    }

    public static List<LibraryEntry> extractLibraries(Node libraryFolders) {
        List<LibraryEntry> libraries = new ArrayList<>();
        if (libraryFolders == null) return libraries;

        for (Node entry : libraryFolders.children) {
            String key = entry.value;
            int libraryId;
            try {
                libraryId = Integer.parseInt(key);
            } catch (NumberFormatException e) {
                continue;
            }
            var path = entry.getValue("path");
            if (path.isPresent() && !path.get().isEmpty()) libraries.add(new LibraryEntry(libraryId, path.get()));
        }
        return libraries;
    }

    public static List<String> extractAppIds(Node libraryFolders) {
        List<String> appIds = new ArrayList<>();
        if (libraryFolders == null) return appIds;

        for (Node child : libraryFolders.children) {
            if ("apps".equalsIgnoreCase(child.value)) {
                for (Node appNode : child.children) {
                    appIds.add(appNode.value);
                }
                break;
            }
        }
        if (appIds.isEmpty()) {
            for (Node libNode : libraryFolders.children) {
                for (Node child : libNode.children) {
                    if ("apps".equalsIgnoreCase(child.value)) {
                        for (Node appNode : child.children) {
                            appIds.add(appNode.value);
                        }
                    }
                }
            }
        }
        return appIds;
    }

}
