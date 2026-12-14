using Avalonia;
using Avalonia.Controls;

namespace SteamLibraryFixer.Desktop.Controls;

/// <summary>Takes the width it is given and sets its height to width × <see cref="HeightRatio"/>.</summary>
public sealed class AspectRatioBox : Decorator
{
    public static readonly StyledProperty<double> HeightRatioProperty =
        AvaloniaProperty.Register<AspectRatioBox, double>(nameof(HeightRatio), 1);

    static AspectRatioBox()
    {
        AffectsMeasure<AspectRatioBox>(HeightRatioProperty);
    }

    public double HeightRatio
    {
        get => GetValue(HeightRatioProperty);
        set => SetValue(HeightRatioProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (double.IsInfinity(availableSize.Width)) return base.MeasureOverride(availableSize);
        var size = new Size(availableSize.Width, Math.Round(availableSize.Width * HeightRatio));
        Child?.Measure(size);
        return size;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = new Size(finalSize.Width, Math.Round(finalSize.Width * HeightRatio));
        Child?.Arrange(new Rect(size));
        return size;
    }
}
