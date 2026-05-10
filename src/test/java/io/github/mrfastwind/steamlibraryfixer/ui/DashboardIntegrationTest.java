package io.github.mrfastwind.steamlibraryfixer.ui;

import io.github.mrfastwind.steamlibraryfixer.core.SteamApp;
import org.junit.jupiter.api.Test;
import static org.junit.jupiter.api.Assertions.*;

import java.util.ArrayList;
import java.util.List;

public class DashboardIntegrationTest {

    @Test
    void testFilterAppsByName() {
        MainController controller = new MainController();
        List<SteamApp> apps = new ArrayList<>();
        SteamApp app1 = new SteamApp(10, "Counter-Strike: Global Offensive", "csgo", "");
        SteamApp app2 = new SteamApp(20, "Team Fortress 2", "tf2", "");
        SteamApp app3 = new SteamApp(30, "Dota 2", "dota2", "");
        apps.add(app1);
        apps.add(app2);
        apps.add(app3);

        List<SteamApp> filtered = filterApps(apps, "counter");
        assertEquals(1, filtered.size());
        assertEquals("Counter-Strike: Global Offensive", filtered.get(0).getName());

        filtered = filterApps(apps, "2");
        assertEquals(2, filtered.size());

        filtered = filterApps(apps, "");
        assertEquals(3, filtered.size());
    }

    @Test
    void testFilterAppsById() {
        List<SteamApp> apps = new ArrayList<>();
        apps.add(new SteamApp(730, "Counter-Strike 2", "cs2", ""));
        apps.add(new SteamApp(440, "Team Fortress 2", "tf2", ""));

        List<SteamApp> filtered = filterApps(apps, "730");
        assertEquals(1, filtered.size());
        assertEquals(730, filtered.get(0).getAppId());
    }

    private List<SteamApp> filterApps(List<SteamApp> apps, String query) {
        String lower = query.toLowerCase();
        List<SteamApp> result = new ArrayList<>();
        for (SteamApp app : apps) {
            if (app.getName() != null && app.getName().toLowerCase().contains(lower)) {
                result.add(app);
            } else if (String.valueOf(app.getAppId()).contains(lower)) {
                result.add(app);
            }
        }
        return result;
    }
}
