namespace JustPractise.Audio;

/// <summary>Spielt einzelne Töne zum Anhören, z. B. den Grundton der Intervallübung, und Tasten, die man hält.</summary>
/// <remarks>Aufrufe vom UI-Thread; die Tasten dürfen auch vom MIDI-Thread kommen, damit sie ohne Verzögerung klingen.</remarks>
public interface ITonePlayer
{
    /// <summary>Spielt Töne dieser Frequenzen in Hz zugleich; was noch klingt, klingt daneben aus.</summary>
    void Play(params IReadOnlyList<double> frequencies);

    /// <summary>Spielt einen Ton und dämpft dabei, was von <see cref="Play"/> noch klingt, wie beim Loslassen einer Klaviertaste.</summary>
    void PlayAlone(double frequency);

    /// <summary>
    /// Schlägt eine Taste an: ein Ton von <paramref name="frequency"/> Hz, der bis <see cref="ReleaseKey"/> klingt.
    /// <paramref name="key"/> ist nur ihr Name, <paramref name="velocity"/> die Anschlagstärke (1 bis 127).
    /// </summary>
    void PressKey(int key, double frequency, int velocity);

    void ReleaseKey(int key);

    /// <summary>Lässt alle Tasten los.</summary>
    void ReleaseKeys();

    /// <summary>Die Lautstärke aller Töne in dB; gilt auch für einen, der gerade klingt.</summary>
    void SetVolume(double volumeDb);
}
