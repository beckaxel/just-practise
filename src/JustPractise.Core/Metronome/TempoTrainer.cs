namespace JustPractise.Core.Metronome;

/// <summary>
/// Der Tempotrainer: Er zählt die vollen Takte und erhöht das Tempo nach jeweils <c>bars</c> Takten um
/// <c>stepBpm</c>, höchstens bis <see cref="BeatClock.MaxBpm"/>.
/// </summary>
/// <remarks>
/// Er sieht die Schläge so, wie sie die Oberfläche regelmäßig abholt: den zuletzt gespielten Schlag mit seiner
/// Stelle im Takt. Ein neuer Takt beginnt mit der Eins oder, falls die Eins zwischen zwei Abfragen lag, sobald die
/// Zählung im Takt zurückspringt. Das neue Tempo gilt damit ab der Eins des neuen Takts.
/// </remarks>
public sealed class TempoTrainer
{
    public const int DefaultBars = 4;
    public const int MaxBars = 32;
    public const int DefaultStepBpm = 4;
    public const int MaxStepBpm = 20;

    private long _lastFrame = -1;
    private int _lastIndex = -1;
    private int _bars;

    /// <summary>Beginnt die Zählung von vorn, z. B. beim Start des Metronoms.</summary>
    public void Restart()
    {
        _lastFrame = -1;
        _lastIndex = -1;
        _bars = 0;
    }

    /// <summary>
    /// Nimmt den zuletzt gespielten Schlag auf und liefert das neue Tempo, wenn es Zeit für den nächsten Schritt ist.
    /// </summary>
    public int? Observe(long frame, int indexInBar, int bpm, int bars, int stepBpm)
    {
        if (frame == _lastFrame)
        {
            return null;
        }

        var newBar = _lastFrame >= 0 && (indexInBar == 0 || indexInBar < _lastIndex);
        _lastFrame = frame;
        _lastIndex = indexInBar;
        if (!newBar || ++_bars % Math.Max(1, bars) != 0)
        {
            return null;
        }

        var next = Math.Min(bpm + Math.Max(1, stepBpm), BeatClock.MaxBpm);
        return next == bpm ? null : next;
    }
}
