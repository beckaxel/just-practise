using JustPractise.App.Instruments;

namespace JustPractise.App.Shell;

/// <summary>
/// Was die neue Oberfläche zeigt: die vorhandene App und dazu die Instrumente. Geht im Hauptfenster auf, sobald die
/// neue Oberfläche die alte ersetzt.
/// </summary>
public sealed class NewMainWindowViewModel(MainWindowViewModel shell, InstrumentsViewModel instruments, ThemeChoice theme, ToolStrips strips)
{
    public MainWindowViewModel Shell { get; } = shell;

    public InstrumentsViewModel Instruments { get; } = instruments;

    public ThemeChoice Theme { get; } = theme;

    /// <summary>Stimmgerät, Metronom, Grundton-Generator und Übetimer zum Ein- und Ausblenden.</summary>
    public ToolStrips Strips { get; } = strips;
}
