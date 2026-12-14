using System.Runtime.CompilerServices;

namespace SteamLibraryFixer.Core.Tests;

internal static class TestSetup
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        // Keep filesystem-operation tests independent of whether Steam runs on the test machine.
        Environment.SetEnvironmentVariable("SLF_IGNORE_STEAM_GUARD", "1");
    }
}
