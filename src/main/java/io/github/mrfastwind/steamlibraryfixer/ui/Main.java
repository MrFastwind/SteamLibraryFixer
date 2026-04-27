package io.github.mrfastwind.steamlibraryfixer.ui;

import io.github.mrfastwind.steamlibraryfixer.core.SteamPathResolver;

import javax.swing.*;
import java.io.File;

public class Main {

    public static void main(String[] args) {
        SwingUtilities.invokeLater(() -> {
            String steamPath = resolveSteamPath();
            if (steamPath != null) {
                Dashboard dashboard = new Dashboard(steamPath);
                dashboard.setVisible(true);
            } else {
                JOptionPane.showMessageDialog(null,
                    "Could not locate a valid Steam installation.",
                    "Steam Not Found",
                    JOptionPane.ERROR_MESSAGE);
                System.exit(1);
            }
        });
    }

    private static String resolveSteamPath() {
        String savedPath = ConfigManager.readSavedPath();
        if (savedPath != null && PathValidator.isValidSteamPath(savedPath)) {
            return savedPath;
        }

        var defaultPaths = SteamPathResolver.getDefaultLibraryPaths();
        for (String path : defaultPaths) {
            if (PathValidator.isValidSteamPath(path)) {
                ConfigManager.writeSavedPath(path);
                return path;
            }
        }

        String pickedPath = promptForSteamDirectory();
        if (pickedPath != null && PathValidator.isValidSteamPath(pickedPath)) {
            ConfigManager.writeSavedPath(pickedPath);
            return pickedPath;
        }

        return null;
    }

    private static String promptForSteamDirectory() {
        JFileChooser chooser = new JFileChooser();
        chooser.setFileSelectionMode(JFileChooser.DIRECTORIES_ONLY);
        chooser.setDialogTitle("Select Steam Installation Directory");

        int result = chooser.showOpenDialog(null);
        if (result == JFileChooser.APPROVE_OPTION) {
            return chooser.getSelectedFile().getAbsolutePath();
        }
        return null;
    }
}
