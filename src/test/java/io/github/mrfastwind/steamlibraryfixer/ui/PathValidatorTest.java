package io.github.mrfastwind.steamlibraryfixer.ui;

import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;
import static org.junit.jupiter.api.Assertions.*;

import java.io.File;
import java.nio.file.Files;
import java.nio.file.Path;

public class PathValidatorTest {

    @Test
    void testNullPath() {
        assertFalse(PathValidator.isValidSteamPath(null));
    }

    @Test
    void testEmptyPath() {
        assertFalse(PathValidator.isValidSteamPath(""));
    }

    @Test
    void testNonExistentPath() {
        assertFalse(PathValidator.isValidSteamPath("/path/that/does/not/exist"));
    }

    @Test
    void testDirectoryWithoutSteamBinary(@TempDir Path tempDir) {
        assertFalse(PathValidator.isValidSteamPath(tempDir.toString()));
    }

    @Test
    void testValidSteamPathForCurrentOS(@TempDir Path tempDir) throws Exception {
        Path steamBinary;
        String os = System.getProperty("os.name", "").toLowerCase();
        if (os.contains("win")) {
            steamBinary = tempDir.resolve("steam.exe");
        } else if (os.contains("mac")) {
            steamBinary = tempDir.resolve("steam");
        } else {
            steamBinary = tempDir.resolve("steam");
        }
        Files.createFile(steamBinary);
        assertTrue(PathValidator.isValidSteamPath(tempDir.toString()));
    }
}
