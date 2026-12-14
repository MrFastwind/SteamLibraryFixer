namespace SteamLibraryFixer.Desktop.Services;

public interface IDialogService
{
    Task<bool> ConfirmAsync(string title, string message);
    Task InfoAsync(string title, string message);
    Task<string?> PickFolderAsync(string title, string? startPath);
    Task<bool> ShowNoticeAsync();
    Task ShowAboutAsync();
    Task ShowGuideAsync();
}
