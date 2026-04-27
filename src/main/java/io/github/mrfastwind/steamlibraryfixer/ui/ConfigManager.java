package io.github.mrfastwind.steamlibraryfixer.ui;

import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Properties;

public class ConfigManager {

    private static final String CONFIG_DIR_NAME = "steamlibraryfixer";
    private static final String CONFIG_FILE_NAME = "config.properties";
    private static final String KEY_STEAM_PATH = "steam.path";

    private static Path testConfigPath = null;

    static void setTestConfigPath(Path path) {
        testConfigPath = path;
    }

    static void clearTestConfigPath() {
        testConfigPath = null;
    }

    private ConfigManager() {}

    public static Path getConfigFile() {
        if (testConfigPath != null) {
            return testConfigPath;
        }

        String home = System.getProperty("user.home");
        String os = System.getProperty("os.name", "").toLowerCase();

        Path configDir;
        if (os.contains("win")) {
            String appData = System.getenv("APPDATA");
            if (appData != null) {
                configDir = Path.of(appData, CONFIG_DIR_NAME);
            } else {
                configDir = Path.of(home, "AppData", "Roaming", CONFIG_DIR_NAME);
            }
        } else if (os.contains("mac")) {
            configDir = Path.of(home, "Library", "Application Support", CONFIG_DIR_NAME);
        } else {
            configDir = Path.of(home, ".config", CONFIG_DIR_NAME);
        }

        return configDir.resolve(CONFIG_FILE_NAME);
    }

    public static String readSavedPath() {
        Path configFile = getConfigFile();
        if (!Files.exists(configFile)) {
            return null;
        }

        Properties props = new Properties();
        try (FileInputStream fis = new FileInputStream(configFile.toFile())) {
            props.load(fis);
            String path = props.getProperty(KEY_STEAM_PATH);
            return (path != null && !path.isEmpty()) ? path : null;
        } catch (IOException e) {
            return null;
        }
    }

    public static void writeSavedPath(String path) {
        Path configFile = getConfigFile();
        try {
            Files.createDirectories(configFile.getParent());
            Properties props = new Properties();
            props.setProperty(KEY_STEAM_PATH, path);
            try (FileOutputStream fos = new FileOutputStream(configFile.toFile())) {
                props.store(fos, "Steam Library Fixer Configuration");
            }
        } catch (IOException e) {
            System.err.println("Failed to write config: " + e.getMessage());
        }
    }
}
