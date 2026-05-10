package io.github.mrfastwind.steamlibraryfixer.core;

import org.junit.jupiter.api.Test;
import static org.junit.jupiter.api.Assertions.*;

import java.util.List;

public class SteamPathResolverTest {

    @Test
    void testDetectOS() {
        SteamPathResolver.OS os = SteamPathResolver.detectOS();
        assertNotNull(os);
        assertNotEquals(SteamPathResolver.OS.UNKNOWN, os);
    }

    @Test
    void testGetDefaultLibraryPaths() {
        List<String> paths = SteamPathResolver.getDefaultLibraryPaths();
        assertNotNull(paths);
        assertFalse(paths.isEmpty());
    }

    @Test
    void testResolveLibrariesNullPath() {
        List<SteamLibrary> libs = SteamPathResolver.resolveLibraries(null);
        assertNotNull(libs);
    }

    @Test
    void testResolveLibrariesEmptyPath() {
        List<SteamLibrary> libs = SteamPathResolver.resolveLibraries("");
        assertNotNull(libs);
    }

    @Test
    void testLoadAppsForNullLibrary() {
        SteamLibrary lib = null;
        List<SteamApp> apps = SteamPathResolver.loadAppsForLibrary(lib);
        assertNotNull(apps);
        assertTrue(apps.isEmpty());
    }

    @Test
    void testLoadAppsForLibraryWithNullPath() {
        SteamLibrary lib = new SteamLibrary(0, null);
        List<SteamApp> apps = SteamPathResolver.loadAppsForLibrary(lib);
        assertNotNull(apps);
        assertTrue(apps.isEmpty());
    }
}
