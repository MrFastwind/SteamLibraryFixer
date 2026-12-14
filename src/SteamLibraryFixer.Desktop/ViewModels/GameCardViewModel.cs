using Avalonia.Media.Imaging;
using Avalonia.Platform;
using SteamLibraryFixer.Core.Models;

namespace SteamLibraryFixer.Desktop.ViewModels;

public sealed class GameCardViewModel : ViewModelBase
{
    private static readonly Lazy<Bitmap?> SharedFallbackIcon = new(() =>
    {
        try { return new Bitmap(AssetLoader.Open(new Uri("avares://SteamLibraryFixer.Desktop/Assets/app-icon.png"))); }
        catch { return null; }
    });

    private Bitmap? _capsule;
    private int _cardWidth = 150;
    private int _cardHeight = 225;

    public SteamApp App { get; }
    public string CapsulePath { get; }
    public string LibraryLabel { get; }
    public string StorageLabel { get; }
    public string StorageKey { get; }

    public GameCardViewModel(SteamApp app, string capsulePath, string libraryLabel, string storageLabel, string storageKey)
    {
        App = app;
        CapsulePath = capsulePath;
        LibraryLabel = libraryLabel;
        StorageLabel = storageLabel;
        StorageKey = storageKey;
    }

    public int AppId => App.AppId;
    public string Name => App.Name;

    public Bitmap? Capsule
    {
        get => _capsule;
        set => SetProperty(ref _capsule, value);
    }

    /// <summary>Application icon used only when no capsule/header art can be found locally or online.</summary>
    public Bitmap? FallbackIcon => SharedFallbackIcon.Value;

    public int CardWidth
    {
        get => _cardWidth;
        set
        {
            if (SetProperty(ref _cardWidth, value)) OnPropertyChanged(nameof(CardHeight));
        }
    }

    public int CardHeight
    {
        get => _cardHeight;
        set => SetProperty(ref _cardHeight, value);
    }

    public string SizeText => FormatBytes(App.SizeOnDisk);

    public string StateText
    {
        get
        {
            if (App.IsDownloadingState) return "Download incomplete";
            if (App.IsInstalledState && App.Installed) return "Installed";
            if (App.IsInstalledState) return "Installed (files missing)";
            return $"State {App.StateFlags}";
        }
    }

    public bool HasStateProblem => App.IsDownloadingState || App.StateFlags != 4 || App.StagingFolder != App.LibraryId;

    public string LibraryAndStorage => $"{LibraryLabel} · {StorageLabel}";

    public static string FormatBytes(long bytes) => SteamLibrary.FormatBytes(bytes);
}
