using JustPractise.Audio.Tuner;
using JustPractise.Core.Analysis;

namespace JustPractise.Audio.Analysis;

/// <summary>
/// Erkennt Tonart und Stimmung: misst über das ganze Stück, wie stark jeder der zwölf Töne vorkommt, und vergleicht das
/// mit typischen Verteilungen für Dur und Moll. Verfahren und Trefferquote: Prüfpunkt 12 in <c>docs/technologie.md</c>.
/// </summary>
internal sealed class KeyDetector
{
    private const int Size = 8192;
    private const int Hop = 4096;
    private const double Lowest = 55;
    private const double Highest = 1800;

    /// <summary>Leisere Fenster gelten als Stille.</summary>
    private const double Silence = 1;

    /// <summary>So fein ist die Tonhöhe gerastert: 2 Cent.</summary>
    private const int BinsPerSemitone = 50;
    private const int Semitones = 128;

    // Profile von Temperley und von Albrecht und Shanahan. Jedes für sich verwechselt öfter (Quinte bzw. Paralleltonart);
    // gemittelt treffen sie in Klassik und Jazz am besten.
    private static readonly double[][] MajorProfiles =
    [
        [5.0, 2.0, 3.5, 2.0, 4.5, 4.0, 2.0, 4.5, 2.0, 3.5, 1.5, 4.0],
        [0.238, 0.006, 0.111, 0.006, 0.137, 0.094, 0.016, 0.214, 0.009, 0.080, 0.008, 0.081],
    ];

    private static readonly double[][] MinorProfiles =
    [
        [5.0, 2.0, 3.5, 4.5, 2.0, 4.0, 2.0, 4.5, 3.5, 2.0, 1.5, 4.0],
        [0.220, 0.006, 0.104, 0.123, 0.019, 0.103, 0.012, 0.214, 0.062, 0.022, 0.061, 0.052],
    ];

    private readonly int _rate;
    private readonly Fft _fft = new(Size);
    private readonly Frames _frames = new(Size, Hop);
    private readonly double[] _window = new double[Size];
    private readonly double[] _re = new double[Size];
    private readonly double[] _im = new double[Size];
    private readonly double[] _magnitude = new double[(Size / 2) + 1];
    private readonly double[] _pitches = new double[Semitones * BinsPerSemitone];
    private readonly (int Bin, double Weight)[] _peaks = new (int, double)[Size / 4];

    public KeyDetector(int rate)
    {
        _rate = rate;
        for (var i = 0; i < Size; i++)
        {
            _window[i] = 0.5 - (0.5 * Math.Cos(2 * Math.PI * i / Size));
        }
    }

    public void Append(ReadOnlySpan<float> samples) => _frames.Append(samples, Measure);

    /// <summary>Die beiden wahrscheinlichsten Tonarten und die Stimmung in Cent; ohne Töne <c>null</c>.</summary>
    public (PieceKey Best, PieceKey Second, double Cents)? Result()
    {
        // Die Stimmung: der mittlere Abstand zum nächsten Halbton, als Winkel gemittelt.
        var (x, y, total) = (0.0, 0.0, 0.0);
        for (var bin = 0; bin < _pitches.Length; bin++)
        {
            var angle = 2 * Math.PI * bin / BinsPerSemitone;
            x += _pitches[bin] * Math.Cos(angle);
            y += _pitches[bin] * Math.Sin(angle);
            total += _pitches[bin];
        }

        if (total <= 0)
        {
            return null;
        }

        var tuning = Math.Atan2(y, x) / (2 * Math.PI);
        var tones = new double[12];
        for (var bin = 0; bin < _pitches.Length; bin++)
        {
            var pitch = ((double)bin / BinsPerSemitone) - tuning;
            var nearest = Math.Round(pitch);
            tones[(((int)nearest % 12) + 12) % 12] += _pitches[bin] * Math.Cos(Math.PI * (pitch - nearest));
        }

        var ranked = Enumerable.Range(0, 24)
            .Select(i => new PieceKey(i % 12, i >= 12))
            .OrderByDescending(key => (key.IsMinor ? MinorProfiles : MajorProfiles).Average(profile => Correlate(tones, profile, key.Root)))
            .Take(2)
            .ToList();
        return (ranked[0], ranked[1], tuning * 100);
    }

    /// <summary>Sammelt die Gipfel eines Fensters, auf seine Lautheit bezogen, damit laute Stellen nicht alles bestimmen.</summary>
    private void Measure(float[] samples)
    {
        for (var i = 0; i < Size; i++)
        {
            _re[i] = samples[i] * _window[i];
            _im[i] = 0;
        }

        _fft.Transform(_re, _im, inverse: false);
        var loudest = 0.0;
        for (var i = 0; i < _magnitude.Length; i++)
        {
            _magnitude[i] = Math.Sqrt((_re[i] * _re[i]) + (_im[i] * _im[i]));
            loudest = Math.Max(loudest, _magnitude[i]);
        }

        if (loudest < Silence)
        {
            return;
        }

        var count = 0;
        var sum = 0.0;
        for (var i = (int)(Lowest * Size / _rate); i < Math.Min(Highest * Size / _rate, _magnitude.Length - 1); i++)
        {
            var (a, b, c) = (_magnitude[i - 1], _magnitude[i], _magnitude[i + 1]);
            if (b <= a || b < c || b < loudest * 0.01)
            {
                continue;
            }

            // Die Stelle zwischen den Linien: Scheitel der Parabel durch die drei Werte, logarithmisch.
            var (la, lb, lc) = (Math.Log(a + 1e-9), Math.Log(b), Math.Log(c + 1e-9));
            var frequency = (i + (0.5 * (la - lc) / (la - (2 * lb) + lc))) * _rate / Size;
            var weight = Math.Sqrt(b);
            _peaks[count++] = ((int)Math.Round((69 + (12 * Math.Log2(frequency / 440))) * BinsPerSemitone), weight);
            sum += weight;
        }

        for (var i = 0; i < count; i++)
        {
            _pitches[_peaks[i].Bin] += _peaks[i].Weight / sum;
        }
    }

    private static double Correlate(double[] tones, double[] profile, int root)
    {
        var (meanA, meanB) = (tones.Average(), profile.Average());
        var (ab, aa, bb) = (0.0, 0.0, 0.0);
        for (var i = 0; i < 12; i++)
        {
            var a = tones[(root + i) % 12] - meanA;
            var b = profile[i] - meanB;
            ab += a * b;
            aa += a * a;
            bb += b * b;
        }

        return ab / Math.Sqrt((aa * bb) + 1e-12);
    }
}
