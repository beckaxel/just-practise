using JustPractise.Audio.Tuner;

namespace JustPractise.Audio.Analysis;

/// <summary>
/// Erkennt das Tempo über die Anschläge: wie stark das Spektrum von Moment zu Moment zunimmt (spektraler Fluss), und in
/// welchem Abstand sich das wiederholt (Autokorrelation). Verfahren und Trefferquote: Prüfpunkt 12 in
/// <c>docs/technologie.md</c>.
/// </summary>
internal sealed class TempoDetector
{
    private const int Size = 1024;
    private const int Hop = 110;
    private const int Bands = 24;
    private const double MinBpm = 40;
    private const double MaxBpm = 240;

    /// <summary>Um dieses Tempo herum empfindet man am ehesten den Schlag; die Breite zählt in Oktaven.</summary>
    private const double CenterBpm = 100;
    private const double CenterWidth = 0.9;

    /// <summary>Wiederholen sich die Anschläge schwächer, hat das Stück keinen deutlichen Puls.</summary>
    private const double MinClarity = 0.1;

    /// <summary>
    /// So stark schwanken die Anschläge mindestens. Musik liegt über 0,3, ein reiner Dauerton bei 0,003; dort fände die
    /// Autokorrelation sonst ein Tempo im Rechenrauschen.
    /// </summary>
    private const double MinOnsets = 0.05;

    /// <summary>Kürzere Aufnahmen haben zu wenige Schläge.</summary>
    private const double MinSeconds = 6;

    private readonly double _perSecond;
    private readonly Fft _fft = new(Size);
    private readonly Frames _frames = new(Size, Hop);
    private readonly double[] _window = new double[Size];
    private readonly double[] _re = new double[Size];
    private readonly double[] _im = new double[Size];
    private readonly int[] _edges = new int[Bands + 1];
    private readonly double[] _before = new double[Bands];
    private readonly List<float> _flux = [];

    public TempoDetector(int rate)
    {
        _perSecond = (double)rate / Hop;
        for (var i = 0; i < Size; i++)
        {
            _window[i] = 0.5 - (0.5 * Math.Cos(2 * Math.PI * i / Size));
        }

        for (var i = 0; i <= Bands; i++)
        {
            _edges[i] = (int)Math.Round(2 * Math.Pow(Size / 4.0, (double)i / Bands));
        }
    }

    public void Append(ReadOnlySpan<float> samples) => _frames.Append(samples, Measure);

    /// <summary>Das Tempo in BPM; <c>null</c> ohne deutlichen Puls.</summary>
    public double? Result(CancellationToken cancellationToken)
    {
        if (_flux.Count < MinSeconds * _perSecond)
        {
            return null;
        }

        var onsets = Onsets();
        if (Math.Sqrt(onsets.Average(value => value * value)) < MinOnsets)
        {
            return null;
        }

        var longest = Math.Min((int)(_perSecond * 60 / MinBpm * 4) + 2, _flux.Count / 2);
        var correlation = Autocorrelate(onsets, longest, cancellationToken);
        var (best, bestScore, clarity) = (0.0, double.MinValue, 0.0);
        for (var bpm = MinBpm; bpm <= MaxBpm; bpm *= 1.0025)
        {
            // Der Schlag, zwei und vier Schläge: Ein echtes Tempo wiederholt sich auch im Takt.
            var lag = _perSecond * 60 / bpm;
            var one = At(correlation, lag);
            var score = (one + At(correlation, 2 * lag) + At(correlation, 4 * lag)) / 3
                * Math.Exp(-0.5 * Math.Pow(Math.Log2(bpm / CenterBpm) / CenterWidth, 2));
            if (score > bestScore)
            {
                (best, bestScore, clarity) = (bpm, score, one);
            }
        }

        return clarity >= MinClarity ? best : null;
    }

    private void Measure(float[] samples)
    {
        for (var i = 0; i < Size; i++)
        {
            _re[i] = samples[i] * _window[i];
            _im[i] = 0;
        }

        _fft.Transform(_re, _im, inverse: false);
        var sum = 0.0;
        for (var band = 0; band < Bands; band++)
        {
            var energy = 0.0;
            for (var i = _edges[band]; i < Math.Max(_edges[band + 1], _edges[band] + 1); i++)
            {
                energy += (_re[i] * _re[i]) + (_im[i] * _im[i]);
            }

            var level = Math.Log(1 + (10 * Math.Sqrt(energy)));
            sum += _flux.Count == 0 ? 0 : Math.Max(0, level - _before[band]);
            _before[band] = level;
        }

        _flux.Add((float)sum);
    }

    /// <summary>Zieht den gleitenden Mittelwert über eine Sekunde ab: Nur Anschläge bleiben, keine langsamen Verläufe.</summary>
    private float[] Onsets()
    {
        const int Half = 50;
        var result = new float[_flux.Count];
        for (var i = 0; i < result.Length; i++)
        {
            var from = Math.Max(0, i - Half);
            var to = Math.Min(result.Length, i + Half + 1);
            var mean = 0f;
            for (var j = from; j < to; j++)
            {
                mean += _flux[j];
            }

            result[i] = Math.Max(0, _flux[i] - (mean / (to - from)));
        }

        var average = result.Average();
        for (var i = 0; i < result.Length; i++)
        {
            result[i] -= average;
        }

        return result;
    }

    private static double[] Autocorrelate(float[] values, int longest, CancellationToken cancellationToken)
    {
        var result = new double[longest + 1];
        for (var lag = 0; lag <= longest; lag++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var sum = 0.0;
            for (var i = 0; i + lag < values.Length; i++)
            {
                sum += values[i] * values[i + lag];
            }

            result[lag] = sum / (values.Length - lag);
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
