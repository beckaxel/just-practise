using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace JustPractise.App.Practice;

/// <summary>Der gemeinsame Rahmen aller Übungen im Modus „Üben“.</summary>
public sealed partial class PracticeView : UserControl
{
    /// <summary>Schmaler stehen vom Ergebnis nur die Zahlen.</summary>
    private const double CompactWidth = 740;

    /// <summary>Niedriger passt die Übung nur mit einer niedrigeren Klaviatur ohne Scrollen.</summary>
    private const double LowHeight = 705;

    /// <summary>Noch niedriger wird es auch die Klaviatur noch einmal.</summary>
    private const double LowestHeight = 665;

    public PracticeView() => InitializeComponent();

    /// <summary>Eine andere Seite der Einstellungen beginnt oben, auch wenn die vorige gescrollt war.</summary>
    private void OnStepClick(object? sender, RoutedEventArgs e) => SetupScroll.Offset = default;

    /// <summary>
    /// Wie schmal es ist, muss vor dem Messen feststehen: Ändern sich Ränder und Breiten erst danach, bleiben Teile in
    /// der alten Größe und sind am Rand abgeschnitten.
    /// </summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        Classes.Set("compact", availableSize.Width < CompactWidth);
        Classes.Set("low", availableSize.Height is < LowHeight and >= LowestHeight);
        Classes.Set("lowest", availableSize.Height < LowestHeight);
        return base.MeasureOverride(availableSize);
    }
}
