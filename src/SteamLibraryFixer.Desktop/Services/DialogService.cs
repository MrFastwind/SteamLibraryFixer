using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using SteamLibraryFixer.Core.Steam;

namespace SteamLibraryFixer.Desktop.Services;

public sealed class DialogService : IDialogService
{
    private readonly Window _owner;

    public DialogService(Window owner) => _owner = owner;

    public async Task<bool> ConfirmAsync(string title, string message)
    {
        var dialog = BuildDialog(title, message, showCancel: true);
        return await dialog.ShowDialog<bool>(_owner);
    }

    public async Task InfoAsync(string title, string message)
    {
        var dialog = BuildDialog(title, message, showCancel: false);
        await dialog.ShowDialog<bool>(_owner);
    }

    public async Task<string?> PickFolderAsync(string title, string? startPath)
    {
        var options = new FolderPickerOpenOptions
        {
            Title = title,
            AllowMultiple = false
        };
        if (!string.IsNullOrEmpty(startPath) && Directory.Exists(startPath))
            options.SuggestedStartLocation = await _owner.StorageProvider.TryGetFolderFromPathAsync(startPath);

        var folders = await _owner.StorageProvider.OpenFolderPickerAsync(options);
        if (folders.Count == 0) return null;
        return folders[0].TryGetLocalPath();
    }

    public async Task<bool> ShowNoticeAsync()
    {
        var text = new TextBlock
        {
            Text = HelpContent.Disclaimer,
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brush.Parse("#c7d5e0"),
            LineHeight = 19
        };
        var scroll = new ScrollViewer
        {
            Content = text,
            MaxHeight = 460,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
        };

        var accept = new Button { Content = "I Understand and Accept", MinWidth = 200, IsDefault = true };
        var exit = new Button { Content = "Exit", MinWidth = 90 };
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        buttons.Children.Add(accept);
        buttons.Children.Add(exit);

        var panel = new StackPanel { Margin = new Avalonia.Thickness(20), Spacing = 16 };
        var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        header.Children.Add(CreateIcon(44));
        header.Children.Add(new TextBlock
        {
            Text = "Before you continue",
            FontSize = 20,
            FontWeight = FontWeight.Bold,
            Foreground = Brush.Parse("#eaf3fb"),
            VerticalAlignment = VerticalAlignment.Center
        });
        panel.Children.Add(header);
        panel.Children.Add(scroll);
        panel.Children.Add(buttons);

        var dialog = new Window
        {
            Title = "Notice — Steam Library Fixer",
            Icon = LoadWindowIcon(),
            Content = panel,
            Width = 780,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            Background = Brush.Parse("#1b2838")
        };
        accept.Click += (_, _) => dialog.Close(true);
        exit.Click += (_, _) => dialog.Close(false);
        return await dialog.ShowDialog<bool>(_owner);
    }

    public async Task ShowAboutAsync()
    {
        var panel = new StackPanel { Margin = new Avalonia.Thickness(20), Spacing = 10 };
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14 };
        titleRow.Children.Add(CreateIcon(64));
        titleRow.Children.Add(new TextBlock
        {
            Text = $"{HelpContent.AppName} {HelpContent.Version}",
            FontSize = 22,
            FontWeight = FontWeight.Bold,
            Foreground = Brush.Parse("#66c0f2"),
            VerticalAlignment = VerticalAlignment.Center
        });
        panel.Children.Add(titleRow);
        panel.Children.Add(new TextBlock
        {
            Text = $"Author: {HelpContent.Author}  ·  License: {HelpContent.LicenseName}",
            Foreground = Brush.Parse("#c7d5e0")
        });
        panel.Children.Add(new TextBlock
        {
            Text = "Cross-platform Steam library and manifest utility for Linux and Windows. Not affiliated with or endorsed by Valve Corporation. Steam is a trademark of Valve Corporation.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brush.Parse("#8f98a0")
        });

        var links = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        var repoButton = new Button { Content = $"GitHub Repository: {HelpContent.RepositoryUrl}" };
        repoButton.Click += (_, _) => SteamUris.OpenUri(HelpContent.RepositoryUrl);
        var githubButton = new Button { Content = $"GitHub Profile: {HelpContent.GitHubProfileUrl}" };
        githubButton.Click += (_, _) => SteamUris.OpenUri(HelpContent.GitHubProfileUrl);
        links.Children.Add(repoButton);
        links.Children.Add(githubButton);
        panel.Children.Add(links);

        panel.Children.Add(new TextBlock
        {
            Text = "Dependencies",
            FontSize = 15,
            FontWeight = FontWeight.Bold,
            Foreground = Brush.Parse("#c7d5e0"),
            Margin = new Avalonia.Thickness(0, 8, 0, 0)
        });

        var depsScroll = new ScrollViewer
        {
            MaxHeight = 330,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
        };
        var depsPanel = new StackPanel { Spacing = 6 };
        foreach (var dep in HelpContent.Dependencies)
        {
            depsPanel.Children.Add(new TextBlock
            {
                Text = $"• {dep.Name} {dep.Version} — {dep.License}\n  {dep.Url}",
                TextWrapping = TextWrapping.Wrap,
                Foreground = Brush.Parse("#c7d5e0"),
                FontSize = 12
            });
        }
        depsPanel.Children.Add(new TextBlock
        {
            Text = "All dependencies use licenses compatible with this project's MIT License. See THIRD-PARTY-NOTICES.md and LICENSE in the repository.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brush.Parse("#8f98a0"),
            FontSize = 12,
            Margin = new Avalonia.Thickness(0, 6, 0, 0)
        });
        depsScroll.Content = depsPanel;
        panel.Children.Add(depsScroll);

        var close = new Button { Content = "Close", MinWidth = 90, HorizontalAlignment = HorizontalAlignment.Right, IsDefault = true };
        panel.Children.Add(close);

        var dialog = new Window
        {
            Title = "About Steam Library Fixer",
            Icon = LoadWindowIcon(),
            Content = panel,
            Width = 700,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            Background = Brush.Parse("#1b2838")
        };
        close.Click += (_, _) => dialog.Close();
        await dialog.ShowDialog(_owner);
    }

    public async Task ShowGuideAsync()
    {
        string all = HelpContent.UsageGuide + "\n\n" + new string('─', 60) + "\n\n" + HelpContent.TroubleshootGuide;
        var text = new TextBlock
        {
            Text = all,
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brush.Parse("#c7d5e0"),
            LineHeight = 20
        };
        var scroll = new ScrollViewer
        {
            Content = text,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
        };

        var close = new Button { Content = "Close", MinWidth = 90, HorizontalAlignment = HorizontalAlignment.Right, IsDefault = true };
        var panel = new DockPanel { Margin = new Avalonia.Thickness(20) };
        DockPanel.SetDock(close, Dock.Bottom);
        panel.Children.Add(close);
        panel.Children.Add(scroll);

        var dialog = new Window
        {
            Title = "Guides — In a Nutshell",
            Icon = LoadWindowIcon(),
            Content = panel,
            Width = 760,
            Height = 680,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = Brush.Parse("#1b2838")
        };
        close.Click += (_, _) => dialog.Close();
        await dialog.ShowDialog(_owner);
    }

    private static Bitmap? LoadIconBitmap()
    {
        try
        {
            return new Bitmap(AssetLoader.Open(new Uri("avares://SteamLibraryFixer.Desktop/Assets/app-icon.png")));
        }
        catch
        {
            return null;
        }
    }

    private static Avalonia.Controls.Image CreateIcon(double size) => new()
    {
        Source = LoadIconBitmap(),
        Width = size,
        Height = size,
        VerticalAlignment = VerticalAlignment.Center
    };

    private static WindowIcon? LoadWindowIcon()
    {
        try
        {
            return new WindowIcon(AssetLoader.Open(new Uri("avares://SteamLibraryFixer.Desktop/Assets/app-icon.png")));
        }
        catch
        {
            return null;
        }
    }

    private static Window BuildDialog(string title, string message, bool showCancel)
    {
        var text = new TextBlock
        {
            Text = message,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 620
        };
        var messageScroll = new ScrollViewer
        {
            Content = text,
            MaxHeight = 420,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
        };

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        var ok = new Button { Content = showCancel ? "Apply" : "OK", MinWidth = 90, IsDefault = true };
        buttons.Children.Add(ok);
        Button? cancelButton = null;
        if (showCancel)
        {
            cancelButton = new Button { Content = "Cancel", MinWidth = 90, IsCancel = true };
            buttons.Children.Add(cancelButton);
        }

        var panel = new StackPanel { Margin = new Avalonia.Thickness(16), Spacing = 14 };
        panel.Children.Add(messageScroll);
        panel.Children.Add(buttons);

        var dialog = new Window
        {
            Title = title,
            Icon = LoadWindowIcon(),
            Content = panel,
            Width = 680,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };

        ok.Click += (_, _) => dialog.Close(true);
        if (cancelButton != null)
            cancelButton.Click += (_, _) => dialog.Close(false);

        return dialog;
    }
}
