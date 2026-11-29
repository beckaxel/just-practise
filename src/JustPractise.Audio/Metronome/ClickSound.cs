using JustPractise.Core.Metronome;

namespace JustPractise.Audio.Metronome;

/// <summary>
/// Die Klänge eines Klangsets für Betonung, Schlag und Unterteilung, einmal vorab berechnet (synthetisiert, ohne
/// Dateien und ohne Lizenzfragen).
/// </summary>
/// <remarks>
/// Alle Klänge haben dieselbe Spitzenlautstärke; wie laut sie klingen, bestimmen die Lautstärken
/// (<see cref="ClickLevels"/>). So wirkt der Lautstärkeregler bei jedem Set gleich. Das Rauschen (Hi-Hat, Mechanisch)
/// kommt aus einem festen Startwert, die Klänge sind also bei jedem Start gleich.
/// </remarks>
public sealed class ClickSound
{
    /// <summary>Die Spitzenlautstärke jedes Klangs.</summary>
    public const float Amplitude = 0.4f;

    private ClickSound(ClickSet set, float[] accented, float[] normal, float[] subdivision, bool[]? missing = null)
    {
        Set = set;
        Missing = missing ?? [false, false, false];
        Accented = Normalize(accented);
        Normal = Normalize(normal);
        Subdivision = Normalize(subdivision);
    }

    public ClickSet Set { get; }

    /// <summary>Bei eigenen Klängen: welche Dateien fehlten (nach <see cref="ClickLevel"/>); dort klingt der Klick.</summary>
    public IReadOnlyList<bool> Missing { get; }

    public ReadOnlyMemory<float> Accented { get; }

    public ReadOnlyMemory<float> Normal { get; }

    public ReadOnlyMemory<float> Subdivision { get; }

    /// <summary>
    /// Eigene Klänge aus Dateien (siehe <see cref="ClickFile"/>); wo eine fehlt (<c>null</c>), klingt der Klick.
    /// </summary>
    public static ClickSound Custom(int sampleRate, float[]? accented, float[]? normal, float[]? subdivision)
    {
        var click = new Synth(sampleRate);
        return new(
            ClickSet.Custom,
            accented ?? click.Sine(1600, 0.025, 200),
            normal ?? click.Sine(1000, 0.025, 200),
            subdivision ?? click.Sine(2400, 0.012, 400),
            [normal is null, accented is null, subdivision is null]);
    }

    public static ClickSound Create(int sampleRate, ClickSet set = ClickSet.Click)
    {
        var synth = new Synth(sampleRate);
        return set switch
        {
            ClickSet.Woodblock => new(set, synth.Woodblock(1050, 0.06), synth.Woodblock(820, 0.05), synth.Woodblock(1300, 0.025)),
            ClickSet.Claves => new(set, synth.Claves(2800, 0.05), synth.Claves(2350, 0.04), synth.Claves(3300, 0.02)),
            ClickSet.Cowbell => new(set, synth.Cowbell(1.1, 0.5), synth.Cowbell(1.0, 0.4), synth.Cowbell(1.0, 0.09)),
            ClickSet.HiHat => new(set, synth.HiHat(0.18, seed: 1), synth.HiHat(0.06, seed: 2), synth.HiHat(0.03, seed: 3)),
            ClickSet.Beep => new(set, synth.Beep(1760, 0.06), synth.Beep(880, 0.05), synth.Beep(1320, 0.025)),
            ClickSet.Mechanical => new(set, synth.Bell(), synth.Tick(1.0, 0.05, seed: 4), synth.Tick(0.8, 0.035, seed: 5)),
            _ => new(set, synth.Sine(1600, 0.025, 200), synth.Sine(1000, 0.025, 200), synth.Sine(2400, 0.012, 400)),
        };
    }

    /// <summary>Blendet die letzten Millisekunden aus, damit kein Klang hart abreißt, und bringt ihn auf <see cref="Amplitude"/> als Spitze.</summary>
    private static float[] Normalize(float[] samples)
    {
        var fade = Math.Min(samples.Length / 4, 240);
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

        return samples;
    }

    /// <summary>Die Bausteine: abklingende Schwingungen, gefiltertes Rauschen, kurze Hüllkurven.</summary>
    private sealed class Synth(int sampleRate)
    {
        /// <summary>Ein abklingender Sinus, der bisherige Klick.</summary>
        public float[] Sine(double frequency, double seconds, double decay) =>
            Render(seconds, t => Math.Sin(2 * Math.PI * frequency * t) * Math.Exp(-t * decay));

        /// <summary>Holzblock: ein Grundton mit zwei unharmonischen Obertönen, die schneller abklingen, und ein kurzer Anschlag.</summary>
        public float[] Woodblock(double frequency, double seconds) => Render(seconds, t =>
            (Math.Sin(2 * Math.PI * frequency * t) * Math.Exp(-t * 70)) +
            (0.5 * Math.Sin(2 * Math.PI * frequency * 2.57 * t) * Math.Exp(-t * 140)) +
            (0.25 * Math.Sin(2 * Math.PI * frequency * 4.18 * t) * Math.Exp(-t * 260)) +
            (0.6 * Math.Sin(2 * Math.PI * frequency * 6.1 * t) * Math.Exp(-t * 900)));

        /// <summary>Claves: ein heller, sehr kurz angeschlagener Ton mit einem leisen Oberton.</summary>
        public float[] Claves(double frequency, double seconds) => Render(seconds, t =>
            (Math.Sin(2 * Math.PI * frequency * t) * Math.Exp(-t * 110)) +
            (0.2 * Math.Sin(2 * Math.PI * frequency * 2.76 * t) * Math.Exp(-t * 300)));

        /// <summary>
        /// Cowbell: zwei Rechteckschwingungen (wie die klassische Drum-Machine), erst ein kräftiger Anschlag, dann ein
        /// langer, metallischer Nachklang, der bis zum Ende weich ausklingt.
        /// </summary>
        public float[] Cowbell(double pitch, double seconds)
        {
            double Square(double frequency, double t) => Math.Tanh(4 * Math.Sin(2 * Math.PI * frequency * t));
            var tail = 5.0 / seconds;
            return Render(seconds, t =>
                ((Square(540 * pitch, t) + Square(800 * pitch, t)) * 0.5 * ((0.55 * Math.Exp(-t * 40)) + (0.45 * Math.Exp(-t * tail)))));
        }

        /// <summary>
        /// Hi-Hat: Rauschen, hochpassgefiltert und leicht verdichtet; kurz für geschlossen, länger für die Betonung.
        /// Rauschen hat bei gleicher Spitze weniger Energie als ein Ton; die Verdichtung gleicht das aus.
        /// </summary>
        public float[] HiHat(double seconds, int seed)
        {
            var random = new Random(seed);
            var decay = 3.5 / seconds;
            var samples = Render(seconds, t => ((random.NextDouble() * 2) - 1) * Math.Exp(-t * decay));
            HighPass(samples, 5500);
            HighPass(samples, 5500);
            var peak = samples.Max(Math.Abs);
            for (var i = 0; i < samples.Length; i++)
            {
                samples[i] = (float)Math.Tanh(3 * samples[i] / peak);
            }

            return samples;
        }

        /// <summary>Ein reiner Ton mit weichem Ein- und Ausblenden.</summary>
        public float[] Beep(double frequency, double seconds)
        {
            var fade = 0.004;
            return Render(seconds, t => Math.Sin(2 * Math.PI * frequency * t) * Math.Min(1, Math.Min(t / fade, (seconds - t) / fade)));
        }

        /// <summary>
        /// Das Tick eines Pendelmetronoms: Die Hemmung schlägt an und das Holz- oder Kunststoffgehäuse klappert mit. Ein
        /// kurzer Rauschstoß regt mehrere stark gedämpfte Resonanzen des Gehäuses an, dazu ein dumpfer Anteil und ein
        /// wenig Rauschen. <paramref name="pitch"/> verschiebt alles, so klingt das Tock tiefer.
        /// </summary>
        public float[] Tick(double pitch, double seconds, int seed)
        {
            var random = new Random(seed);
            var impulse = Render(seconds, t => t < 0.0008 ? (random.NextDouble() * 2) - 1 : 0);
            var noise = Render(seconds, t => ((random.NextDouble() * 2) - 1) * Math.Exp(-t * 450));
            HighPass(noise, 2500);
            (double Frequency, double Decay, double Gain)[] body =
                [(480 * pitch, 260, 0.9), (1350 * pitch, 380, 0.7), (2650 * pitch, 520, 0.6), (4100 * pitch, 700, 0.4), (6300 * pitch, 900, 0.25)];
            var samples = new float[impulse.Length];
            foreach (var (frequency, decay, gain) in body)
            {
                var mode = Resonate(impulse, frequency, decay);
                var peak = Math.Max(1e-9f, mode.Max(Math.Abs));
                for (var i = 0; i < samples.Length; i++)
                {
                    samples[i] += (float)(gain * mode[i] / peak);
                }
            }

            // Leicht verdichtet: Ein so kurzer Klang wirkt sonst bei gleicher Spitze leiser als die anderen.
            var tickPeak = Math.Max(1e-9f, samples.Max(Math.Abs));
            for (var i = 0; i < samples.Length; i++)
            {
                samples[i] = (float)Math.Tanh(2.5 * ((samples[i] / tickPeak) + (0.35 * noise[i])));
            }

            return samples;
        }

        /// <summary>
        /// Die Eins eines Pendelmetronoms: das Tick, dazu ein kleines Glöckchen mit den unharmonischen Obertönen einer
        /// Glocke, einem metallischen Anschlag und langem Nachklang.
        /// </summary>
        public float[] Bell()
        {
            const double seconds = 0.45;
            const double strike = 2350;
            var tick = Tick(1.0, seconds, seed: 6);
            (double Ratio, double Decay, double Gain)[] partials =
                [(0.5, 7, 0.35), (1.0, 6, 1.0), (1.19, 9, 0.45), (1.56, 12, 0.35), (2.0, 14, 0.3), (2.66, 20, 0.2), (3.01, 26, 0.12)];
            var bell = Render(seconds, t =>
                partials.Sum(p => p.Gain * Math.Sin(2 * Math.PI * strike * p.Ratio * t) * Math.Exp(-t * p.Decay)) *
                Math.Min(1, t / 0.0015));
            var tickPeak = tick.Max(Math.Abs);
            var bellPeak = bell.Max(Math.Abs);
            for (var i = 0; i < bell.Length; i++)
            {
                bell[i] = (0.55f * bell[i] / bellPeak) + (tick[i] / tickPeak);
            }

            return bell;
        }

        private float[] Render(double seconds, Func<double, double> signal)
        {
            var samples = new float[(int)(seconds * sampleRate)];
            for (var i = 0; i < samples.Length; i++)
            {
                samples[i] = (float)signal((double)i / sampleRate);
            }

            return samples;
        }

        /// <summary>Ein einfacher Hochpass erster Ordnung.</summary>
        private void HighPass(float[] samples, double cutoff)
        {
            var rc = 1 / (2 * Math.PI * cutoff);
            var alpha = rc / (rc + (1.0 / sampleRate));
            float previousIn = 0, previousOut = 0;
            for (var i = 0; i < samples.Length; i++)
            {
                var current = samples[i];
                previousOut = (float)(alpha * (previousOut + current - previousIn));
                previousIn = current;
                samples[i] = previousOut;
            }
        }

        /// <summary>Ein Resonanzfilter zweiter Ordnung: Der Stoß klingt mit der Resonanzfrequenz nach.</summary>
        private float[] Resonate(float[] input, double frequency, double decay)
        {
            var r = Math.Exp(-decay / sampleRate);
            var a1 = 2 * r * Math.Cos(2 * Math.PI * frequency / sampleRate);
            var a2 = -r * r;
            double y1 = 0, y2 = 0;
            var output = new float[input.Length];
            for (var i = 0; i < input.Length; i++)
            {
                var y = input[i] + (a1 * y1) + (a2 * y2);
                output[i] = (float)y;
                y2 = y1;
                y1 = y;
            }

            return output;
        }
    }
}
