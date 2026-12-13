namespace JustPractise.Audio.Tones;

/// <summary>
/// Ein Ton zum Anhören in den Übungen, einmal vorab berechnet: ein Klavierton aus dem Salamander Grand Piano. Der
/// nächstgelegene aufgenommene Ton wird um höchstens einen Halbton (und den Kammerton) verschoben und klingt am Ende
/// kurz aus, statt hart abzureißen.
/// </summary>
public static class ToneSound
{
    /// <summary>Wie lange ein Ton klingt.</summary>
    public static readonly TimeSpan Length = TimeSpan.FromSeconds(1.4);

    /// <summary>Die Spitzenlautstärke des lautesten Tons; ein Klavier klingt bei gleicher Spitze leiser als ein Klick.</summary>
    public const float Amplitude = 0.4f;

    private const double AttackSeconds = 0.002;
    private const double ReleaseSeconds = 0.25;

    /// <summary>Ein Ton der Frequenz <paramref name="frequency"/> als Mono-Samples.</summary>
    public static float[] Create(int sampleRate, double frequency)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(frequency);
        var (source, step) = Recording(sampleRate, frequency);
        var length = (int)(Length.TotalSeconds * sampleRate);
        var samples = new float[length];
        var attack = AttackSeconds * sampleRate;
        var release = ReleaseSeconds * sampleRate;
        for (var i = 0; i < length; i++)
        {
            var envelope = Math.Min(1, i / attack) * Math.Min(1, (length - 1 - i) / release);
            samples[i] = (float)(Amplitude * envelope * Interpolate(source, i * step));
        }

        return samples;
    }

    /// <summary>Die nächstgelegene Aufnahme und der Vorschub darin je Frame, mit dem sie auf <paramref name="frequency"/> klingt.</summary>
    internal static (float[] Samples, double Step) Recording(int sampleRate, double frequency)
    {
        var (midi, source) = PianoSamples.Nearest(69 + (12 * Math.Log2(frequency / 440)));
        return (source, frequency / Frequency(midi) * PianoSamples.SampleRate / sampleRate);
    }

    /// <summary>
    /// Mehrere Töne zugleich, z. B. ein Akkord. Zusammen sind sie höchstens so laut wie ein einzelner Ton an seiner
    /// Spitze, damit nichts übersteuert.
    /// </summary>
    public static float[] Create(int sampleRate, IReadOnlyList<double> frequencies)
    {
        ArgumentNullException.ThrowIfNull(frequencies);
        ArgumentOutOfRangeException.ThrowIfZero(frequencies.Count);
        var sum = Create(sampleRate, frequencies[0]);
        for (var i = 1; i < frequencies.Count; i++)
        {
            var samples = Create(sampleRate, frequencies[i]);
            for (var frame = 0; frame < sum.Length; frame++)
            {
                sum[frame] += samples[frame];
            }
        }

        var peak = sum.Max(Math.Abs);
        if (peak > Amplitude)
        {
            var gain = Amplitude / peak;
            for (var frame = 0; frame < sum.Length; frame++)
            {
                sum[frame] *= gain;
            }
        }

        return sum;
    }

    /// <summary>Die Frequenz eines Halbtons als MIDI-Zahl (69 = A4) beim Kammerton <paramref name="referenceHz"/>.</summary>
    public static double Frequency(int midi, double referenceHz = 440) => referenceHz * Math.Pow(2, (midi - 69) / 12.0);

    /// <summary>Der Wert zwischen zwei Samples, kubisch (Hermite) interpoliert.</summary>
    internal static double Interpolate(float[] source, double position)
    {
        var j = (int)position;
        var t = position - j;
        double At(int k) => k >= 0 && k < source.Length ? source[k] : 0;
        var (a, b, c, d) = (At(j - 1), At(j), At(j + 1), At(j + 2));
        return b + (0.5 * t * (c - a + (t * ((2 * a) - (5 * b) + (4 * c) - d + (t * ((3 * (b - c)) + d - a))))));
    }
}
