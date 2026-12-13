namespace JustPractise.Audio;

/// <summary>Spielt einzelne Töne zum Anhören, z. B. den Grundton der Intervallübung. Aufrufe vom UI-Thread.</summary>
public interface ITonePlayer
{
    /// <summary>Spielt einen Ton dieser Frequenz in Hz; was noch klingt, klingt daneben aus.</summary>
    void Play(double frequency);

    /// <summary>Die Lautstärke aller Töne in dB; gilt auch für einen, der gerade klingt.</summary>
    void SetVolume(double volumeDb);
}
