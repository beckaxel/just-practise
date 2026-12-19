namespace JustPractise.Audio;

/// <summary>Das Ausgabegerät, wie es die Statusleiste sieht.</summary>
public interface IAudioDevice
{
    /// <summary>Ein echtes Gerät gibt Ton aus. Sonst läuft die App ohne Ton weiter.</summary>
    bool IsAvailable { get; }

    /// <summary>Name des Geräts, soweit bekannt.</summary>
    string? Name { get; }

    /// <summary>Verspätete Callbacks seit dem Öffnen (Prüfpunkt 1).</summary>
    long LateCallbacks { get; }

    /// <summary>Die Namen der Ausgabegeräte; leer, wenn das System keine meldet.</summary>
    IReadOnlyList<string> DeviceNames();

    /// <summary>
    /// Wechselt das Ausgabegerät, <c>null</c> für das Standardgerät; was gerade läuft, läuft weiter. Lässt es sich nicht
    /// öffnen, geht es auf dem bisherigen weiter und die Methode gibt false zurück. Kann etwas dauern, also nicht auf dem
    /// UI-Thread aufrufen.
    /// </summary>
    bool UseDevice(string? name);

    /// <summary>Die Gesamtlautstärke von allem, was die App selbst ausgibt, 0 dB unverändert, −∞ stumm.</summary>
    void SetMasterVolume(double volumeDb);
}
