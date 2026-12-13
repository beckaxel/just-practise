using JustPractise.Core.Timer;

namespace JustPractise.Audio.Alarm;

/// <summary>
/// Die Klänge des Übetimers, berechnet statt aufgenommen (keine Dateien, keine Lizenzfragen): abklingende Teiltöne im
/// Verhältnis von Glocken und Klangplatten. Alle haben dieselbe Spitze, damit der Lautstärkeregler überall gleich wirkt.
/// </summary>
public static class AlarmSound
{
    /// <summary>Die Spitze jedes Klangs; mit der größten Lautstärke (+6 dB) gerade voll ausgesteuert.</summary>
    public const float Amplitude = 0.5f;

    private const double FadeSeconds = 0.05;

    /// <param name="Ratio">Verhältnis zum Grundton</param>
    /// <param name="Decay">wie schnell er abklingt, 1/s</param>
    /// <param name="Attack">so viele Sekunden schwillt er an</param>
    private readonly record struct Partial(double Ratio, double Gain, double Decay, double Attack = 0.002);

    /// <summary>Die Teiltöne einer Glocke: Unterton, Prime, Mollterz, Quinte, Oktave und darüber.</summary>
    private static readonly Partial[] BellPartials =
    [
        new(0.5, 0.5, 0.7), new(1, 0.8, 1.1), new(1.19, 0.6, 1.5), new(1.5, 0.35, 2.2), new(2, 1, 1.9),
        new(2.51, 0.35, 3.4), new(2.66, 0.3, 4), new(3.01, 0.3, 4.5), new(4.17, 0.2, 7), new(5.43, 0.12, 11),
    ];

    /// <summary>Die Klangplatte eines Türgongs: fast nur der Grundton, die Obertöne geben nur den Anschlag.</summary>
    private static readonly Partial[] ChimePartials =
    [
        new(1, 1, 1.6), new(1.003, 0.25, 1.6), new(2, 0.22, 3), new(2.76, 0.25, 6), new(5.4, 0.12, 14),
    ];

    /// <summary>Berechnet den Klang als Mono-Samples; eigene Dateien kommen über <see cref="Finish"/>.</summary>
    public static float[] Create(int sampleRate, TimerSound sound)
    {
        var samples = sound switch
        {
            TimerSound.AlarmClock => AlarmClock(sampleRate),
            TimerSound.Bell => Strike(sampleRate, 440, 4.5, BellPartials),
            _ => DoorChime(sampleRate),
        };
        Finish(samples, sampleRate);
        return samples;
    }

    /// <summary>Blendet das Ende aus, damit nichts hart abreißt, und bringt die Spitze auf <see cref="Amplitude"/>.</summary>
    public static void Finish(float[] samples, int sampleRate)
    {
        ArgumentNullException.ThrowIfNull(samples);
        var fade = Math.Min(samples.Length / 4, (int)(FadeSeconds * sampleRate));
        for (var i = 0; i < fade; i++)
        {
            samples[samples.Length - 1 - i] *= (float)i / fade;
        }

        var peak = 0f;
        foreach (var sample in samples)
        {
            peak = Math.Max(peak, Math.Abs(sample));
        }

        if (peak > 0)
        {
            var factor = Amplitude / peak;
            for (var i = 0; i < samples.Length; i++)
            {
                samples[i] *= factor;
            }
        }
    }

    private static float[] Strike(int sampleRate, double frequency, double seconds, Partial[] partials)
    {
        var samples = new float[(int)(seconds * sampleRate)];
        foreach (var partial in partials)
        {
            var step = 2 * Math.PI * frequency * partial.Ratio / sampleRate;
            for (var i = 0; i < samples.Length; i++)
            {
                var time = (double)i / sampleRate;
                samples[i] += (float)(partial.Gain * Math.Min(1, time / partial.Attack) * Math.Exp(-partial.Decay * time) * Math.Sin(step * i));
            }
        }

        return samples;
    }

    /// <summary>„Bim, bam“: zwei Klangplatten, die zweite eine Quinte tiefer (G, C); die erste klingt darunter weiter.</summary>
    private static float[] DoorChime(int sampleRate)
    {
        const double bim = 783.99;
        const double bam = 523.25;
        const double seconds = 3.8;
        const double pause = 0.75;
        var samples = Strike(sampleRate, bim, seconds, ChimePartials);
        var second = Strike(sampleRate, bam, seconds - pause, ChimePartials);
        var start = samples.Length - second.Length;
        for (var i = 0; i < second.Length; i++)
        {
            samples[start + i] += second[i];
        }

        return samples;
    }

    /// <summary>Ein Hämmerchen schlägt 24-mal pro Sekunde abwechselnd auf zwei kleine Glocken, dann klingen sie aus.</summary>
    private static float[] AlarmClock(int sampleRate)
    {
        const double seconds = 2.8;
        const double ringing = 2;
        const double strikesPerSecond = 24;
        double[] bells = [2050, 2390];
        (double Ratio, double Gain, double Decay)[] partials = [(1, 1, 9), (1.52, 0.5, 13), (2.43, 0.45, 20), (3.36, 0.25, 32)];

        var strikeEvery = (int)(sampleRate / strikesPerSecond);
        var strikes = (int)(ringing * strikesPerSecond);
        var samples = new float[(int)(seconds * sampleRate)];
        for (var bell = 0; bell < bells.Length; bell++)
        {
            foreach (var (ratio, gain, decay) in partials)
            {
                // Ein Resonator je Teilton: Jeder Schlag stößt ihn an, dazwischen klingt er ab.
                var r = Math.Exp(-decay / sampleRate);
                var angle = 2 * Math.PI * bells[bell] * ratio / sampleRate;
                var a1 = 2 * r * Math.Cos(angle);
                var a2 = -r * r;
                var push = gain * Math.Sin(angle);
                double y1 = 0, y2 = 0;
                for (var i = 0; i < samples.Length; i++)
                {
                    var strike = i / strikeEvery;
                    var hit = i % strikeEvery == 0 && strike < strikes && strike % bells.Length == bell;
                    var y = (hit ? push : 0) + (a1 * y1) + (a2 * y2);
                    samples[i] += (float)y;
                    y2 = y1;
                    y1 = y;
                }
            }
        }

        return samples;
    }
}
