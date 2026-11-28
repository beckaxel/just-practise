using Avalonia.Controls;
using Avalonia.Data.Converters;

namespace JustPractise.App.Metronome;

public sealed partial class MetronomeView : UserControl
{
    public MetronomeView() => InitializeComponent();

    /// <summary>Voll sichtbar, wenn aktiv, sonst blass wie der zugehörige Knopf im Regler.</summary>
    public static IValueConverter ActiveOpacity { get; } =
        new FuncValueConverter<bool, double>(active => active ? 1 : 0.35);
}
