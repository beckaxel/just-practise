using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.Core.Instruments;

namespace JustPractise.App.Instruments;

/// <summary>
/// Für welches Instrument die App gerade arbeitet. Bibliothek, Player und Metronom speichern unter
/// <see cref="Instrument"/> und laden neu, wenn es wechselt.
/// </summary>
/// <param name="instrument">die Kennung beim Start</param>
public sealed partial class InstrumentScope(string? instrument = null) : ObservableObject
{
    /// <summary>Die Kennung des gewählten Instruments; <c>null</c> für das Hauptinstrument oder solange es keines gibt.</summary>
    [ObservableProperty]
    public partial string? Instrument { get; set; } = instrument;

    /// <summary>Sein Tonumfang, wie er in den Noten steht; <c>null</c>, solange keines gewählt ist.</summary>
    [ObservableProperty]
    public partial NoteRange? Range { get; set; }

    /// <summary>Die Kennung seiner Vorlage wie <c>viola</c>; <c>null</c> bei einem selbst angelegten oder keinem.</summary>
    [ObservableProperty]
    public partial string? Template { get; set; }
}
