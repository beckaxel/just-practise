using Avalonia.Controls;

namespace JustPractise.App.Keys;

public sealed partial class RootGeneratorToolView : UserControl
{
    public RootGeneratorToolView() => InitializeComponent();

    /// <summary>Stapel und „Nächste Karte“; das Hauptfenster prüft, ob ein Tipp neben den Einstellungen sie trifft.</summary>
    public IReadOnlyList<Control> DrawTargets => [DeckButton, DrawButton];
}
