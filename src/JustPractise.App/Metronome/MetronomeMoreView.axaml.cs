using Avalonia.Controls;

namespace JustPractise.App.Metronome;

public sealed partial class MetronomeMoreView : UserControl
{
    /// <summary>Darunter passen Tempo, „Automatisch steigern“ und Tap nicht mehr nebeneinander.</summary>
    private const double NarrowWidth = 1034;

    /// <summary>Darunter ist selbst neben dem Tempo kein Platz für Tap.</summary>
    private const double TinyWidth = 500;

    public MetronomeMoreView()
    {
        InitializeComponent();
        SizeChanged += (_, e) =>
        {
            TempoRow.Classes.Set("narrow", e.NewSize.Width < NarrowWidth);
            TempoRow.Classes.Set("tiny", e.NewSize.Width < TinyWidth);
        };
    }
}
