package io.github.mrfastwind.steamlibraryfixer.core;

import java.util.ArrayList;
import java.util.List;

/**
 * Represents a single Steam library folder, containing installed apps.
 */
public class SteamLibrary {
    private String path;
    private List<SteamApp> apps = new ArrayList<>();

    public SteamLibrary(String path) {
        this.path = path;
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
