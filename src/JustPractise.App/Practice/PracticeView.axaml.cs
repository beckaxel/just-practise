using Avalonia.Controls;
using Avalonia.Interactivity;

namespace JustPractise.App.Practice;

/// <summary>Der gemeinsame Rahmen aller Übungen im Modus „Üben“.</summary>
public sealed partial class PracticeView : UserControl
{
    /// <summary>Schmaler werden die Knöpfe links und rechts kleiner.</summary>
    private const double NarrowWidth = 620;

    public PracticeView() => InitializeComponent();

    /// <summary>Ein anderer Schritt der Einstellungen beginnt oben, auch wenn der vorige gescrollt war.</summary>
    private void OnStepClick(object? sender, RoutedEventArgs e) => SetupScroll.Offset = default;

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        var narrow = Bounds.Width < NarrowWidth;
        Classes.Set("narrow", narrow);

        // Beide Ränder gleich breit, damit die Zahl der Aufgaben in der Mitte bleibt.
        var side = narrow ? 160 : 206;
        StartRow.ColumnDefinitions[0].MinWidth = side;
        StartRow.ColumnDefinitions[2].MinWidth = side;
        ResumePanel.Width = side - 10;
    }
}
