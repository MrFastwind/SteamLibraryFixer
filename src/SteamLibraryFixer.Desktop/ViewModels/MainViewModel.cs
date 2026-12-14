using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using SteamLibraryFixer.Core.Models;
using SteamLibraryFixer.Core.Steam;
using SteamLibraryFixer.Desktop.Services;

namespace SteamLibraryFixer.Desktop.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    public const string AllStorage = "All storage";

    private readonly IDialogService _dialogs;
    private SteamLibraryIndex _index = new("");
    private List<GameCardViewModel> _allCards = new();
    private string _steamPath = "";
    private string _searchText = "";
    private int _selectedStorageIndex;
    private string _selectedSort = "Name";
    private string _selectedCardSize = "Medium";
    private bool _showRuntimes;
    private bool _showNonGames;
    private double _gridWidth = 1000;
    private readonly Dictionary<string, string> _storageKeyByDisplay = new(StringComparer.Ordinal);
    private GameCardViewModel? _selectedGame;
    private SteamLibrary? _selectedTargetLibrary;
    private bool _isBusy;
    private string _statusText = "Idle";
    private string _progressText = "";
    private CancellationTokenSource? _imageCts;

    public ObservableCollection<GameCardViewModel> Games { get; } = new();
    public ObservableCollection<string> StorageFilterOptions { get; } = new();
    public ObservableCollection<string> SortOptions { get; } = new() { "Name", "App ID", "Size", "Library" };
    public ObservableCollection<string> CardSizeOptions { get; } = new() { "Small", "Medium", "Large" };
    public ObservableCollection<SteamLibrary> TargetLibraries { get; } = new();

    public IVmCommand RefreshCommand { get; }
    public RelayCommand SelectGameCommand { get; }
    public IVmCommand FixDownloadCommand { get; }
    public IVmCommand MoveGameCommand { get; }
    public IVmCommand MoveStagingCommand { get; }
    public IVmCommand ChangePathCommand { get; }
    public IVmCommand BrowseFilesCommand { get; }
    public IVmCommand VerifyFilesCommand { get; }
    public IVmCommand RestoreBackupCommand { get; }
    public IVmCommand AuditLibraryCommand { get; }
    public IVmCommand AboutCommand { get; }
    public IVmCommand GuideCommand { get; }

    public MainViewModel(IDialogService dialogs)
    {
        _dialogs = dialogs;
        RefreshCommand = new AsyncRelayCommand(ReloadAsync, () => !IsBusy && !string.IsNullOrEmpty(SteamPath), HandleUnexpectedAsync);
        SelectGameCommand = new RelayCommand(p => { if (p is GameCardViewModel card) SelectedGame = card; });
        FixDownloadCommand = new AsyncRelayCommand(FixDownloadAsync, () => !IsBusy && SelectedGame != null, HandleUnexpectedAsync);
        MoveGameCommand = new AsyncRelayCommand(MoveGameAsync, () => !IsBusy && SelectedGame != null && SelectedTargetLibrary != null, HandleUnexpectedAsync);
        MoveStagingCommand = new AsyncRelayCommand(MoveStagingAsync, () => !IsBusy && SelectedGame != null && SelectedTargetLibrary != null, HandleUnexpectedAsync);
        ChangePathCommand = new AsyncRelayCommand(ChangePathAsync, () => !IsBusy, HandleUnexpectedAsync);
        BrowseFilesCommand = new RelayCommand(BrowseFiles, () => SelectedGame != null);
        VerifyFilesCommand = new AsyncRelayCommand(VerifyFilesAsync, () => SelectedGame != null, HandleUnexpectedAsync);
        RestoreBackupCommand = new AsyncRelayCommand(RestoreBackupAsync, () => !IsBusy && SelectedGame != null, HandleUnexpectedAsync);
        AuditLibraryCommand = new AsyncRelayCommand(AuditLibraryAsync, () => !IsBusy && !string.IsNullOrEmpty(SteamPath), HandleUnexpectedAsync);
        AboutCommand = new AsyncRelayCommand(() => _dialogs.ShowAboutAsync(), onError: HandleUnexpectedAsync);
        GuideCommand = new AsyncRelayCommand(() => _dialogs.ShowGuideAsync(), onError: HandleUnexpectedAsync);
    }

    private async Task HandleUnexpectedAsync(Exception ex) =>
        await _dialogs.InfoAsync("Unexpected error", ex.Message);

    public string SteamPath
    {
        get => _steamPath;
        private set
        {
            if (SetProperty(ref _steamPath, value)) RefreshCommand.RaiseCanExecuteChanged();
        }
    }

    public string SearchText
    {
        get => _searchText;
        set { if (SetProperty(ref _searchText, value)) ApplyFilter(); }
    }

    public int SelectedStorageIndex
    {
        get => _selectedStorageIndex;
        set
        {
            if (_selectedStorageIndex == value) return;
            _selectedStorageIndex = value;
            OnPropertyChanged();
            ApplyFilter();
        }
    }

    public string SelectedSort
    {
        get => _selectedSort;
        set { if (SetProperty(ref _selectedSort, value)) ApplyFilter(); }
    }

    public string SelectedCardSize
    {
        get => _selectedCardSize;
        set
        {
            if (!SetProperty(ref _selectedCardSize, value)) return;
            UpdateCardDimensions();
        }
    }

    public bool IsLinux => CompatToolResolver.IsLinux;

    public bool ShowRuntimes
    {
        get => _showRuntimes;
        set
        {
            if (SetProperty(ref _showRuntimes, value)) ApplyFilter();
        }
    }

    public bool ShowNonGames
    {
        get => _showNonGames;
        set
        {
            if (SetProperty(ref _showNonGames, value)) ApplyFilter();
        }
    }

    /// <summary>Recomputes card width/height from available width so the grid fills the panel.</summary>
    public void UpdateGridWidth(double width)
    {
        if (width <= 0) return;
        _gridWidth = width;
        UpdateCardDimensions();
    }

    private void UpdateCardDimensions()
    {
        int targetWidth = CardTargetWidth(SelectedCardSize);
        const int gutter = 16; // ListBoxItem margin + padding per card
        double available = Math.Max(160, _gridWidth - 24); // ListBox horizontal padding + small slack
        int columns = Math.Max(1, (int)(available / (targetWidth + gutter)));
        int cardWidth = Math.Max(80, (int)(available / columns) - gutter);
        int cardHeight = (int)Math.Round(cardWidth * 1.5);
        foreach (var card in _allCards)
        {
            card.CardWidth = cardWidth;
            card.CardHeight = cardHeight;
        }
    }

    private static int CardTargetWidth(string size) => size switch
    {
        "Small" => 110,
        "Large" => 190,
        _ => 150
    };

    public GameCardViewModel? SelectedGame
    {
        get => _selectedGame;
        set
        {
            if (!SetProperty(ref _selectedGame, value)) return;
            OnPropertyChanged(nameof(HasSelectedGame));
            OnPropertyChanged(nameof(SelectedDetails));
            OnPropertyChanged(nameof(SelectedStagingLabel));
            FixDownloadCommand.RaiseCanExecuteChanged();
            MoveGameCommand.RaiseCanExecuteChanged();
            MoveStagingCommand.RaiseCanExecuteChanged();
            OnPropertyChanged(nameof(TargetSpaceInfo));
            OnPropertyChanged(nameof(HasSpaceWarning));
            BrowseFilesCommand.RaiseCanExecuteChanged();
            VerifyFilesCommand.RaiseCanExecuteChanged();
            RestoreBackupCommand.RaiseCanExecuteChanged();
        }
    }

    public bool HasSelectedGame => SelectedGame != null;

    public SteamLibrary? SelectedTargetLibrary
    {
        get => _selectedTargetLibrary;
        set
        {
            if (!SetProperty(ref _selectedTargetLibrary, value)) return;
            MoveGameCommand.RaiseCanExecuteChanged();
            MoveStagingCommand.RaiseCanExecuteChanged();
            OnPropertyChanged(nameof(TargetSpaceInfo));
            OnPropertyChanged(nameof(HasSpaceWarning));
        }
    }

    public bool HasSpaceWarning
    {
        get
        {
            if (SelectedGame == null || SelectedTargetLibrary == null) return false;
            long need = SelectedGame.App.SizeOnDisk;
            long free = SelectedTargetLibrary.FreeSpaceBytes;
            return need > 0 && free > 0 && free < need;
        }
    }

    public string TargetSpaceInfo
    {
        get
        {
            if (SelectedGame == null || SelectedTargetLibrary == null) return "";
            long need = SelectedGame.App.SizeOnDisk;
            long free = SelectedTargetLibrary.FreeSpaceBytes;
            string text = $"Space information: game size {SteamLibrary.FormatBytes(need)} · target free {SteamLibrary.FormatBytes(free)}";
            return HasSpaceWarning
                ? text + " — WARNING: target disk has less free space than the game size."
                : text + " (enough space for game files).";
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (!SetProperty(ref _isBusy, value)) return;
            RefreshCommand.RaiseCanExecuteChanged();
            FixDownloadCommand.RaiseCanExecuteChanged();
            MoveGameCommand.RaiseCanExecuteChanged();
            MoveStagingCommand.RaiseCanExecuteChanged();
            ChangePathCommand.RaiseCanExecuteChanged();
            OnPropertyChanged(nameof(TargetSpaceInfo));
            OnPropertyChanged(nameof(HasSpaceWarning));
            RestoreBackupCommand.RaiseCanExecuteChanged();
            AuditLibraryCommand.RaiseCanExecuteChanged();
        }
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string ProgressText
    {
        get => _progressText;
        private set => SetProperty(ref _progressText, value);
    }

    public string GameCountText => $"{Games.Count} of {_allCards.Count} games";

    public string SelectedDetails
    {
        get
        {
            if (SelectedGame == null) return "";
            var app = SelectedGame.App;
            string linuxInfo = IsLinux
                ? $"\nCompatibility tool: {app.CompatTool ?? "not configured"}" +
                  (app.IsRuntime ? "\nEntry type: Proton / runtime" : "")
                : "";
            return $"App ID: {app.AppId}\n" +
                   $"Type: {app.Kind}\n" +
                   $"Install dir: {app.InstallDir}\n" +
                   $"Install path: {app.InstallPath}\n" +
                   $"Size on disk: {GameCardViewModel.FormatBytes(app.SizeOnDisk)}\n" +
                   $"State flags: {app.StateFlags} ({SelectedGame.StateText})\n" +
                   $"Bytes downloaded: {GameCardViewModel.FormatBytes(app.BytesDownloaded)} / {GameCardViewModel.FormatBytes(app.BytesToDownload)}\n" +
                   $"Update result: {app.UpdateResult}\n" +
                   $"Manifest backup: {(SteamOperations.HasManifestBackup(app) ? "available (.bak)" : "none")}" +
                   linuxInfo;
        }
    }

    public string SelectedStagingLabel
    {
        get
        {
            if (SelectedGame == null) return "";
            var lib = _index.GetLibraryById(SelectedGame.App.StagingFolder);
            return lib != null ? $"Library {lib.LibraryId}: {lib.Path}" : $"Library {SelectedGame.App.StagingFolder} (not found)";
        }
    }

    public async Task InitializeAsync()
    {
        if (!ConfigStore.IsNoticeAccepted())
        {
            bool accepted = await _dialogs.ShowNoticeAsync();
            if (!accepted)
            {
                if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime lifetime)
                    lifetime.Shutdown();
                return;
            }
            ConfigStore.SetNoticeAccepted();
        }

        string? saved = ConfigStore.ReadSavedPath();
        string? selected = null;
        if (PathValidator.IsValidSteamPath(saved)) selected = saved;
        else
        {
            foreach (var path in SteamPathResolver.GetDefaultLibraryPaths())
            {
                if (!PathValidator.IsValidSteamPath(path)) continue;
                selected = path;
                ConfigStore.WriteSavedPath(path);
                break;
            }
        }

        if (selected == null)
        {
            StatusText = "Steam path not found. Use Change Path.";
            return;
        }
        await SetSteamPathAsync(selected, validate: false);
    }

    public async Task SetSteamPathAsync(string path, bool validate = true)
    {
        if (validate && !PathValidator.IsValidSteamPath(path))
        {
            await _dialogs.InfoAsync("Invalid path", $"Not a valid Steam installation:\n{path}");
            return;
        }
        ConfigStore.WriteSavedPath(path);
        SteamPath = path;
        await ReloadAsync();
    }

    private async Task ChangePathAsync()
    {
        string? path = await _dialogs.PickFolderAsync("Select Steam Installation Directory", string.IsNullOrEmpty(SteamPath) ? null : SteamPath);
        if (path != null) await SetSteamPathAsync(path);
    }

    public async Task ReloadAsync()
    {
        if (string.IsNullOrEmpty(SteamPath)) return;
        IsBusy = true;
        StatusText = "Loading libraries...";
        try
        {
            string path = SteamPath;
            var index = await Task.Run(() => SteamPathResolver.CreateLibraryIndex(path));
            _index = index;
            int? previouslySelected = SelectedGame?.AppId;
            BuildCardModels();
            RefreshFilterOptions();
            ApplyFilter();
            if (previouslySelected != null)
                SelectedGame = _allCards.FirstOrDefault(c => c.AppId == previouslySelected);
            else
                SelectedGame = Games.FirstOrDefault();

            int libCount = index.LibraryCount;
            int appCount = index.AppCount;
            StatusText = index.LibraryCount == 0
                ? $"No Steam libraries found at: {path}"
                : $"Loaded {appCount} apps from {libCount} libraries";
            OnPropertyChanged(nameof(TargetSpaceInfo));
            OnPropertyChanged(nameof(HasSpaceWarning));
            _ = LoadImagesAsync(_allCards);
        }
        catch (Exception ex)
        {
            StatusText = $"Load failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(GameCountText));
        }
    }

    private void BuildCardModels()
    {
        _allCards = new List<GameCardViewModel>();
        var storageCache = new Dictionary<string, (string Key, string Label)>(StringComparer.Ordinal);
        foreach (var app in _index.GetAllApps())
        {
            var lib = _index.GetLibraryById(app.LibraryId);
            string libPath = lib?.Path ?? "";
            string capsule = LibraryCacheResolver.GetCapsulePath(SteamPath, app.AppId) ?? "";
            string libraryLabel = lib != null ? $"Library {lib.LibraryId}" : "Unknown library";
            if (!storageCache.TryGetValue(libPath, out var storage))
            {
                string key = StorageInfo.GetStorageKey(libPath);
                string label = StorageInfo.GetStorageLabel(libPath);
                storage = (key, label);
                storageCache[libPath] = storage;
            }
            _allCards.Add(new GameCardViewModel(app, capsule, libraryLabel, storage.Label, storage.Key));
        }
        _allCards.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        UpdateCardDimensions();
    }

    private void RefreshFilterOptions()
    {
        StorageFilterOptions.Clear();
        _storageKeyByDisplay.Clear();
        StorageFilterOptions.Add(AllStorage);

        foreach (var card in _allCards)
        {
            if (_storageKeyByDisplay.ContainsKey(card.StorageLabel)) continue;
            _storageKeyByDisplay[card.StorageLabel] = card.StorageKey;
            StorageFilterOptions.Add(card.StorageLabel);
        }

        // Reset selector to index 0 ("All storage") and force two notifications so the
        // ComboBox visibly shows the default after the collection rebuild.
        _selectedStorageIndex = -1;
        OnPropertyChanged(nameof(SelectedStorageIndex));
        _selectedStorageIndex = 0;
        OnPropertyChanged(nameof(SelectedStorageIndex));

        int? previousTarget = SelectedTargetLibrary?.LibraryId;
        TargetLibraries.Clear();
        foreach (var lib in _index.GetAllLibraries().OrderBy(l => l.LibraryId))
            TargetLibraries.Add(lib);
        SelectedTargetLibrary = TargetLibraries.FirstOrDefault(l => l.LibraryId == previousTarget)
                                ?? TargetLibraries.FirstOrDefault(l => l.LibraryId != SelectedGame?.App.LibraryId)
                                ?? TargetLibraries.FirstOrDefault();
    }

    private static string StorageLabel(string libraryPath) =>
        SteamLibraryFixer.Core.Steam.StorageInfo.GetStorageLabel(libraryPath);

    public void ApplyFilter()
    {
        IEnumerable<GameCardViewModel> query = _allCards;

        if (!ShowRuntimes)
            query = query.Where(c => c.App.Kind != AppKind.Runtime && !c.App.IsRuntime);

        if (!ShowNonGames)
            query = query.Where(c => c.App.Kind == AppKind.Game || c.App.Kind == AppKind.Runtime);

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            string lower = SearchText.Trim().ToLowerInvariant();
            query = query.Where(c =>
                c.Name.ToLowerInvariant().Contains(lower) ||
                c.AppId.ToString().Contains(lower));
        }

        if (SelectedStorageIndex > 0 && SelectedStorageIndex < StorageFilterOptions.Count)
        {
            string selectedDisplay = StorageFilterOptions[SelectedStorageIndex];
            if (_storageKeyByDisplay.TryGetValue(selectedDisplay, out string? expectedKey))
                query = query.Where(c => c.StorageKey == expectedKey);
        }

        query = SelectedSort switch
        {
            "App ID" => query.OrderBy(c => c.AppId),
            "Size" => query.OrderByDescending(c => c.App.SizeOnDisk),
            "Library" => query.OrderBy(c => c.LibraryLabel).ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase),
            _ => query.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
        };

        var selectedId = SelectedGame?.AppId;
        Games.Clear();
        foreach (var card in query) Games.Add(card);
        if (selectedId != null)
        {
            var keep = Games.FirstOrDefault(c => c.AppId == selectedId);
            if (keep != null) SelectedGame = keep;
        }
        OnPropertyChanged(nameof(GameCountText));
    }

    private async Task LoadImagesAsync(List<GameCardViewModel> cards)
    {
        _imageCts?.Cancel();
        var cts = new CancellationTokenSource();
        _imageCts = cts;
        var token = cts.Token;
        using var gate = new SemaphoreSlim(4);

        var tasks = cards.Select(card => Task.Run(async () =>
        {
            if (token.IsCancellationRequested) return;
            await gate.WaitAsync(token);
            try
            {
                var bitmap = await ResolveCapsuleBitmapAsync(card.AppId, token);
                if (bitmap == null || token.IsCancellationRequested)
                {
                    bitmap?.Dispose();
                    return;
                }
                Dispatcher.UIThread.Post(() =>
                {
                    if (token.IsCancellationRequested)
                    {
                        bitmap.Dispose();
                        return;
                    }
                    card.Capsule = bitmap;
                });
            }
            catch (OperationCanceledException)
            {
                // Reload or filter replaced the image batch.
            }
            catch
            {
                // Leave placeholder on any image error.
            }
            finally
            {
                gate.Release();
            }
        }, token)).ToList();

        try { await Task.WhenAll(tasks); }
        catch (OperationCanceledException) { }
    }

    /// <summary>
    /// Image source order: cached high-res capsule → web high-res capsule (600x900) →
    /// local Steam cache high-res → local low-res fallback → web header art → app icon placeholder.
    /// </summary>
    private async Task<Bitmap?> ResolveCapsuleBitmapAsync(int appId, CancellationToken token)
    {
        // 1. Already downloaded high-quality capsule.
        string cached = ImageCacheService.GetCachedCapsulePath(appId);
        if (File.Exists(cached))
        {
            var cachedBmp = TryLoadBitmap(cached);
            if (cachedBmp != null && cachedBmp.PixelSize.Width >= 500) return cachedBmp;
            cachedBmp?.Dispose();
            try { File.Delete(cached); } catch { }
        }

        // 2. Web request for high-quality capsule first.
        string? fetched = null;
        try { fetched = await ImageCacheService.FetchCapsuleAsync(appId, token); }
        catch (OperationCanceledException) { throw; }
        catch { /* network unavailable */ }

        if (fetched != null)
        {
            var remoteBmp = TryLoadBitmap(fetched);
            if (remoteBmp != null && remoteBmp.PixelSize.Width >= 500) return remoteBmp;
            remoteBmp?.Dispose();
            try { File.Delete(fetched); } catch { }
        }

        Bitmap? localBmp = null;
        try
        {
            // 3. Local Steam cache high-res accepted immediately; low-res kept as later fallback.
            string? localPath = LibraryCacheResolver.GetCapsulePath(SteamPath, appId);
            if (localPath != null)
            {
                localBmp = TryLoadBitmap(localPath);
                if (localBmp != null && localBmp.PixelSize.Width >= 500)
                {
                    var high = localBmp;
                    localBmp = null;
                    return high;
                }
            }

            // 4. Web store capsule (616x353) for apps without a 600x900 library capsule.
            string? store = null;
            try { store = await ImageCacheService.FetchStoreCapsuleAsync(appId, token); }
            catch (OperationCanceledException) { throw; }
            catch { /* network unavailable */ }

            if (store != null)
            {
                var storeBmp = TryLoadBitmap(store);
                if (storeBmp != null && storeBmp.PixelSize.Width >= 500)
                {
                    localBmp?.Dispose();
                    localBmp = null;
                    return storeBmp;
                }
                storeBmp?.Dispose();
            }

            // 5. Low-resolution local art before header fallback.
            if (localBmp != null)
            {
                var low = localBmp;
                localBmp = null;
                return low;
            }

            // 6. Web header fallback when no local art was available at all.
            string? header = null;
            try { header = await ImageCacheService.FetchHeaderAsync(appId, token); }
            catch (OperationCanceledException) { throw; }
            catch { /* network unavailable */ }

            if (header != null)
            {
                var headerBmp = TryLoadBitmap(header);
                if (headerBmp != null) return headerBmp;
            }

            // 7. App icon placeholder remains when this returns null.
            return null;
        }
        catch (OperationCanceledException)
        {
            localBmp?.Dispose();
            throw;
        }
    }

    private static Bitmap? TryLoadBitmap(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            return new Bitmap(stream);
        }
        catch
        {
            return null;
        }
    }

    private void BrowseFiles()
    {
        var app = SelectedGame?.App;
        if (app == null) return;
        string target = Directory.Exists(app.InstallPath)
            ? app.InstallPath
            : Path.GetDirectoryName(app.ManifestPath) ?? "";
        if (!FileBrowser.OpenFolder(target))
            _ = _dialogs.InfoAsync("Folder unavailable", $"Folder does not exist:\n{target}");
    }

    private async Task VerifyFilesAsync()
    {
        var app = SelectedGame?.App;
        if (app == null) return;
        string uri = SteamUris.ValidateApp(app.AppId);
        if (SteamUris.OpenUri(uri))
            StatusText = $"Requested file validation for {app.Name} in Steam";
        else
            await _dialogs.InfoAsync("Steam unavailable", $"Could not open {uri}");
    }

    private async Task RestoreBackupAsync()
    {
        var card = SelectedGame;
        if (card == null) return;
        if (SteamProcessGuard.IsSteamRunning())
        {
            await _dialogs.InfoAsync("Steam is running", "Close Steam before restoring manifests.");
            return;
        }
        if (!SteamOperations.HasManifestBackup(card.App))
        {
            await _dialogs.InfoAsync("No backup", $"No .bak backup exists for:\n{card.App.ManifestPath}");
            return;
        }
        if (!await _dialogs.ConfirmAsync("Restore manifest backup",
                $"Replace current manifest with backup?\n\nManifest: {card.App.ManifestPath}\nBackup: {card.App.ManifestPath}.bak\n\nCurrent file is kept as .pre-restore.bak."))
            return;

        IsBusy = true;
        try
        {
            var result = await Task.Run(() => SteamOperations.RestoreManifestBackup(card.App));
            await _dialogs.InfoAsync(result.Success ? "Restored" : "Failed",
                result.Message + (result.Log.Count > 0 ? "\n\n" + string.Join("\n", result.Log) : ""));
            if (result.Success) await ReloadAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task AuditLibraryAsync()
    {
        IsBusy = true;
        StatusText = "Auditing libraries...";
        try
        {
            var report = await Task.Run(() => SteamOperations.AuditLibrary(_index));
            var lines = new List<string>();
            lines.AddRange(report.Summary);
            lines.Add("");
            lines.Add("Findings:");
            lines.AddRange(report.Issues.Select(i => $"[{i.Severity}] {i.Message}"));
            await _dialogs.InfoAsync("Library Audit", string.Join("\n", lines));
            StatusText = report.HasProblems ? "Audit finished with findings" : "Audit clean";
        }
        catch (Exception ex)
        {
            await _dialogs.InfoAsync("Audit failed", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task FixDownloadAsync()
    {
        var card = SelectedGame;
        if (card == null) return;
        if (SteamProcessGuard.IsSteamRunning())
        {
            await _dialogs.InfoAsync("Steam is running", "Close Steam before changing manifests or moving files.");
            return;
        }

        var plan = await Task.Run(() => SteamOperations.PlanFixDownloadState(_index, card.App));
        string text = FormatPlan(plan);
        if (plan.Errors.Count > 0) { await _dialogs.InfoAsync("Cannot fix", text); return; }
        if (!plan.CanApply) { await _dialogs.InfoAsync("Nothing to do", text); return; }
        if (!await _dialogs.ConfirmAsync(plan.Title, text)) return;

        await RunOperationAsync(
            () => SteamOperations.ApplyFixDownloadState(_index, card.App),
            "Fixing download state...");
    }

    private async Task MoveGameAsync()
    {
        var card = SelectedGame;
        var target = SelectedTargetLibrary;
        if (card == null || target == null) return;
        if (SteamProcessGuard.IsSteamRunning())
        {
            await _dialogs.InfoAsync("Steam is running", "Close Steam before moving game files.");
            return;
        }

        var plan = await Task.Run(() => SteamOperations.PlanMoveGame(_index, card.App, target));
        string text = FormatPlan(plan);
        if (plan.Errors.Count > 0) { await _dialogs.InfoAsync("Cannot move", text); return; }
        if (!await _dialogs.ConfirmAsync(plan.Title, text)) return;

        await RunOperationAsync(
            () => SteamOperations.ApplyMoveGame(_index, card.App, target, new Progress<string>(p => ProgressText = p)),
            "Moving game...");
    }

    private async Task MoveStagingAsync()
    {
        var card = SelectedGame;
        var target = SelectedTargetLibrary;
        if (card == null || target == null) return;
        if (SteamProcessGuard.IsSteamRunning())
        {
            await _dialogs.InfoAsync("Steam is running", "Close Steam before moving the staging location.");
            return;
        }

        var plan = await Task.Run(() => SteamOperations.PlanMoveStaging(_index, card.App, target));
        string text = FormatPlan(plan);
        if (plan.Errors.Count > 0) { await _dialogs.InfoAsync("Cannot move staging", text); return; }
        if (!plan.CanApply) { await _dialogs.InfoAsync("Nothing to do", text); return; }
        if (!await _dialogs.ConfirmAsync(plan.Title, text)) return;

        await RunOperationAsync(
            () => SteamOperations.ApplyMoveStaging(_index, card.App, target, new Progress<string>(p => ProgressText = p)),
            "Moving staging...");
    }

    private async Task RunOperationAsync(Func<OperationResult> operation, string busyText)
    {
        IsBusy = true;
        StatusText = busyText;
        try
        {
            var result = await Task.Run(operation);
            StatusText = result.Success ? result.Message : $"Failed: {result.Message}";
            string details = result.Message + (result.Log.Count > 0 ? "\n\n" + string.Join("\n", result.Log) : "");
            await _dialogs.InfoAsync(result.Success ? "Done" : "Failed", details);
            if (result.Success) await ReloadAsync();
        }
        catch (Exception ex)
        {
            StatusText = $"Failed: {ex.Message}";
            await _dialogs.InfoAsync("Failed", ex.Message);
        }
        finally
        {
            IsBusy = false;
            ProgressText = "";
        }
    }

    private static string FormatPlan(OperationPlan plan)
    {
        var lines = new List<string>();
        if (plan.Steps.Count > 0)
        {
            lines.Add("Actions:");
            lines.AddRange(plan.Steps.Select(s => "• " + s.Description));
        }
        if (plan.Warnings.Count > 0)
        {
            lines.Add("");
            lines.Add("Notes:");
            lines.AddRange(plan.Warnings.Select(w => "• " + w));
        }
        if (plan.Errors.Count > 0)
        {
            lines.Add("");
            lines.Add("Blocking problems:");
            lines.AddRange(plan.Errors.Select(e => "• " + e));
        }
        lines.Add("");
        lines.Add("Backups (.bak) are created before editing .acf / .vdf files.");
        return string.Join("\n", lines);
    }
}
