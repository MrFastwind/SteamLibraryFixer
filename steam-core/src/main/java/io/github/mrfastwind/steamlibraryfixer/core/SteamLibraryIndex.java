package io.github.mrfastwind.steamlibraryfixer.core;

import java.io.File;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.concurrent.ConcurrentHashMap;

public class SteamLibraryIndex {
    private final String steamRootPath;
    private final Map<Integer, SteamLibrary> librariesById;
    private final Map<String, SteamLibrary> librariesByPath;
    private final Map<Integer, SteamApp> appsByAppId;

    public SteamLibraryIndex(String steamRootPath) {
        this.steamRootPath = steamRootPath;
        this.librariesById = new ConcurrentHashMap<>();
        this.librariesByPath = new ConcurrentHashMap<>();
        this.appsByAppId = new ConcurrentHashMap<>();
    }

    public String getSteamRootPath() {
        return steamRootPath;
    }

    public void addLibrary(SteamLibrary library) {
        if (library == null) return;
        int libId = library.getLibraryId();
        librariesById.put(libId, library);
        librariesByPath.put(library.getPath(), library);
    }

    public SteamLibrary getLibraryById(int libraryId) {
        return librariesById.get(libraryId);
    }

    public SteamLibrary getLibraryByPath(String path) {
        return librariesByPath.get(path);
    }

    public SteamLibrary getLibraryForApp(int appId) {
        SteamApp app = appsByAppId.get(appId);
        if (app != null) {
            return librariesById.get(app.getLibraryId());
        }
        return null;
    }

    public void registerApp(SteamApp app) {
        if (app == null) return;
        appsByAppId.put(app.getAppId(), app);
    }

    public SteamApp getAppById(int appId) {
        return appsByAppId.get(appId);
    }

    public List<SteamLibrary> getAllLibraries() {
        return new ArrayList<>(librariesById.values());
    }

    public List<SteamApp> getAllApps() {
        return new ArrayList<>(appsByAppId.values());
    }

    public int getLibraryCount() {
        return librariesById.size();
    }

    public int getAppCount() {
        return appsByAppId.size();
    }

    public boolean hasLibraryId(int libraryId) {
        return librariesById.containsKey(libraryId);
    }

    public boolean hasLibraryPath(String path) {
        return librariesByPath.containsKey(path);
    }

    public boolean hasAppId(int appId) {
        return appsByAppId.containsKey(appId);
    }
}
