using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;

namespace JustPractise.App.Metronome;

public sealed partial class MetronomeView : UserControl
{
    /// <summary>Zeigt auch Schläge und Unterteilung; im Streifen der neuen Oberfläche stehen sie schon darüber.</summary>
    public static readonly StyledProperty<bool> ShowsRhythmProperty =
        AvaloniaProperty.Register<MetronomeView, bool>(nameof(ShowsRhythm), true);

    public MetronomeView() => InitializeComponent();

    public bool ShowsRhythm
    {
        get => GetValue(ShowsRhythmProperty);
        set => SetValue(ShowsRhythmProperty, value);
    }

    /// <summary>Voll sichtbar, wenn aktiv, sonst blass wie der zugehörige Knopf im Regler.</summary>
    public static IValueConverter ActiveOpacity { get; } =
        new FuncValueConverter<bool, double>(active => active ? 1 : 0.35);
}
