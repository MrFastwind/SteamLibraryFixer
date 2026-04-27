package io.github.mrfastwind.steamlibraryfixer.core;

import io.github.mrfastwind.vdf.io.VDFReader;
import io.github.mrfastwind.vdf.nodes.Node;

import java.io.File;
import java.util.ArrayList;
import java.util.List;

public class SteamVDFWrapper {

    private SteamVDFWrapper() {}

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
            String path = findNestedValue(entry, "path");
            System.out.println("DEBUG: entry.value='" + entry.value + "' path=" + path);
            if (path != null && !path.isEmpty()) {
                paths.add(path);
            }
        }
        return paths;
    }

    public static List<String> extractAppIds(Node libraryFolders) {
        List<String> appIds = new ArrayList<>();
        if (libraryFolders == null) return appIds;

        for (Node child : libraryFolders.children) {
            if ("apps".equalsIgnoreCase(stripQuotes(child.value))) {
                for (Node appNode : child.children) {
                    appIds.add(stripQuotes(appNode.value));
                }
                break;
            }
        }
        return appIds;
    }

    public static String findValue(Node node, String key) {
        if (node == null) return null;
        for (Node child : node.children) {
            if (key.equalsIgnoreCase(stripQuotes(child.value)) && !child.children.isEmpty()) {
                return stripQuotes(child.children.get(0).value);
            }
        }
        return null;
    }

    private static String findNestedValue(Node node, String key) {
        if (node == null) return null;
        for (Node child : node.children) {
            if (key.equalsIgnoreCase(stripQuotes(child.value)) && !child.children.isEmpty()) {
                return stripQuotes(child.children.get(0).value);
            }
        }
        return null;
    }

    static String stripQuotes(String s) {
        if (s != null && s.startsWith("\"") && s.endsWith("\"")) {
            return s.substring(1, s.length() - 1);
        }
        return s;
    }
}
