namespace JustPractise.Audio.Midi;

/// <summary>
/// MIDI-Ein- und -Ausgang des Systems. Der Eingang hört, solange er läuft, auf alle angeschlossenen Geräte, auch auf
/// später angesteckte, oder nur auf ein gewähltes (<see cref="UseInput"/>); die Noten kommen auf einem eigenen Thread an und warten in einer Schlange auf <see cref="TryRead"/>.
/// </summary>
/// <remarks>
/// <see cref="StartListening"/>, <see cref="StopListening"/> und <see cref="TryRead"/> kommen vom UI-Thread. <see cref="Inputs"/> und
/// <see cref="Outputs"/> dürfen jederzeit von beliebigen Threads kommen, <see cref="Send"/> auch, aber nicht gleichzeitig mit
/// einem zweiten <see cref="Send"/> (siehe <see cref="MidiTones"/>).
/// </remarks>
public interface IMidi : IDisposable
{
    /// <summary>Ob es auf diesem System MIDI gibt (Linux mit ALSA, Windows).</summary>
    bool IsAvailable { get; }

    bool IsRunning { get; }

    /// <summary>
    /// Jede empfangene Note, sofort auf dem Empfangs-Thread und zusätzlich zu <see cref="TryRead"/>. Wer zuhört, muss
    /// schnell fertig sein und darf keine Ausnahme werfen.
    /// </summary>
    event Action<MidiNote>? Received;

    /// <summary>Beginnt zu hören. Gibt zurück, ob das geklappt hat.</summary>
    bool StartListening();

    void StopListening();

    /// <summary>
    /// Hört nur noch auf dieses Gerät, auch wenn es erst später angesteckt wird; <c>null</c> für alle. Vom UI-Thread. Läuft
    /// der Eingang schon, beginnt er neu, und gehaltene Tasten gelten als losgelassen.
    /// </summary>
    void UseInput(string? name);

    /// <summary>Holt die nächste empfangene Note, ohne zu warten.</summary>
    bool TryRead(out MidiNote note);

    /// <summary>Die Namen der Geräte, die MIDI senden, so wie das System sie gerade kennt.</summary>
    IReadOnlyList<string> Inputs();

    /// <summary>Die Namen der Geräte, die MIDI annehmen, so wie das System sie gerade kennt.</summary>
    IReadOnlyList<string> Outputs();

    /// <summary>Schickt eine Kanalnachricht an das Gerät <paramref name="output"/>. Gibt zurück, ob es das Gerät gab.</summary>
    bool Send(string output, byte status, byte data1, byte data2);
}
