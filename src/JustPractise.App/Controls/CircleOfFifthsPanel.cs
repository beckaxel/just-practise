using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Controls;

/// <summary>Legt alle Felder des Quintenzirkels übereinander auf dasselbe Quadrat; jedes zeichnet seinen Ausschnitt selbst.</summary>
public sealed class CircleOfFifthsPanel : Panel
{
    protected override Size MeasureOverride(Size availableSize)
    {
        var side = Math.Min(availableSize.Width, availableSize.Height);
        var size = new Size(side, side);
        foreach (var child in Children)
        {
            child.Measure(size);
        }

        return size;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var child in Children)
        {
            child.Arrange(new Rect(finalSize));
        }

        return finalSize;
    }
}
