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
    private const double LowHeight = 741;

    /// <summary>Noch niedriger wird es auch die Klaviatur noch einmal.</summary>
    private const double LowestHeight = 701;

    /// <summary>Ab hier ist Platz für ein größeres Notensystem.</summary>
    private const double TallHeight = 886;

    /// <summary>Niedriger passen die Noten zum Hineinziehen nur kleiner unter das Notensystem.</summary>
    private const double FlatTilesHeight = 815;

    /// <summary>Niedriger passen sie gar nicht mehr darunter und stehen rechts daneben.</summary>
    private const double SideTilesHeight = 783;

    /// <summary>Niedriger hat das Ergebnis nur noch Platz für eine Zeile.</summary>
    private const double TinyHeight = 687;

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
        Classes.Set("tall", availableSize.Height >= TallHeight);
        Classes.Set("tiny", availableSize.Height < TinyHeight);
        Classes.Set("flatTiles", availableSize.Height is < FlatTilesHeight and >= SideTilesHeight);
        Classes.Set("sideTiles", availableSize.Height < SideTilesHeight);
        Classes.Set("low", availableSize.Height is < LowHeight and >= LowestHeight);
        Classes.Set("lowest", availableSize.Height < LowestHeight);
        return base.MeasureOverride(availableSize);
    }
}
