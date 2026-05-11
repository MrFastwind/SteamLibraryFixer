package io.github.mrfastwind.steamlibraryfixer.ui;

import io.github.mrfastwind.steamlibraryfixer.core.SteamApp;
import io.github.mrfastwind.steamlibraryfixer.core.SteamLibrary;
import io.github.mrfastwind.steamlibraryfixer.core.SteamLibraryIndex;
import io.github.mrfastwind.steamlibraryfixer.core.SteamPathResolver;
import io.github.mrfastwind.steamlibraryfixer.core.StagingOperation;

import java.io.IOException;
import java.util.HashMap;
import java.util.Map;

public class SteamRepository implements ISteamRepository {

    private final SteamLibraryIndex index;

    public SteamRepository(String steamPath) {
        this.index = SteamPathResolver.createLibraryIndex(steamPath);
    }

    @Override
    public Map<Integer, SteamLibrary> getLibraries() {
        Map<Integer, SteamLibrary> map = new HashMap<>();
        for (SteamLibrary lib : index.getAllLibraries()) {
            map.put(lib.getLibraryId(), lib);
        }
        return map;
    }

    @Override
    public Map<String, SteamApp> getApps() {
        Map<String, SteamApp> map = new HashMap<>();
        for (SteamApp app : index.getAllApps()) {
            map.put(String.valueOf(app.getAppId()), app);
        }
        return map;
    }

    @Override
    public SteamLibrary getLibraryById(int libraryId) {
        return index.getLibraryById(libraryId);
    }

    @Override
    public SteamApp getAppById(String id) {
        try {
            return index.getAppById(Integer.parseInt(id));
        } catch (NumberFormatException e) {
            return null;
        }
    }

    @Override
    public void changeStagingLibrary(SteamApp app, SteamLibrary library) {
        try {
            StagingOperation.changeStagingLibrary(app, library, false, index);
        } catch (IOException e) {
            throw new RuntimeException("Failed to change staging library for app " + app.getAppId(), e);
        }
    }

    /**
     * Changes the staging folder AND moves the app's files to the target library.
     * Not part of the ISteamRepository interface - use when file relocation is needed.
     */
    public void changeStagingLibraryWithMove(SteamApp app, SteamLibrary library) {
        try {
            StagingOperation.changeStagingLibrary(app, library, true, index);
        } catch (IOException e) {
            throw new RuntimeException("Failed to change staging library with file move for app " + app.getAppId(), e);
        }
    }
}
