namespace JustPractise.Audio.Tones;

/// <summary>
/// Ein Ton zum Anhören in den Übungen, einmal vorab berechnet: fast ein reiner Sinus mit einem leisen Oberton, weich
/// angesetzt und ausklingend. So stört er das Mikrofon kaum, und es braucht keine Samples und keine Lizenzen.
/// </summary>
public static class ToneSound
{
    /// <summary>Wie lange ein Ton klingt.</summary>
    public static readonly TimeSpan Length = TimeSpan.FromSeconds(1.4);

    /// <summary>Die Spitzenlautstärke, etwas leiser als die Klicks des Metronoms.</summary>
    public const float Amplitude = 0.3f;

    private const double AttackSeconds = 0.02;
    private const double ReleaseSeconds = 0.25;

    /// <summary>Ein Ton der Frequenz <paramref name="frequency"/> als Mono-Samples.</summary>
    public static float[] Create(int sampleRate, double frequency)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(frequency);
        var length = (int)(Length.TotalSeconds * sampleRate);
        var samples = new float[length];
        var release = ReleaseSeconds * sampleRate;
        for (var i = 0; i < length; i++)
        {
            var t = (double)i / sampleRate;
            var attack = Math.Min(1, t / AttackSeconds);
            var decay = Math.Exp(-t * 0.8);
            var tail = Math.Min(1, (length - i) / release);
            var phase = 2 * Math.PI * frequency * t;
            var wave = Math.Sin(phase) + (0.12 * Math.Sin(2 * phase));
            samples[i] = (float)(Amplitude / 1.12 * wave * attack * decay * tail);
        }

        return samples;
    }

    /// <summary>Die Frequenz eines Halbtons als MIDI-Zahl (69 = A4) beim Kammerton <paramref name="referenceHz"/>.</summary>
    public static double Frequency(int midi, double referenceHz = 440) => referenceHz * Math.Pow(2, (midi - 69) / 12.0);
}
