using Avalonia.Controls;

namespace JustPractise.App.Metronome;

public sealed partial class MetronomeMoreView : UserControl
{
    /// <summary>Darunter passen Tempo, „Automatisch steigern“ und Tap nicht mehr nebeneinander.</summary>
    private const double NarrowWidth = 1120;

    public MetronomeMoreView()
    {
        InitializeComponent();
        SizeChanged += (_, e) => PlaceTap(e.NewSize.Width < NarrowWidth);
    }

    /// <summary>In schmalen Fenstern steht Tap neben dem Tempo und „Automatisch steigern“ darunter, sonst ganz rechts.</summary>
    private void PlaceTap(bool isNarrow)
    {
        var groups = TempoRow.Children;
        var (tap, speedUp) = (groups.IndexOf(TapPart), groups.IndexOf(SpeedUp));
        if (tap < speedUp != isNarrow)
        {
            groups.Move(tap, speedUp);
        }
    }
}
