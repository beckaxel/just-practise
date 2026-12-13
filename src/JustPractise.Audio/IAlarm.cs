using JustPractise.Core.Timer;

namespace JustPractise.Audio;

/// <summary>Was beim Abspielen herauskam.</summary>
/// <param name="Length">so lange klingt es</param>
/// <param name="FileFailed">Die eigene Datei ließ sich nicht lesen; es klingt der Gong.</param>
public readonly record struct AlarmStart(TimeSpan Length, bool FileFailed);

/// <summary>Spielt den Klang des abgelaufenen Übetimers, unabhängig von Player und Metronom.</summary>
/// <remarks>Aufrufe vom UI-Thread. Klänge und Dateien werden im Hintergrund vorbereitet.</remarks>
public interface IAlarm
{
    /// <summary>
    /// Spielt den Klang; einer, der noch klingt, blendet aus. <c>null</c>, wenn währenddessen <see cref="Silence"/> oder
    /// ein weiterer Aufruf kam.
    /// </summary>
    Task<AlarmStart?> PlayAsync(TimerSound sound, string? file);

    /// <summary>Blendet den Klang kurz aus.</summary>
    void Silence();

    /// <summary>Die Lautstärke in dB; gilt auch, während er klingt.</summary>
    void SetVolume(double volumeDb);
}
