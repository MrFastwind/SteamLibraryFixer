using SteamLibraryFixer.Core.Steam;
using SteamLibraryFixer.Core.Vdf;

namespace SteamLibraryFixer.Core.Tests;

public class CompatToolResolverTests
{
    [Fact]
    public void ReadsPerAppCompatToolAndMarksRuntimes()
    {
        if (!CompatToolResolver.IsLinux) return;

        using var temp = TempSteamTree.Create();
        temp.AddLibrary(0, "steam");
        temp.AddManifest(0, 730, "Counter-Strike 2", "cs2", installed: true, stateFlags: 4, sizeOnDisk: 100);
        temp.AddManifest(0, 3658110, "Proton 9.0", "Proton 9.0", installed: true, stateFlags: 4, sizeOnDisk: 100);

        string configDir = Path.Combine(temp.Root, "config");
        Directory.CreateDirectory(configDir);
        File.WriteAllText(Path.Combine(configDir, "config.vdf"), """
            "InstallConfigStore"
            {
                "Software"
                {
                    "Valve"
                    {
                        "Steam"
                        {
                            "CompatToolMapping"
                            {
                                "730"
                                {
                                    "name" "proton_experimental"
                                    "config" ""
                                    "priority" "250"
                                }
                            }
                        }
                    }
                }
            }
            """);

        var parsed = VdfReader.ReadFile(Path.Combine(configDir, "config.vdf"));
        Assert.NotNull(parsed);
        var direct = CompatToolResolver.ReadCompatToolMapping(temp.Root);
        Assert.True(direct.ContainsKey(730), "mapping keys: " + string.Join(",", direct.Keys));

        var index = SteamPathResolver.CreateLibraryIndex(temp.Root);
        var game = index.GetAppById(730)!;
        Assert.Equal("proton_experimental", game.CompatTool);
        Assert.False(game.IsRuntime);

        var proton = index.GetAppById(3658110)!;
        Assert.True(proton.IsRuntime);
    }
}
