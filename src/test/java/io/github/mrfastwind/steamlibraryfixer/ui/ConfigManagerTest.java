package io.github.mrfastwind.steamlibraryfixer.ui;

import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.AfterEach;
import org.junit.jupiter.api.io.TempDir;
import static org.junit.jupiter.api.Assertions.*;

import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Properties;

public class ConfigManagerTest {

    @AfterEach
    void cleanup() {
        ConfigManager.clearTestConfigPath();
    }

    @Test
    void testGetConfigFile() {
        Path configFile = ConfigManager.getConfigFile();
        assertNotNull(configFile);
        assertTrue(configFile.toString().contains("steamlibraryfixer"));
        assertTrue(configFile.toString().endsWith("config.properties"));
    }

    @Test
    void testReadSavedPathNoConfigFile(@TempDir Path tempDir) {
        Path configFile = tempDir.resolve("config.properties");
        ConfigManager.setTestConfigPath(configFile);
        assertNull(ConfigManager.readSavedPath());
    }

    @Test
    void testWriteAndReadSavedPath(@TempDir Path tempDir) {
        Path configFile = tempDir.resolve("config.properties");
        ConfigManager.setTestConfigPath(configFile);

        String testPath = "/home/user/.local/share/Steam";
        ConfigManager.writeSavedPath(testPath);
        String readPath = ConfigManager.readSavedPath();
        assertEquals(testPath, readPath);
    }
}
