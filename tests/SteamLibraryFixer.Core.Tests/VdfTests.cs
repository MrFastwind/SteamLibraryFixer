using SteamLibraryFixer.Core.Vdf;

namespace SteamLibraryFixer.Core.Tests;

public class VdfTests
{
    private static string Fixture(string name) =>
        Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    [Fact]
    public void ParsesLibraryFoldersFixture()
    {
        var root = VdfReader.ReadFile(Fixture("libraryfolders.vdf"));
        Assert.NotNull(root);
        Assert.Equal("libraryfolders", root!.Value);
        Assert.Equal(2, root.Children.Count);
        Assert.Equal("/home/user/.local/share/Steam", root.Children[0].GetValue("path"));
        Assert.Equal("/mnt/secondary/SteamLibrary", root.Children[1].GetValue("path"));
    }

    [Fact]
    public void ParsesAppManifestFixture()
    {
        var root = VdfReader.ReadFile(Fixture("appmanifest_730.acf"));
        Assert.NotNull(root);
        Assert.Equal("AppState", root!.Value);
        Assert.Equal("730", root.GetValue("appid"));
        Assert.Equal("Counter-Strike: Global Offensive", root.GetValue("name"));
        Assert.Equal("Counter-Strike Global Offensive", root.GetValue("installdir"));
        Assert.Equal("17000000000", root.GetValue("SizeOnDisk"));
        Assert.Equal("205709710082221598", root.GetChild("MountedDepots")!.GetValue("731"));
    }

    [Fact]
    public void RoundTripsManifestWithoutLosingValues()
    {
        var root = VdfReader.ReadFile(Fixture("appmanifest_440.acf"))!;
        var text = VdfWriter.Default.Write(root);
        var reparsed = VdfReader.Read(text)!;

        Assert.Equal("440", reparsed.GetValue("appid"));
        Assert.Equal("Team Fortress 2", reparsed.GetValue("name"));
        Assert.Equal(root.Children.Count, reparsed.Children.Count);
    }

    [Fact]
    public void ParsesNestedContainers()
    {
        const string data = """
            "outer"
            {
                "inner"
                {
                    "key" "value"
                }
                "num" "42"
            }
            """;
        var root = VdfReader.Read(data)!;
        Assert.Equal("outer", root.Value);
        Assert.Equal("value", root.GetChild("inner")!.GetValue("key"));
        Assert.Equal("42", root.GetValue("num"));
    }

    [Fact]
    public void RejectsUnclosedContainer()
    {
        const string data = "\"outer\"\n{\n  \"key\" \"value\"\n";
        Assert.Throws<InvalidOperationException>(() => VdfReader.Read(data));
    }

    [Fact]
    public void RejectsUnterminatedQuotedField()
    {
        const string data = "\"outer\"\n{\n  \"key\" \"value\n}\n";
        Assert.Throws<InvalidOperationException>(() => VdfReader.Read(data));
    }

    [Fact]
    public void AtomicWriteLeavesNoTempFiles()
    {
        string dir = Path.Combine(Path.GetTempPath(), "slf-atomic-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string path = Path.Combine(dir, "test.vdf");
            var root = VdfReader.Read("\"root\" { \"key\" \"value\" }")!;
            VdfWriter.Default.Write(root, path);

            Assert.True(File.Exists(path));
            Assert.Equal("value", VdfReader.ReadFile(path)!.GetValue("key"));
            Assert.Empty(Directory.EnumerateFiles(dir, "*.slf-tmp-*"));
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch { }
        }
    }

    [Fact]
    public void TokenizesNumericTypes()
    {
        var tokens = VdfLexer.Tokenize("\"a\" \"12\"\n\"b\" \"1.5\"\n\"c\" \"text\"");
        Assert.Contains(tokens, t => t.Type == TokenType.Integer && t.Value == "12");
        Assert.Contains(tokens, t => t.Type == TokenType.Float && t.Value == "1.5");
        Assert.Contains(tokens, t => t.Type == TokenType.String && t.Value == "text");
    }
}
