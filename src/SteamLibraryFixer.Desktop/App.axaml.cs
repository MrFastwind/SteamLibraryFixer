using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using SteamLibraryFixer.Desktop.Services;
using SteamLibraryFixer.Desktop.ViewModels;
using SteamLibraryFixer.Desktop.Views;

namespace SteamLibraryFixer.Desktop;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = new MainWindow();
            var dialogs = new DialogService(window);
            window.DataContext = new MainViewModel(dialogs);
            desktop.MainWindow = window;
        }
        base.OnFrameworkInitializationCompleted();
    }
}
