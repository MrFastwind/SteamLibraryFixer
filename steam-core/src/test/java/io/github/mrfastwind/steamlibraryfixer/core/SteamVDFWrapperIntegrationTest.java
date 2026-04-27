package io.github.mrfastwind.steamlibraryfixer.core;

import org.junit.jupiter.api.Test;
import static org.junit.jupiter.api.Assertions.*;

import io.github.mrfastwind.vdf.nodes.Node;

import java.io.File;

public class SteamVDFWrapperIntegrationTest {

    @Test
    void testReadLibraryFolders() {
        File vdfFile = new File("build/resources/test/fixtures/libraryfolders.vdf");
        if (!vdfFile.exists()) {
            vdfFile = new File("src/test/resources/fixtures/libraryfolders.vdf");
        }
        assertTrue(vdfFile.exists(), "Fixture file should exist: " + vdfFile.getAbsolutePath());

        Node libraryFolders = SteamVDFWrapper.readLibraryFolders(vdfFile);
        assertNotNull(libraryFolders, "LibraryFolders should be parsed");
        System.out.println("DEBUG: root.value='" + libraryFolders.value + "' children=" + libraryFolders.children.size());
        for (Node c : libraryFolders.children) {
            System.out.println("DEBUG: child.value='" + c.value + "' children=" + c.children.size());
            for (Node gc : c.children) {
                System.out.println("DEBUG:   grandchild.value='" + gc.value + "' children=" + gc.children.size());
                for (Node ggc : gc.children) {
                    System.out.println("DEBUG:     ggrandchild.value='" + ggc.value + "' children=" + ggc.children.size());
                }
            }
        }

        var paths = SteamVDFWrapper.extractLibraryPaths(libraryFolders);
        System.out.println("DEBUG: paths=" + paths);
        assertEquals(2, paths.size(), "Should find 2 library paths");
        assertTrue(paths.contains("/home/user/.local/share/Steam"));
        assertTrue(paths.contains("/mnt/secondary/SteamLibrary"));
    }

    @Test
    void testReadAppManifest() {
        File manifestFile = new File("build/resources/test/fixtures/appmanifest_730.acf");
        if (!manifestFile.exists()) {
            manifestFile = new File("src/test/resources/fixtures/appmanifest_730.acf");
        }
        assertTrue(manifestFile.exists(), "Manifest file should exist: " + manifestFile.getAbsolutePath());

        Node appState = SteamVDFWrapper.readAppManifest(manifestFile);
        assertNotNull(appState, "AppState should be parsed");

        assertEquals("730", SteamVDFWrapper.findValue(appState, "appid"));
        assertEquals("Counter-Strike: Global Offensive", SteamVDFWrapper.findValue(appState, "name"));
        assertEquals("Counter-Strike Global Offensive", SteamVDFWrapper.findValue(appState, "installdir"));
    }

    @Test
    void testReadSecondAppManifest() {
        File manifestFile = new File("build/resources/test/fixtures/appmanifest_440.acf");
        if (!manifestFile.exists()) {
            manifestFile = new File("src/test/resources/fixtures/appmanifest_440.acf");
        }
        assertTrue(manifestFile.exists());

        Node appState = SteamVDFWrapper.readAppManifest(manifestFile);
        assertNotNull(appState);

        assertEquals("440", SteamVDFWrapper.findValue(appState, "appid"));
        assertEquals("Team Fortress 2", SteamVDFWrapper.findValue(appState, "name"));
    }

    @Test
    void testExtractAppIds() {
        File vdfFile = new File("build/resources/test/fixtures/libraryfolders.vdf");
        if (!vdfFile.exists()) {
            vdfFile = new File("src/test/resources/fixtures/libraryfolders.vdf");
        }
        Node libraryFolders = SteamVDFWrapper.readLibraryFolders(vdfFile);
        assertNotNull(libraryFolders);

        var appIds = SteamVDFWrapper.extractAppIds(libraryFolders);
        assertEquals(2, appIds.size(), "Should find 2 app IDs");
        assertTrue(appIds.contains("730"));
        assertTrue(appIds.contains("440"));
    }
}
