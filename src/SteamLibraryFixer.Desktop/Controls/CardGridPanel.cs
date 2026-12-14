using Avalonia;
using Avalonia.Controls;

namespace SteamLibraryFixer.Desktop.Controls;

/// <summary>
/// Lays children out in equal-width columns that always fill the available width.
/// The column count and width are computed inside the layout pass, so cards track the
/// window exactly while it is being resized instead of catching up one frame later.
/// </summary>
public sealed class CardGridPanel : Panel
{
    public static readonly StyledProperty<double> TargetItemWidthProperty =
        AvaloniaProperty.Register<CardGridPanel, double>(nameof(TargetItemWidth), 170);

    static CardGridPanel()
    {
        AffectsMeasure<CardGridPanel>(TargetItemWidthProperty);
    }

    /// <summary>Preferred outer width of one item; actual items are this wide or wider.</summary>
    public double TargetItemWidth
    {
        get => GetValue(TargetItemWidthProperty);
        set => SetValue(TargetItemWidthProperty, value);
    }

    private int ColumnsFor(double width) =>
        Math.Max(1, (int)(width / Math.Max(1, TargetItemWidth)));

    protected override Size MeasureOverride(Size availableSize)
    {
        double width = double.IsInfinity(availableSize.Width)
            ? TargetItemWidth * Math.Max(1, Children.Count)
            : availableSize.Width;
        int columns = ColumnsFor(width);
        double itemWidth = width / columns;

        double total = 0, rowHeight = 0;
        int column = 0;
        foreach (var child in Children)
        {
            if (!child.IsVisible) continue;
            child.Measure(new Size(itemWidth, double.PositiveInfinity));
            rowHeight = Math.Max(rowHeight, child.DesiredSize.Height);
            if (++column == columns)
            {
                total += rowHeight;
                rowHeight = 0;
                column = 0;
            }
        }
        return new Size(width, total + rowHeight);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        int columns = ColumnsFor(finalSize.Width);
        double itemWidth = finalSize.Width / columns;

        var row = new List<Control>(columns);
        double y = 0;
        foreach (var child in Children)
        {
            if (!child.IsVisible) continue;
            row.Add(child);
            if (row.Count == columns) y = ArrangeRow(row, y, itemWidth);
        }
        if (row.Count > 0) y = ArrangeRow(row, y, itemWidth);
        return new Size(finalSize.Width, y);
    }

    private static double ArrangeRow(List<Control> row, double y, double itemWidth)
    {
        double height = 0;
        foreach (var child in row) height = Math.Max(height, child.DesiredSize.Height);
        for (int i = 0; i < row.Count; i++)
            row[i].Arrange(new Rect(i * itemWidth, y, itemWidth, height));
        row.Clear();
        return y + height;
    }
}
