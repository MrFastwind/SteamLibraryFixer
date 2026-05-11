package io.github.mrfastwind.steamlibraryfixer.ui;

import io.github.mrfastwind.steamlibraryfixer.core.SteamApp;
import io.github.mrfastwind.steamlibraryfixer.core.SteamLibrary;
import io.github.mrfastwind.steamlibraryfixer.core.SteamLibraryIndex;

import java.util.Map;

public interface ISteamRepository {

    Map<Integer, SteamLibrary> getLibraries();

    Map<String, SteamApp> getApps();

    SteamLibrary getLibraryById(int libraryId);

    SteamApp getAppById(String id);

    /**
     * Changes the Staging folder and update the manifest
     * @param app
     * @param library
     */
    void changeStagingLibrary(SteamApp app, SteamLibrary library);
}
