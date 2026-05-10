package io.github.mrfastwind.steamlibraryfixer.core;

public class SteamApp {
    private int appId;
    private String name;
    private String installDir;
    private String manifestPath;
    private boolean installed;
    private String installPath;
    private int libraryId;

    public SteamApp() {}

    public SteamApp(int appId, String name, String installDir, String manifestPath) {
        this.appId = appId;
        this.name = name;
        this.installDir = installDir;
        this.manifestPath = manifestPath;
    }

    public int getAppId() {
        return appId;
    }

    public void setAppId(int appId) {
        this.appId = appId;
    }

    public String getName() {
        return name;
    }

    public void setName(String name) {
        this.name = name;
    }

    public String getInstallDir() {
        return installDir;
    }

    public void setInstallDir(String installDir) {
        this.installDir = installDir;
    }

    public String getManifestPath() {
        return manifestPath;
    }

    public void setManifestPath(String manifestPath) {
        this.manifestPath = manifestPath;
    }

    public boolean isInstalled() {
        return installed;
    }

    public void setInstalled(boolean installed) {
        this.installed = installed;
    }

    public String getInstallPath() {
        return installPath;
    }

    public void setInstallPath(String installPath) {
        this.installPath = installPath;
    }

    public int getLibraryId() {
        return libraryId;
    }

    public void setLibraryId(int libraryId) {
        this.libraryId = libraryId;
    }

    @Override
    public String toString() {
        return name != null ? name : ("App " + appId);
    }
}
