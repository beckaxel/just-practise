using JustPractise.Audio.Tuner;

namespace JustPractise.Prototypes.KeyTempoCheck;

/// <param name="Bpm">Das Tempo; gerundet wird erst in der Anzeige.</param>
/// <param name="Clarity">Wie deutlich sich die Anschläge in diesem Abstand wiederholen, 0 bis 1.</param>
internal sealed record TempoResult(double Bpm, double Second, double Clarity)
{
    public required Func<double, double, double> With { get; init; }
}

/// <summary>
/// Tempo über die Anschläge: wie stark das Spektrum von Moment zu Moment zunimmt (spektraler Fluss), und in welchem
/// Abstand sich das wiederholt (Autokorrelation).
/// </summary>
internal static class TempoEstimator
{
    private const int Size = 1024;
    private const int Hop = 110;
    private const double MinBpm = 40;
    private const double MaxBpm = 240;

    public static TempoResult Measure(float[] samples, int rate)
    {
        var onsets = Onsets(samples);
        var perSecond = (double)rate / Hop;
        var longest = (int)(perSecond * 60 / MinBpm * 4) + 2;
        if (onsets.Length < longest * 2)
        {
            longest = onsets.Length / 2;
        }

        var correlation = Autocorrelate(onsets, longest);
        var candidates = new List<(double Bpm, double Score, double Clarity)>();
        for (var bpm = MinBpm; bpm <= MaxBpm; bpm *= 1.0025)
        {
            // Der Schlag, zwei und vier Schläge: Ein echtes Tempo wiederholt sich auch im Takt.
            var lag = perSecond * 60 / bpm;
            var one = At(correlation, lag);
            var score = (one + At(correlation, 2 * lag) + At(correlation, 4 * lag)) / 3;
            candidates.Add((bpm, score * Prior(bpm, Center, Width), one));
        }

        var best = candidates.MaxBy(entry => entry.Score);
        var second = candidates.Where(entry => Math.Abs(Math.Log2(entry.Bpm / best.Bpm)) > 0.1).MaxBy(entry => entry.Score);
        return new TempoResult(best.Bpm, second.Bpm, best.Clarity)
        {
            With = (center, width) => candidates.MaxBy(entry =>
                entry.Score / Prior(entry.Bpm, Center, Width) * Prior(entry.Bpm, center, width)).Bpm,
        };
    }

    /// <summary>Die Mitte der Tempi, die man am ehesten als Schlag empfindet, und wie weit sie in Oktaven reicht.</summary>
    public static double Center { get; set; } = 100;

    public static double Width { get; set; } = 0.9;

    private static double Prior(double bpm, double center, double width) => Math.Exp(-0.5 * Math.Pow(Math.Log2(bpm / center) / width, 2));

    private static float[] Onsets(float[] samples)
    {
        const int Bands = 24;
        var fft = new Fft(Size);
        var re = new double[Size];
        var im = new double[Size];
        var edges = Enumerable.Range(0, Bands + 1).Select(i => (int)Math.Round(2 * Math.Pow(Size / 4.0, (double)i / Bands))).ToArray();
        var before = new double[Bands];
        var count = Math.Max(0, (samples.Length - Size) / Hop);
        var flux = new float[count];
        for (var frame = 0; frame < count; frame++)
        {
            for (var i = 0; i < Size; i++)
            {
                re[i] = samples[(frame * Hop) + i] * (0.5 - (0.5 * Math.Cos(2 * Math.PI * i / Size)));
                im[i] = 0;
            }

            fft.Transform(re, im, inverse: false);
            var sum = 0.0;
            for (var band = 0; band < Bands; band++)
            {
                var energy = 0.0;
                for (var i = edges[band]; i < Math.Max(edges[band + 1], edges[band] + 1); i++)
                {
                    energy += (re[i] * re[i]) + (im[i] * im[i]);
                }

                var level = Math.Log(1 + (10 * Math.Sqrt(energy)));
                sum += frame == 0 ? 0 : Math.Max(0, level - before[band]);
                before[band] = level;
            }

            flux[frame] = (float)sum;
        }

        // Über eine Sekunde gleitenden Mittelwert abziehen: Nur Anschläge bleiben, keine langsamen Verläufe.
        var result = new float[count];
        const int Half = 50;
        for (var i = 0; i < count; i++)
        {
            var from = Math.Max(0, i - Half);
            var to = Math.Min(count, i + Half + 1);
            var mean = 0f;
            for (var j = from; j < to; j++)
            {
                mean += flux[j];
            }

            result[i] = Math.Max(0, flux[i] - (mean / (to - from)));
        }

        return result;
    }

    private static double[] Autocorrelate(float[] values, int longest)
    {
        var mean = values.Length == 0 ? 0 : values.Average();
        var centered = values.Select(value => value - mean).ToArray();
        var result = new double[longest + 1];
        for (var lag = 0; lag <= longest; lag++)
        {
            var sum = 0.0;
            for (var i = 0; i + lag < centered.Length; i++)
            {
                sum += centered[i] * centered[i + lag];
            }

            result[lag] = sum / Math.Max(1, centered.Length - lag);
        }

        var power = result[0] + 1e-12;
        for (var lag = 0; lag <= longest; lag++)
        {
            result[lag] /= power;
        }

        return result;
    }

    private static double At(double[] values, double position)
    {
        var index = (int)position;
        return index + 1 >= values.Length ? 0 : values[index] + ((position - index) * (values[index + 1] - values[index]));
    }
}
