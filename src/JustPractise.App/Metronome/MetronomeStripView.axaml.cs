using Avalonia.Controls;

namespace JustPractise.App.Metronome;

public sealed partial class MetronomeStripView : UserControl
{
    /// <summary>Darunter passen acht Punkte und die Knöpfe nicht mehr nebeneinander.</summary>
    private const double NarrowWidth = 856;

    public MetronomeStripView()
    {
        InitializeComponent();
        SizeChanged += (_, e) => Root.Classes.Set("narrow", e.NewSize.Width < NarrowWidth);
    }
}
