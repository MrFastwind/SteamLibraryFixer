package io.github.mrfastwind.steamlibraryfixer.ui;

import io.github.mrfastwind.steamlibraryfixer.core.SteamApp;
import io.github.mrfastwind.steamlibraryfixer.core.SteamLibrary;
import io.github.mrfastwind.steamlibraryfixer.core.SteamPathResolver;

import javafx.application.Platform;
import javafx.concurrent.Task;
import javafx.fxml.FXML;
import javafx.fxml.Initializable;
import javafx.scene.control.*;
import javafx.scene.layout.GridPane;
import javafx.scene.layout.HBox;
import javafx.scene.layout.StackPane;
import javafx.scene.layout.VBox;
import javafx.stage.DirectoryChooser;
import javafx.stage.Modality;
import javafx.stage.Stage;

import java.io.File;
import java.net.URL;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.ResourceBundle;

public class MainController implements Initializable {

    @FXML private MenuBar menuBar;
    @FXML private MenuItem menuChangePath;
    @FXML private MenuItem menuRefresh;
    @FXML private MenuItem menuExit;
    @FXML private MenuItem menuPreferences;

    @FXML private ToolBar topToolbar;

    @FXML private VBox sidebarBox;
    @FXML private HBox modeToggleBox;
    @FXML private ToggleButton toggleApps;
    @FXML private ToggleButton toggleLibraries;
    @FXML private TextField searchField;
    @FXML private StackPane sidebarContent;
    @FXML private ListView<SteamApp> appListView;
    @FXML private TreeView<Object> libraryTree;

    @FXML private VBox detailsPanel;
    @FXML private GridPane detailsGrid;
    @FXML private Label detailName;
    @FXML private Label detailAppId;
    @FXML private Label detailInstallDir;
    @FXML private Label detailInstallPath;
    @FXML private Label detailStatus;
    @FXML private Label detailStaging;
    @FXML private HBox stagingActions;
    @FXML private Button btnChangeStaging;
    @FXML private Button btnMoveStaging;

    @FXML private ToolBar statusBar;
    @FXML private Label pathLabel;
    @FXML private Label statusLabel;
    @FXML private ProgressIndicator loadingIndicator;

    private String currentSteamPath;
    private ISteamRepository steamRepository;
    private List<SteamApp> allApps = new ArrayList<>();
    private boolean isAppsMode = true;
    private SteamApp selectedApp;

    @Override
    public void initialize(URL location, ResourceBundle resources) {
        setupListViewCellFactory();
        setupTreeViewCellFactory();
        setupEventListeners();
        resolveAndLoadPath();
    }

    private void setupListViewCellFactory() {
        appListView.setCellFactory(lv -> new ListCell<>() {
            @Override
            protected void updateItem(SteamApp item, boolean empty) {
                super.updateItem(item, empty);
                if (empty || item == null) {
                    setText(null);
                    setGraphic(null);
                } else {
                    setText(item.getName() != null ? item.getName() : ("App " + item.getAppId()));
                }
            }
        });

        appListView.getSelectionModel().selectedItemProperty().addListener((obs, oldVal, newVal) -> {
            selectedApp = newVal;
            if (newVal != null) {
                showAppDetails(newVal);
            }
        });
    }

private void setupTreeViewCellFactory() {
        libraryTree.setCellFactory(tv -> new TreeCell<Object>() {
            @Override
            protected void updateItem(Object item, boolean empty) {
                super.updateItem(item, empty);
                if (empty || item == null) {
                    setText(null);
                    setGraphic(null);
                } else if (item instanceof String) {
                    setText((String) item);
                    setStyle("-fx-font-weight: bold; -fx-font-size: 14px;");
                } else if (item instanceof SteamLibrary) {
                    SteamLibrary lib = (SteamLibrary) item;
                    setText("Library " + lib.getLibraryId() + ": " + lib.getPath());
                    setStyle("-fx-font-weight: bold;");
                } else if (item instanceof SteamApp) {
                    SteamApp app = (SteamApp) item;
                    setText(app.getName() != null ? app.getName() : ("App " + app.getAppId()));
                    setStyle("");
                } else {
                    setText(item.toString());
                }
            }
        });

        libraryTree.getSelectionModel().selectedItemProperty().addListener((obs, oldVal, newVal) -> {
            if (newVal != null && newVal.getValue() instanceof SteamLibrary) {
                SteamLibrary lib = (SteamLibrary) newVal.getValue();
                updateAppList(lib.getApps());
            } else if (newVal != null && newVal.getValue() instanceof SteamApp) {
                SteamApp app = (SteamApp) newVal.getValue();
                showAppDetails(app);
            }
        });
    }

    private void setupEventListeners() {
        searchField.textProperty().addListener((obs, oldVal, newVal) -> filterApps(newVal));
        
        menuChangePath.setOnAction(e -> changeSteamPath());
        menuRefresh.setOnAction(e -> refreshLibraries());
        menuExit.setOnAction(e -> exitApp());
        menuPreferences.setOnAction(e -> showSettings());
        
        toggleApps.setOnAction(e -> showAppsMode());
        toggleLibraries.setOnAction(e -> showLibrariesMode());
        
        btnChangeStaging.setOnAction(e -> changeStaging(false));
        btnMoveStaging.setOnAction(e -> changeStaging(true));
        
        stagingActions.setVisible(false);
    }

    @FXML
    private void changeSteamPath() {
        DirectoryChooser chooser = new DirectoryChooser();
        chooser.setTitle("Select Steam Installation Directory");
        Stage stage = (Stage) menuBar.getScene().getWindow();
        File selected = chooser.showDialog(stage);
        if (selected != null) {
            String newPath = selected.getAbsolutePath();
            if (PathValidator.isValidSteamPath(newPath)) {
                ConfigManager.writeSavedPath(newPath);
                loadLibraries(newPath);
            } else {
                statusLabel.setText("Invalid Steam path: " + newPath);
            }
        }
    }

    @FXML
    private void refreshLibraries() {
        if (currentSteamPath != null) {
            statusLabel.setText("Refreshing...");
            loadLibraries(currentSteamPath);
        }
    }

    @FXML
    private void exitApp() {
        Platform.exit();
    }

    @FXML
    private void showSettings() {
        Dialog<String[]> dialog = new Dialog<>();
        dialog.setTitle("Settings");
        dialog.setHeaderText("Steam Library Fixer Settings");
        dialog.initOwner(menuBar.getScene().getWindow());
        dialog.initModality(Modality.APPLICATION_MODAL);

        GridPane grid = new GridPane();
        grid.setHgap(10);
        grid.setVgap(10);
        grid.setPadding(new javafx.geometry.Insets(20));

        Label lblSteamPath = new Label("Steam Reference Path:");
        TextField txtSteamPath = new TextField(currentSteamPath != null ? currentSteamPath : "");
        Button btnBrowse = new Button("Browse...");
        btnBrowse.setOnAction(e -> {
            DirectoryChooser chooser = new DirectoryChooser();
            chooser.setTitle("Select Steam Installation Directory");
            File selected = chooser.showDialog(dialog.getOwner());
            if (selected != null) {
                txtSteamPath.setText(selected.getAbsolutePath());
            }
        });

        grid.add(lblSteamPath, 0, 0);
        grid.add(txtSteamPath, 1, 0);
        grid.add(btnBrowse, 2, 0);

        dialog.getDialogPane().setContent(grid);
        dialog.getDialogPane().getButtonTypes().addAll(ButtonType.OK, ButtonType.CANCEL);

        Optional<String[]> result = dialog.showAndWait();
        if (result.isPresent()) {
            String newPath = txtSteamPath.getText();
            if (newPath != null && !newPath.isEmpty() && PathValidator.isValidSteamPath(newPath)) {
                ConfigManager.writeSavedPath(newPath);
                loadLibraries(newPath);
            }
        }
    }

    private void changeStaging(boolean moveFiles) {
        if (selectedApp == null) {
            showAlert("No app selected", "Please select an app first.");
            return;
        }

        List<String> libraryLabels = new ArrayList<>();
        for (SteamLibrary lib : steamRepository.getLibraries().values()) {
            libraryLabels.add("Library " + lib.getLibraryId() + ": " + lib.getPath());
        }

        if (libraryLabels.isEmpty()) {
            showAlert("No libraries found", "No Steam libraries available.");
            return;
        }

        String currentStagingLib = getStagingLibraryLabel(selectedApp.getLibraryId());
        if (currentStagingLib == null) currentStagingLib = libraryLabels.get(0);

        ChoiceDialog<String> chooser = new ChoiceDialog<>(currentStagingLib, libraryLabels);
        chooser.setTitle(moveFiles ? "Move & Change Staging Library" : "Change Staging Library");
        chooser.setHeaderText("Select target library for staging:");
        chooser.initOwner(menuBar.getScene().getWindow());

        Optional<String> result = chooser.showAndWait();
        if (result.isPresent()) {
            String selectedLabel = result.get();
            int targetLibId = extractLibraryId(selectedLabel);
            executeStagingOperation(targetLibId, moveFiles);
        }
    }

    private String getStagingLibraryLabel(int libraryId) {
        SteamLibrary lib = steamRepository.getLibraryById(libraryId);
        if (lib != null) {
            return "Library " + lib.getLibraryId() + ": " + lib.getPath();
        }
        return null;
    }

    private int extractLibraryId(String label) {
        if (label == null) return 0;
        String prefix = "Library ";
        if (label.startsWith(prefix)) {
            int end = label.indexOf(":");
            if (end > prefix.length()) {
                try {
                    return Integer.parseInt(label.substring(prefix.length(), end));
                } catch (NumberFormatException ignored) {}
            }
        }
        return 0;
    }

    private void executeStagingOperation(int targetLibraryId, boolean moveFiles) {
        if (selectedApp == null || steamRepository == null) return;

        SteamLibrary targetLibrary = steamRepository.getLibraryById(targetLibraryId);
        if (targetLibrary == null) {
            showAlert("Error", "Library not found with ID: " + targetLibraryId);
            return;
        }

        showLoading(true);
        statusLabel.setText("Operating...");

        Task<Void> task = new Task<>() {
            @Override
            protected Void call() throws Exception {
                if (moveFiles) {
                    ((SteamRepository) steamRepository).changeStagingLibraryWithMove(selectedApp, targetLibrary);
                } else {
                    steamRepository.changeStagingLibrary(selectedApp, targetLibrary);
                }
                return null;
            }

            @Override
            protected void succeeded() {
                showLoading(false);
                statusLabel.setText("Operation complete");
                refreshLibraries();
            }

            @Override
            protected void failed() {
                showLoading(false);
                statusLabel.setText("Operation failed");
                showAlert("Error", "Failed to change staging library: " + getException().getMessage());
            }
        };

        new Thread(task).start();
    }

    private void showLoading(boolean show) {
        loadingIndicator.setVisible(show);
        if (show) {
            loadingIndicator.setProgress(-1);
        }
    }

    private void showAlert(String title, String message) {
        Alert alert = new Alert(Alert.AlertType.INFORMATION);
        alert.setTitle(title);
        alert.setHeaderText(message);
        alert.initOwner(menuBar.getScene().getWindow());
        alert.showAndWait();
    }

    @FXML
    private void showAppsMode() {
        isAppsMode = true;
        toggleApps.setSelected(true);
        toggleLibraries.setSelected(false);
        appListView.setVisible(true);
        libraryTree.setVisible(false);
        showAllApps();
    }

    @FXML
    private void showLibrariesMode() {
        isAppsMode = false;
        toggleApps.setSelected(false);
        toggleLibraries.setSelected(true);
        appListView.setVisible(false);
        libraryTree.setVisible(true);
    }

    private void showAllApps() {
        if (isAppsMode) {
            appListView.getItems().setAll(allApps);
        }
    }

    private void resolveAndLoadPath() {
        String savedPath = ConfigManager.readSavedPath();
        if (PathValidator.isValidSteamPath(savedPath)) {
            loadLibraries(savedPath);
            return;
        }

        List<String> defaultPaths = SteamPathResolver.getDefaultLibraryPaths();
        for (String path : defaultPaths) {
            if (PathValidator.isValidSteamPath(path)) {
                ConfigManager.writeSavedPath(path);
                loadLibraries(path);
                return;
            }
        }

        statusLabel.setText("Steam path not found. Use File > Change Path...");
        pathLabel.setText("Path: not configured");
    }

    private void loadLibraries(String steamPath) {
        if (steamPath == null) {
            statusLabel.setText("No Steam path provided.");
            return;
        }

        currentSteamPath = steamPath;
        pathLabel.setText("Path: " + steamPath);
        statusLabel.setText("Idle");

        steamRepository = new SteamRepository(steamPath);

        if (steamRepository.getLibraries().isEmpty()) {
            statusLabel.setText("No Steam libraries found at: " + steamPath);
            libraryTree.setRoot(null);
            return;
        }

        allApps.clear();
        allApps.addAll(steamRepository.getApps().values());

        TreeItem<Object> root = new TreeItem<>("Steam Libraries");
        root.setExpanded(true);

        for (SteamLibrary lib : steamRepository.getLibraries().values()) {
            TreeItem<Object> libNode = new TreeItem<>(lib);
            
            for (SteamApp app : lib.getApps()) {
                TreeItem<Object> appNode = new TreeItem<>(app);
                libNode.getChildren().add(appNode);
            }
            
            root.getChildren().add(libNode);
        }

        libraryTree.setRoot(root);
        showAllApps();

        statusLabel.setText("Loaded " + allApps.size() + " apps from " + steamRepository.getLibraries().size() + " libraries");
    }

    private void filterApps(String query) {
        if (query == null || query.isEmpty()) {
            showAllApps();
            return;
        }
        String lower = query.toLowerCase();
        List<SteamApp> filtered = new ArrayList<>();
        for (SteamApp app : allApps) {
            if (app.getName() != null && app.getName().toLowerCase().contains(lower)) {
                filtered.add(app);
            } else if (String.valueOf(app.getAppId()).contains(lower)) {
                filtered.add(app);
            }
        }
        appListView.getItems().setAll(filtered);
    }

    private void showAppDetails(SteamApp app) {
        if (app == null) {
            clearDetails();
            return;
        }
        
        detailName.setText(app.getName() != null ? app.getName() : "Unknown");
        detailAppId.setText(String.valueOf(app.getAppId()));
        detailInstallDir.setText(app.getInstallDir() != null ? app.getInstallDir() : "-");
        detailInstallPath.setText(app.getInstallPath() != null ? app.getInstallPath() : "-");
        detailStatus.setText(app.isInstalled() ? "Installed" : "Not Installed");
        
        SteamLibrary stagingLib = null;
        if (steamRepository != null) {
            stagingLib = steamRepository.getLibraryById(app.getLibraryId());
        }
        if (stagingLib != null) {
            detailStaging.setText("Library " + stagingLib.getLibraryId() + " (" + stagingLib.getPath() + ")");
        } else {
            detailStaging.setText("-");
        }
        
        if (app.isInstalled()) {
            detailStatus.setStyle("-fx-text-fill: #a4d007;");
        } else {
            detailStatus.setStyle("-fx-text-fill: #ff9900;");
        }
        
        stagingActions.setVisible(true);
    }

    private void clearDetails() {
        detailName.setText("-");
        detailAppId.setText("-");
        detailInstallDir.setText("-");
        detailInstallPath.setText("-");
        detailStatus.setText("-");
        detailStaging.setText("-");
        detailStatus.setStyle("");
        stagingActions.setVisible(false);
    }

    private void updateAppList(List<SteamApp> apps) {
        appListView.getItems().setAll(apps != null ? apps : new ArrayList<>());
    }
}
