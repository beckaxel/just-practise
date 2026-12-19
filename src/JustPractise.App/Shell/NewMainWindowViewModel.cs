using JustPractise.App.Instruments;

namespace JustPractise.App.Shell;

/// <summary>
/// Was die neue Oberfläche zeigt: die vorhandene App und dazu die Instrumente. Geht im Hauptfenster auf, sobald die
/// neue Oberfläche die alte ersetzt.
/// </summary>
public sealed class NewMainWindowViewModel
{
    public NewMainWindowViewModel(
        MainWindowViewModel shell,
        InstrumentsViewModel instruments,
        ThemeChoice theme,
        ToolStrips strips,
        ConnectionsViewModel connections,
        MasterVolumeViewModel master)
    {
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(connections);
        Shell = shell;
        Instruments = instruments;
        Theme = theme;
        Strips = strips;
        Connections = connections;
        Master = master;
        shell.Ticked += (_, _) => connections.Tick();
    }

    public MainWindowViewModel Shell { get; }

    public InstrumentsViewModel Instruments { get; }

    public ThemeChoice Theme { get; }

    /// <summary>Stimmgerät, Metronom, Grundton-Generator und Übetimer zum Ein- und Ausblenden.</summary>
    public ToolStrips Strips { get; }

    /// <summary>Mikrofon und MIDI in der Statusleiste.</summary>
    public ConnectionsViewModel Connections { get; }

    /// <summary>Die Gesamtlautstärke in der Statusleiste.</summary>
    public MasterVolumeViewModel Master { get; }
}
