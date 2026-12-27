using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Interactivity;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>Der gemeinsame Rahmen aller Übungen im Modus „Üben“.</summary>
public sealed partial class PracticeView : UserControl
{
    /// <summary>Schmaler passen neben „Los“ keine zwei Takte mehr, die man lesen kann.</summary>
    private const double NarrowWidth = 620;

    public PracticeView() => InitializeComponent();

    /// <summary>Nur der erste Takt, für schmale Fenster.</summary>
    public static IValueConverter FirstBar { get; } =
        new FuncValueConverter<ScaleScore?, ScaleScore?>(score => score is null ? null : new ScaleScore(score.Fifths, [score.Bars[0]], 1));

    /// <summary>Ein anderer Schritt der Einstellungen beginnt oben, auch wenn der vorige gescrollt war.</summary>
    private void OnStepClick(object? sender, RoutedEventArgs e) => SetupScroll.Offset = default;

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        var narrow = Bounds.Width < NarrowWidth;
        Classes.Set("narrow", narrow);

        // Beide Ränder gleich breit, damit das Beispiel in der Mitte bleibt; schmal braucht es den Platz selbst.
        var side = narrow ? 160 : 206;
        StartRow.ColumnDefinitions[0].MinWidth = side;
        StartRow.ColumnDefinitions[2].MinWidth = side;
        ResumePanel.Width = side - 10;
    }
}
