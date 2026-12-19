using Avalonia.Controls;
using Avalonia.Data.Converters;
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

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        Classes.Set("narrow", Bounds.Width < NarrowWidth);
    }
}
