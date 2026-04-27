package io.github.mrfastwind.steamlibraryfixer.ui;

import io.github.mrfastwind.steamlibraryfixer.core.SteamApp;
import io.github.mrfastwind.steamlibraryfixer.core.SteamLibrary;
import io.github.mrfastwind.steamlibraryfixer.core.SteamPathResolver;

import javax.swing.*;
import javax.swing.event.DocumentEvent;
import javax.swing.event.DocumentListener;
import javax.swing.tree.DefaultMutableTreeNode;
import javax.swing.tree.DefaultTreeModel;
import java.awt.*;
import java.awt.event.ComponentEvent;
import java.awt.event.ComponentListener;
import java.awt.event.WindowAdapter;
import java.awt.event.WindowEvent;
import java.util.ArrayList;
import java.util.List;

public class Dashboard extends JFrame {

    private JTree libraryTree;
    private DefaultTreeModel treeModel;
    private DefaultMutableTreeNode rootNode;
    private JTextField searchField;
    private DefaultListModel<SteamApp> appListModel;
    private JList<SteamApp> appList;
    private JLabel statusLabel;
    private String currentSteamPath;
    private List<SteamApp> allApps = new ArrayList<>();

    public Dashboard() {
        this(null);
    }

    public Dashboard(String steamPath) {
        super("Steam Library Fixer");
        this.currentSteamPath = steamPath;
        setDefaultCloseOperation(JFrame.EXIT_ON_CLOSE);
        initUI();
        pack();
        setLocationRelativeTo(null);
        loadLibraries(currentSteamPath);
    }

    private void initUI() {
        setLayout(new BorderLayout());
        setResizable(true);

        JSplitPane splitPane = new JSplitPane(JSplitPane.HORIZONTAL_SPLIT);
        splitPane.setDividerLocation(250);
        splitPane.setOneTouchExpandable(true);
        splitPane.setResizeWeight(0.3);

        rootNode = new DefaultMutableTreeNode("Steam Libraries");
        treeModel = new DefaultTreeModel(rootNode);
        libraryTree = new JTree(treeModel);
        libraryTree.setRootVisible(true);
        JScrollPane treeScroll = new JScrollPane(libraryTree);
        treeScroll.setMinimumSize(new java.awt.Dimension(150, 100));

        JPanel rightPanel = new JPanel(new BorderLayout());

        JPanel searchPanel = new JPanel(new BorderLayout());
        searchField = new JTextField();
        searchField.getDocument().addDocumentListener(new DocumentListener() {
            public void insertUpdate(DocumentEvent e) { filterApps(); }
            public void removeUpdate(DocumentEvent e) { filterApps(); }
            public void changedUpdate(DocumentEvent e) { filterApps(); }
        });
        searchPanel.add(new JLabel("Search: "), BorderLayout.WEST);
        searchPanel.add(searchField, BorderLayout.CENTER);
        rightPanel.add(searchPanel, BorderLayout.NORTH);

        appListModel = new DefaultListModel<>();
        appList = new JList<>(appListModel);
        JScrollPane appScroll = new JScrollPane(appList);
        appScroll.setMinimumSize(new java.awt.Dimension(200, 100));
        rightPanel.add(appScroll, BorderLayout.CENTER);

        splitPane.setLeftComponent(treeScroll);
        splitPane.setRightComponent(rightPanel);
        add(splitPane, BorderLayout.CENTER);

        JToolBar statusBar = new JToolBar();
        statusLabel = new JLabel("Path: detecting...");
        statusBar.add(statusLabel);
        statusBar.addSeparator();
        JButton changePathButton = new JButton("Change Path");
        changePathButton.addActionListener(e -> changeSteamPath());
        statusBar.add(changePathButton);
        add(statusBar, BorderLayout.SOUTH);

        splitPane.addComponentListener(new java.awt.event.ComponentListener() {
            public void componentResized(java.awt.event.ComponentEvent e) {
                splitPane.revalidate();
                splitPane.repaint();
            }
            public void componentMoved(java.awt.event.ComponentEvent e) {}
            public void componentShown(java.awt.event.ComponentEvent e) {}
            public void componentHidden(java.awt.event.ComponentEvent e) {}
        });
    }

    private void loadLibraries(String steamPath) {
        rootNode.removeAllChildren();
        allApps.clear();
        appListModel.clear();

        List<SteamLibrary> libraries = SteamPathResolver.resolveLibraries(steamPath);
        if (libraries.isEmpty()) {
            statusLabel.setText("No Steam libraries found at: " + (steamPath != null ? steamPath : "default path"));
            treeModel.reload();
            return;
        }

        for (SteamLibrary lib : libraries) {
            DefaultMutableTreeNode libNode = new DefaultMutableTreeNode(lib);
            SteamPathResolver.loadAppsForLibrary(lib);
            for (SteamApp app : lib.getApps()) {
                libNode.add(new DefaultMutableTreeNode(app));
                allApps.add(app);
            }
            rootNode.add(libNode);
        }

        treeModel.reload();
        updateAppList(allApps);
        currentSteamPath = steamPath;
        SteamLibrary first = libraries.isEmpty() ? null : libraries.get(0);
        statusLabel.setText("Path: " + (first != null ? first.getPath() : "unknown"));
    }

    private void updateAppList(List<SteamApp> apps) {
        appListModel.clear();
        for (SteamApp app : apps) {
            appListModel.addElement(app);
        }
    }

    private void filterApps() {
        String query = searchField.getText().toLowerCase();
        if (query.isEmpty()) {
            updateAppList(allApps);
            return;
        }
        List<SteamApp> filtered = new ArrayList<>();
        for (SteamApp app : allApps) {
            if (app.getName().toLowerCase().contains(query) ||
                String.valueOf(app.getAppId()).contains(query)) {
                filtered.add(app);
            }
        }
        updateAppList(filtered);
    }

    private void changeSteamPath() {
        JFileChooser chooser = new JFileChooser();
        chooser.setFileSelectionMode(JFileChooser.DIRECTORIES_ONLY);
        int result = chooser.showOpenDialog(this);
        if (result == JFileChooser.APPROVE_OPTION) {
            String newPath = chooser.getSelectedFile().getAbsolutePath();
            loadLibraries(newPath);
        }
    }
}
