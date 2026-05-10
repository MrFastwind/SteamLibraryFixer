# Steam Library Fixer - UI Redesign Specification

## Overview
Complete redesign of the JavaFX UI to match Steam library interface patterns.

## Component Specifications

### 1. Top Menu Bar
- **File Menu**
  - "Change Path" - opens directory chooser
  - "Refresh" - reloads libraries
  - Separator
  - "Exit" - closes application
- **Settings Menu**
  - "Preferences..." - placeholder
  - "About" - placeholder

### 2. Left Sidebar (appmenu)
- **Toggle Mode**: SegmentedButton with "Apps" | "Libraries"
- **Search Field**: TextField with "Search apps..." placeholder
- **Content Area**:
  - **Apps Mode**: ListView<SteamApp> - flat list of all apps
  - **Libraries Mode**: TreeView<SteamLibrary> - library hierarchy

### 3. Center Details Panel
- Shows app details when app selected
- Empty state when no selection
- **Fields**:
  - Name (String)
  - App ID (Integer)
  - Install Directory (String)
  - Install Path (String)
  - Status: "Installed" / "Not Installed"

### 4. Bottom Status Bar
- **Left**: Current Steam path reference
- **Right**: Status indicator
  - Text: "Idle" (default)
  - Animated: Spinning progress during operations

## UI Behavior Specifications

### Search
- Real-time filtering as user types
- Filters by: app name, app ID
- Case-insensitive
- Shows all when search cleared

### Mode Toggle
- Default: "Apps" (flat list)
- Toggle switches content immediately
- Preserves search filter in both modes

### App Selection
- Single selection (not multi)
- Clicking app shows details in center
- Selection highlight applied

### Status Animation
- Idle: Static "Ready" text
- Operating: Animated ProgressIndicator + text

## Visual Design (Steam Dark Theme)

### Colors
- Background: #1b2838 (Steam dark blue)
- Secondary: #171a21 (Darker panel)
- Accent: #66c0f2 (Steam blue)
- Text Primary: #c7d5e0 (Light gray)
- Text Secondary: #8f98a0 (Muted gray)
- Hover: #2a475e (Highlight blue)
- Success: #a4d007 (Green)
- Warning: #ff9900 (Orange)

### Typography
- Font Family: "Segoe UI", "Ubuntu", sans-serif
- Header: 16px bold
- Body: 13px regular
- Small: 11px

## File Changes

### MainLayout.fxml
- Replace SplitPane with BorderPane
- Add MenuBar
- Add new left/center/right pane structure

### MainController.java
- Add new @FXML fields
- Add mode toggle handling
- Add app details population
- Add search filtering

### styles.css (new)
- Steam dark theme styles

## Verification
1. Build succeeds (./gradlew build)
2. Application launches
3. Menu bar functional
4. Sidebar toggle works
5. Search filters apps
6. App selection shows details
7. Status bar updates