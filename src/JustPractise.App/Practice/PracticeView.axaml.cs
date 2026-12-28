using Avalonia.Controls;
using Avalonia.Interactivity;

namespace JustPractise.App.Practice;

/// <summary>Der gemeinsame Rahmen aller Übungen im Modus „Üben“.</summary>
public sealed partial class PracticeView : UserControl
{
    /// <summary>Schmaler stehen neben AutoPlay vom Ergebnis nur die Zahlen.</summary>
    private const double CompactWidth = 890;

    /// <summary>Noch schmaler wird auch „Weiter“ kleiner.</summary>
    private const double NarrowWidth = 710;

    /// <summary>Ganz schmal, mit breit gezogener Liste daneben, fehlt das Zahnrad; die Wartezeit steht auch in den Einstellungen.</summary>
    private const double TinyWidth = 550;

    public PracticeView() => InitializeComponent();

    /// <summary>Ein anderer Schritt der Einstellungen beginnt oben, auch wenn der vorige gescrollt war.</summary>
    private void OnStepClick(object? sender, RoutedEventArgs e) => SetupScroll.Offset = default;

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        Classes.Set("compact", Bounds.Width < CompactWidth);
        Classes.Set("narrow", Bounds.Width < NarrowWidth);
        Classes.Set("tiny", Bounds.Width < TinyWidth);
    }
}
