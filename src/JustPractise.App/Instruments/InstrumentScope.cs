using CommunityToolkit.Mvvm.ComponentModel;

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
}
