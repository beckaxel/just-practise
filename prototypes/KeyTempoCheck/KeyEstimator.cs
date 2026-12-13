using JustPractise.Audio.Tuner;

namespace JustPractise.Prototypes.KeyTempoCheck;

/// <summary>Eine Tonart: Grundton als Tonklasse (0 = C) und Dur oder Moll.</summary>
internal readonly record struct Key(int Root, bool Minor)
{
    private static readonly string[] Names = ["C", "Db", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "Bb", "B"];

    public override string ToString() => Names[Root] + (Minor ? "m" : "");
}

/// <summary>Ein Dur- und ein Moll-Profil: wie stark jeder der zwölf Töne in der Tonart typisch vorkommt.</summary>
internal sealed record KeyProfile(string Name, double[] Major, double[] Minor)
{
    /// <summary>Ein zweites Profil, mit dem dieses gemittelt wird; sonst <c>null</c>.</summary>
    public KeyProfile? Mixed { get; init; }

    private static readonly KeyProfile[] Single =
    [
        new("krumhansl",
            [6.35, 2.23, 3.48, 2.33, 4.38, 4.09, 2.52, 5.19, 2.39, 3.66, 2.29, 2.88],
            [6.33, 2.68, 3.52, 5.38, 2.60, 3.53, 2.54, 4.75, 3.98, 2.69, 3.34, 3.17]),
        new("temperley",
            [5.0, 2.0, 3.5, 2.0, 4.5, 4.0, 2.0, 4.5, 2.0, 3.5, 1.5, 4.0],
            [5.0, 2.0, 3.5, 4.5, 2.0, 4.0, 2.0, 4.5, 3.5, 2.0, 1.5, 4.0]),
        new("albrecht",
            [0.238, 0.006, 0.111, 0.006, 0.137, 0.094, 0.016, 0.214, 0.009, 0.080, 0.008, 0.081],
            [0.220, 0.006, 0.104, 0.123, 0.019, 0.103, 0.012, 0.214, 0.062, 0.022, 0.061, 0.052]),
    ];

    /// <summary>Die einzelnen Profile und zuletzt die Mischung aus Temperley und Albrecht, die über Klassik und Jazz am besten trifft.</summary>
    public static KeyProfile[] All { get; } = [.. Single, Single[2] with { Name = "mischung", Mixed = Single[1] }];
}

internal sealed record KeyResult(Key Best, Key Second, double Margin);

/// <summary>Misst, wie stark die zwölf Töne über das ganze Stück vorkommen, und die Stimmung der Aufnahme in Cent.</summary>
internal sealed class Chroma
{
    private const int Size = 8192;
    private const int Hop = 4096;
    private const double Lowest = 55;
    private const double Highest = 1800;

    public double[] Tones { get; } = new double[12];

    /// <summary>Die Töne unter 200 Hz: der Bass spielt den Grundton am häufigsten.</summary>
    public double[] Bass { get; } = new double[12];

    /// <summary>Die Töne der letzten acht Sekunden: Die meisten Stücke enden auf dem Grundton.</summary>
    public double[] Ending { get; } = new double[12];

    public double Cents { get; private set; }

    public static Chroma Measure(float[] samples, int rate)
    {
        var fft = new Fft(Size);
        var re = new double[Size];
        var im = new double[Size];
        var magnitude = new double[(Size / 2) + 1];
        var window = Enumerable.Range(0, Size).Select(i => 0.5 - (0.5 * Math.Cos(2 * Math.PI * i / Size))).ToArray();

        // Je Frame die Gipfel des Spektrums: Tonhöhe in Halbtönen und Gewicht, auf die Lautheit des Frames bezogen.
        var peaks = new List<(double Pitch, double Weight, int Frame)>();
        for (var start = 0; start + Size <= samples.Length; start += Hop)
        {
            for (var i = 0; i < Size; i++)
            {
                re[i] = samples[start + i] * window[i];
                im[i] = 0;
            }

            fft.Transform(re, im, inverse: false);
            var loudest = 0.0;
            for (var i = 0; i < magnitude.Length; i++)
            {
                magnitude[i] = Math.Sqrt((re[i] * re[i]) + (im[i] * im[i]));
                loudest = Math.Max(loudest, magnitude[i]);
            }

            if (loudest < 1)
            {
                continue; // Stille
            }

            var first = peaks.Count;
            var sum = 0.0;
            for (var i = (int)(Lowest * Size / rate); i < Highest * Size / rate; i++)
            {
                var (a, b, c) = (magnitude[i - 1], magnitude[i], magnitude[i + 1]);
                if (b <= a || b < c || b < loudest * 0.01)
                {
                    continue;
                }

                var (la, lb, lc) = (Math.Log(a + 1e-9), Math.Log(b), Math.Log(c + 1e-9));
                var offset = 0.5 * (la - lc) / (la - (2 * lb) + lc);
                var frequency = (i + offset) * rate / Size;
                var weight = Math.Sqrt(b);
                peaks.Add((69 + (12 * Math.Log2(frequency / 440)), weight, start / Hop));
                sum += weight;
            }

            for (var i = first; i < peaks.Count; i++)
            {
                peaks[i] = (peaks[i].Pitch, peaks[i].Weight / sum, peaks[i].Frame);
            }
        }

        // Die Stimmung: der mittlere Abstand zum nächsten Halbton, als Winkel gemittelt.
        var (x, y) = (0.0, 0.0);
        foreach (var (pitch, weight, _) in peaks)
        {
            x += weight * Math.Cos(2 * Math.PI * pitch);
            y += weight * Math.Sin(2 * Math.PI * pitch);
        }

        var tuning = Math.Atan2(y, x) / (2 * Math.PI);
        var chroma = new Chroma { Cents = tuning * 100 };
        var ending = (peaks.Count == 0 ? 0 : peaks[^1].Frame) - (8 * rate / Hop);
        foreach (var (pitch, weight, frame) in peaks)
        {
            var nearest = Math.Round(pitch - tuning);
            var away = pitch - tuning - nearest;
            var tone = (((int)nearest % 12) + 12) % 12;
            var share = weight * Math.Cos(Math.PI * away);
            chroma.Tones[tone] += share;
            if (nearest < 55.5)
            {
                chroma.Bass[tone] += share;
            }

            if (frame >= ending)
            {
                chroma.Ending[tone] += share;
            }
        }

        return chroma;
    }

    /// <summary>Die Tonart; <paramref name="bass"/> und <paramref name="end"/> geben dem Grundton im Bass und am Schluss zusätzliches Gewicht.</summary>
    public KeyResult Key(KeyProfile profile, double bass = 0, double end = 0)
    {
        var ranked = Enumerable.Range(0, 24)
            .Select(i => (Key: new Key(i % 12, i >= 12), Score: Match(profile, i)
                + (bass * Bass[i % 12] / (Bass.Max() + 1e-12)) + (end * Ending[i % 12] / (Ending.Max() + 1e-12))))
            .OrderByDescending(entry => entry.Score)
            .ToList();
        return new KeyResult(ranked[0].Key, ranked[1].Key, ranked[0].Score - ranked[1].Score);
    }

    private double Match(KeyProfile profile, int key)
    {
        var score = Correlate(key >= 12 ? profile.Minor : profile.Major, key % 12);
        return profile.Mixed is { } mixed ? (score + Match(mixed, key)) / 2 : score;
    }

    private double Correlate(double[] profile, int root)
    {
        var (meanA, meanB) = (Tones.Average(), profile.Average());
        var (ab, aa, bb) = (0.0, 0.0, 0.0);
        for (var i = 0; i < 12; i++)
        {
            var a = Tones[(root + i) % 12] - meanA;
            var b = profile[i] - meanB;
            ab += a * b;
            aa += a * a;
            bb += b * b;
        }

        return ab / Math.Sqrt((aa * bb) + 1e-12);
    }
}
