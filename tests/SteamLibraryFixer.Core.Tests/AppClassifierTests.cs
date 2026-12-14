using SteamLibraryFixer.Core.Models;
using SteamLibraryFixer.Core.Steam;

namespace SteamLibraryFixer.Core.Tests;

public class AppClassifierTests
{
    [Theory]
    [InlineData("Counter-Strike 2", "Game")]
    [InlineData("Dota 2", "Game")]
    [InlineData("Hades Original Soundtrack", "Soundtrack")]
    [InlineData("Bastion OST", "Soundtrack")]
    [InlineData("Steamworks Common Redistributables", "Software")]
    [InlineData("3DMark", "Software")]
    [InlineData("Wallpaper Engine", "Software")]
    [InlineData("Proton 9.0", "Runtime")]
    [InlineData("Steam Linux Runtime 3.0 (sniper)", "Runtime")]
    public void ClassifiesEntries(string name, string expected)
    {
        Assert.Equal(Enum.Parse<AppKind>(expected), AppClassifier.Classify(name));
    }

    [Fact]
    public void DoesNotTreatWordsContainingOstAsSoundtrack()
    {
        Assert.Equal(AppKind.Game, AppClassifier.Classify("Ghost Runner"));
        Assert.Equal(AppKind.Game, AppClassifier.Classify("Lost Castle"));
    }
}
