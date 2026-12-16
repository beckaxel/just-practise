using Avalonia;
using Avalonia.Controls;

namespace JustPractise.App.Metronome;

public sealed partial class MetronomeStripView : UserControl
{
    /// <summary>Aufgeklappt: größere Schlaganzeige ohne das Tempo, das dann darunter steht.</summary>
    public static readonly StyledProperty<bool> IsExpandedProperty =
        AvaloniaProperty.Register<MetronomeStripView, bool>(nameof(IsExpanded));

    public MetronomeStripView() => InitializeComponent();

    public bool IsExpanded
    {
        get => GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }
}
