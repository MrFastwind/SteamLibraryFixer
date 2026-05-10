package io.github.mrfastwind.steamlibraryfixer.core;

import io.github.mrfastwind.vdf.nodes.Node;
import io.github.mrfastwind.vdf.nodes.StringMapper;

import java.io.File;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.StandardCopyOption;

public class StagingOperation {

    public static void changeStagingLibrary(SteamApp app, SteamLibrary targetLibrary, boolean moveFiles, SteamLibraryIndex index) throws IOException {
        if (app == null || targetLibrary == null || index == null) {
            throw new IllegalArgumentException("App, target library, and index required");
        }

        String steamRootPath = index.getSteamRootPath();
        int targetLibraryId = targetLibrary.getLibraryId();
        
        String libraryFoldersPath = PathUtility.compileLibraryFoldersPath(steamRootPath);
        File libraryFile = new File(libraryFoldersPath);
        
        if (!libraryFile.exists()) {
            throw new IOException("libraryfolders.vdf not found: " + libraryFoldersPath);
        }

        int appId = app.getAppId();

        new VdfCommand(libraryFile)
            .add(root -> {
                Node appNode = findAppNode(root, appId);
                if (appNode == null) {
                    throw new IOException("App " + appId + " not found in libraryfolders.vdf");
                }
                setOrCreateStagingFolder(appNode, targetLibraryId);
            })
            .execute();

        app.setLibraryId(targetLibraryId);

        if (moveFiles) {
            moveStagingFiles(app, targetLibrary.getPath(), steamRootPath);
        }
    }

    private static Node findAppNode(Node libraryFolders, int appId) {
        for (Node libNode : libraryFolders.children) {
            for (Node child : libNode.children) {
                if ("apps".equalsIgnoreCase(StringMapper.INSTANCE.unwrap(child))) {
                    for (Node appEntry : child.children) {
                        String appKey = StringMapper.INSTANCE.unwrap(appEntry);
                        try {
                            if (Integer.parseInt(appKey) == appId) {
                                return appEntry;
                            }
                        } catch (NumberFormatException ignored) {}
                    }
                }
            }
        }
        return null;
    }

    static void setOrCreateStagingFolder(Node appNode, int libraryId) {
        for (Node child : appNode.children) {
            String key = child.value;
            if ("StagingFolder".equalsIgnoreCase(key)) {
                child.children.getFirst().value = ""+libraryId;
                return;
            }
        }
        Node stagingNode = io.github.mrfastwind.vdf.nodes.StringNodeFactory.createPair("StagingFolder",""+libraryId);
        appNode.children.add(stagingNode);
    }

    private static void moveStagingFiles(SteamApp app, String targetLibraryPath, String steamBasePath) throws IOException {
        String downloadPath = PathUtility.compileDownloadPath(steamBasePath, app.getAppId());
        File downloadFolder = new File(downloadPath);
        
        if (downloadFolder.exists() && downloadFolder.isDirectory()) {
            String targetPath = targetLibraryPath + File.separator + "steamapps" + File.separator + "common" + File.separator + app.getInstallDir();
            File targetFolder = new File(targetPath);
            
            if (targetFolder.exists()) {
                throw new IOException("Target folder already exists: " + targetPath);
            }
            
            Files.move(downloadFolder.toPath(), targetFolder.toPath(), StandardCopyOption.REPLACE_EXISTING);
        }
    }

}
