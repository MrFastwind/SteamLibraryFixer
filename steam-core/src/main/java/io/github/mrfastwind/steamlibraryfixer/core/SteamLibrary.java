package io.github.mrfastwind.steamlibraryfixer.core;

import java.util.ArrayList;
import java.util.List;

public class SteamLibrary {
    private int libraryId;
    private String path;
    private List<SteamApp> apps = new ArrayList<>();

    public SteamLibrary() {}

    public SteamLibrary(int libraryId, String path) {
        this.libraryId = libraryId;
        this.path = path;
    }

    public int getLibraryId() {
        return libraryId;
    }

    public void setLibraryId(int libraryId) {
        this.libraryId = libraryId;
    }

    public String getPath() {
        return path;
    }

    public void setPath(String path) {
        this.path = path;
    }

    public List<SteamApp> getApps() {
        return apps;
    }

    public void setApps(List<SteamApp> apps) {
        this.apps = apps != null ? apps : new ArrayList<>();
    }

    @Override
    public String toString() {
        return path;
    }
}
