namespace JustPractise.Core.Metronome;

/// <summary>
/// Tap-Tempo: Aus den Zeitpunkten der letzten Tipps ergibt sich das Tempo, als Mittelwert ihrer Abstände.
/// </summary>
/// <remarks>
/// Ab dem zweiten Tipp gibt es ein Tempo. Zählen die letzten <see cref="MaxTaps"/> Tipps; nach einer Pause von mehr
/// als <see cref="Timeout"/> beginnt das Tippen von vorn. Die Pause ist etwas länger als der Abstand bei 30 BPM (2 s),
/// damit sich auch das langsamste Tempo eintippen lässt.
/// </remarks>
public sealed class TapTempo
{
    public const int MaxTaps = 6;

    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(2.5);

    private readonly TimeSpan[] _taps = new TimeSpan[MaxTaps];
    private int _count;

    /// <summary>Nimmt einen Tipp zum Zeitpunkt <paramref name="now"/> auf und liefert das Tempo, sobald es eins gibt.</summary>
    public int? Tap(TimeSpan now)
    {
        if (_count > 0 && (now - _taps[_count - 1] > Timeout || now <= _taps[_count - 1]))
        {
            _count = 0;
        }

        if (_count == MaxTaps)
        {
            Array.Copy(_taps, 1, _taps, 0, MaxTaps - 1);
            _count--;
        }

        _taps[_count++] = now;
        if (_count < 2)
        {
            return null;
        }

        var interval = (_taps[_count - 1] - _taps[0]).TotalSeconds / (_count - 1);
        return Math.Clamp((int)Math.Round(60 / interval), BeatClock.MinBpm, BeatClock.MaxBpm);
    }
}
