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

    private ClickSound(ClickSet set, float[] accented, float[] normal, float[] subdivision)
    {
        Set = set;
        Accented = Normalize(accented);
        Normal = Normalize(normal);
        Subdivision = Normalize(subdivision);
    }

    public ClickSet Set { get; }

    public ReadOnlyMemory<float> Accented { get; }

    public ReadOnlyMemory<float> Normal { get; }

    public ReadOnlyMemory<float> Subdivision { get; }

    public static ClickSound Create(int sampleRate, ClickSet set = ClickSet.Click)
    {
        var synth = new Synth(sampleRate);
        return set switch
        {
            ClickSet.Woodblock => new(set, synth.Woodblock(1050, 0.06), synth.Woodblock(820, 0.05), synth.Woodblock(1300, 0.025)),
            ClickSet.Claves => new(set, synth.Claves(2800, 0.05), synth.Claves(2350, 0.04), synth.Claves(3300, 0.02)),
            ClickSet.Cowbell => new(set, synth.Cowbell(1.1, 0.18), synth.Cowbell(1.0, 0.14), synth.Cowbell(1.0, 0.035)),
            ClickSet.HiHat => new(set, synth.HiHat(0.16, seed: 1), synth.HiHat(0.045, seed: 2), synth.HiHat(0.022, seed: 3)),
            ClickSet.Beep => new(set, synth.Beep(1760, 0.06), synth.Beep(880, 0.05), synth.Beep(1320, 0.025)),
            ClickSet.Mechanical => new(set, synth.Bell(), synth.Tick(2300, 0.03, seed: 4), synth.Tick(1600, 0.018, seed: 5)),
            _ => new(set, synth.Sine(1600, 0.025, 200), synth.Sine(1000, 0.025, 200), synth.Sine(2400, 0.012, 400)),
        };
    }

    /// <summary>Bringt den Klang auf <see cref="Amplitude"/> als Spitze.</summary>
    private static float[] Normalize(float[] samples)
    {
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

        /// <summary>Cowbell: zwei Rechteckschwingungen (wie die klassische Drum-Machine), leicht gedämpft.</summary>
        public float[] Cowbell(double pitch, double seconds)
        {
            double Square(double frequency, double t) => Math.Tanh(4 * Math.Sin(2 * Math.PI * frequency * t));
            return Render(seconds, t =>
                ((Square(540 * pitch, t) + Square(800 * pitch, t)) * 0.5 * ((0.7 * Math.Exp(-t * 60)) + (0.3 * Math.Exp(-t * 14)))));
        }

        /// <summary>Hi-Hat: Rauschen, zweimal hochpassgefiltert; kurz für geschlossen, länger für die Betonung.</summary>
        public float[] HiHat(double seconds, int seed)
        {
            var random = new Random(seed);
            var decay = 4.5 / seconds;
            var samples = Render(seconds, t => ((random.NextDouble() * 2) - 1) * Math.Exp(-t * decay));
            HighPass(samples, 7000);
            HighPass(samples, 7000);
            return samples;
        }

        /// <summary>Ein reiner Ton mit weichem Ein- und Ausblenden.</summary>
        public float[] Beep(double frequency, double seconds)
        {
            var fade = 0.004;
            return Render(seconds, t => Math.Sin(2 * Math.PI * frequency * t) * Math.Min(1, Math.Min(t / fade, (seconds - t) / fade)));
        }

        /// <summary>Das Tick eines Pendelmetronoms: ein kurzer Rauschstoß durch eine Resonanz.</summary>
        public float[] Tick(double resonance, double seconds, int seed)
        {
            var random = new Random(seed);
            var noise = Render(seconds, t => t < 0.002 ? (random.NextDouble() * 2) - 1 : 0);
            return Resonate(noise, resonance, decay: 180);
        }

        /// <summary>Die Eins eines Pendelmetronoms: Tick mit Glöckchen, unharmonisch und lange klingend.</summary>
        public float[] Bell()
        {
            var tick = Tick(2300, 0.35, seed: 6);
            var bell = Render(0.35, t =>
                (Math.Sin(2 * Math.PI * 2093 * t) * Math.Exp(-t * 9)) +
                (0.4 * Math.Sin(2 * Math.PI * 2093 * 2.76 * t) * Math.Exp(-t * 18)) +
                (0.2 * Math.Sin(2 * Math.PI * 2093 * 5.4 * t) * Math.Exp(-t * 30)));
            var peak = tick.Max(Math.Abs);
            for (var i = 0; i < bell.Length; i++)
            {
                bell[i] = (bell[i] * 0.5f) + (tick[i] / peak);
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
