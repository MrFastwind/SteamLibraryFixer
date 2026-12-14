using Avalonia.Controls;
using SteamLibraryFixer.Desktop.ViewModels;

namespace SteamLibraryFixer.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Opened += async (_, _) =>
        {
            if (DataContext is MainViewModel vm)
                await vm.InitializeAsync();
        };
    }
}
