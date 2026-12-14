using Avalonia.Controls;
using SteamLibraryFixer.Desktop.ViewModels;

namespace SteamLibraryFixer.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        GamesList.SizeChanged += (_, e) =>
        {
            if (DataContext is MainViewModel vm)
                vm.UpdateGridWidth(e.NewSize.Width);
        };
        Opened += async (_, _) =>
        {
            if (DataContext is MainViewModel vm)
            {
                vm.UpdateGridWidth(GamesList.Bounds.Width);
                await vm.InitializeAsync();
            }
        };
    }
}
