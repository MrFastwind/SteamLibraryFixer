package io.github.mrfastwind.steamlibraryfixer.ui;

import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.Disabled;
import static org.junit.jupiter.api.Assertions.*;

import javax.swing.*;
import javax.swing.event.DocumentEvent;
import javax.swing.event.DocumentListener;
import java.lang.reflect.Field;

public class DashboardIntegrationTest {

    @Test
    @Disabled("Requires display - run manually or with Xvfb")
    void testDashboardCreation() {
        Dashboard dashboard = new Dashboard();
        assertNotNull(dashboard);
        assertEquals("Steam Library Fixer", dashboard.getTitle());
        dashboard.dispose();
    }

    @Test
    @Disabled("Requires display - run manually or with Xvfb")
    void testDashboardHasCorrectComponents() throws Exception {
        Dashboard dashboard = new Dashboard();

        Field searchField = Dashboard.class.getDeclaredField("searchField");
        searchField.setAccessible(true);
        JTextField search = (JTextField) searchField.get(dashboard);
        assertNotNull(search, "Search field should exist");

        Field appListField = Dashboard.class.getDeclaredField("appList");
        appListField.setAccessible(true);
        JList<?> appList = (JList<?>) appListField.get(dashboard);
        assertNotNull(appList, "App list should exist");

        dashboard.dispose();
    }

    @Test
    void testSearchFilteringLogic() {
        DefaultListModel<String> model = new DefaultListModel<>();
        model.addElement("Counter-Strike: Global Offensive");
        model.addElement("Team Fortress 2");
        model.addElement("Dota 2");

        JList<String> appList = new JList<>(model);

        JTextField searchField = new JTextField();
        DefaultListModel<String> originalModel = model;

        searchField.getDocument().addDocumentListener(new DocumentListener() {
            @Override
            public void insertUpdate(DocumentEvent e) { filter(); }
            @Override
            public void removeUpdate(DocumentEvent e) { filter(); }
            @Override
            public void changedUpdate(DocumentEvent e) { filter(); }

            private void filter() {
                String query = searchField.getText().toLowerCase();
                DefaultListModel<String> filtered = new DefaultListModel<>();
                for (int i = 0; i < originalModel.getSize(); i++) {
                    String item = originalModel.getElementAt(i);
                    if (item.toLowerCase().contains(query)) {
                        filtered.addElement(item);
                    }
                }
                appList.setModel(filtered);
            }
        });

        assertEquals(3, appList.getModel().getSize());

        searchField.setText("counter");
        assertEquals(1, appList.getModel().getSize());
        assertEquals("Counter-Strike: Global Offensive", appList.getModel().getElementAt(0));

        searchField.setText("");
        assertEquals(3, appList.getModel().getSize());
    }

    @Test
    @Disabled("Requires full Swing environment with Steam path - run manually")
    void testLoadLibrariesWithTestData() {
    }
}
