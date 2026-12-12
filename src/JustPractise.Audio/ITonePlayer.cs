namespace JustPractise.Audio;

/// <summary>Spielt einzelne Töne zum Anhören, z. B. den Grundton der Intervallübung. Aufrufe vom UI-Thread.</summary>
public interface ITonePlayer
{
    /// <summary>Spielt einen Ton dieser Frequenz in Hz; ein klingender wird abgelöst.</summary>
    void Play(double frequency);
}
