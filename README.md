# Steam Library Fixer

A Java Swing application to manage and fix Steam library folders and staging selections.

## Features

- **Library Management**: View all Steam libraries configured on your system
- **App Listing**: Browse installed games/apps across all libraries
- **Search**: Real-time filtering of applications by name
- **Path Configuration**: Change Steam installation path via GUI
- **Cross-Platform**: Supports Linux, Windows, and macOS

## Architecture

```
SteamLibraryFixer/
├── VDFparser/          # Valve Data Format parser submodule
├── steam-core/         # Core library for Steam file handling
│   └── core/
│       ├── SteamVDFWrapper.java    # VDF file reading
│       ├── SteamPathResolver.java  # Path detection & resolution
│       ├── SteamLibrary.java       # Library data model
│       └── SteamApp.java          # App data model
└── src/main/java/.../ui/
    ├── Main.java       # Entry point
    └── Dashboard.java  # Main UI (JSplitPane with tree + list)
```

## Building

Requires JDK 17+ (tested with JDK 25). Set `JAVA_HOME` if needed:

```bash
export JAVA_HOME=/path/to/jdk
./gradlew clean build
```

Run tests:
```bash
./gradlew test
```

## Running

```bash
export JAVA_HOME=/path/to/jdk
./gradlew run
```

Or run the built jar:
```bash
java -jar build/libs/SteamLibraryFixer-1.0-SNAPSHOT.jar
```

## Usage

1. Launch the application
2. The status bar shows current Steam path (auto-detected)
3. Click "Change Path" to select a different Steam installation
4. Browse libraries in the left tree panel
5. View apps in the right list panel
6. Use the search bar to filter apps by name

## Steam File Structure

The app reads:
- `config/libraryfolders.vdf` or `steamapps/libraryfolders.vdf` - Library locations
- `steamapps/appmanifest_*.acf` - Individual app manifests

## Default Steam Paths

| OS | Path |
|----|------|
| Linux | `~/.local/share/Steam`, `~/.steam/steam` |
| Windows | `C:\Program Files (x86)\Steam` |
| macOS | `~/Library/Application Support/Steam` |

## Development

### Running Tests

```bash
JAVA_HOME=/home/fastwind/.jdks/temurin-25.0.3 ./gradlew test
```

### Project Structure

- **steam-core**: Reusable library for Steam file operations
- **VDFparser**: Third-party VDF parsing (submodule)
- **UI**: Swing-based interface using JSplitPane

### Key Classes

- `SteamVDFWrapper`: Reads VDF/ACF files using VDFparser
- `SteamPathResolver`: Detects OS, finds Steam, resolves libraries
- `Dashboard`: Main JFrame with two-pane view (tree + list)

## License

MIT
