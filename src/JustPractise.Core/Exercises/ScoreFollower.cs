namespace JustPractise.Core.Exercises;

/// <summary>
/// Läuft in den Noten mit dem Metronom mit: Es beginnt mit einer Eins und zählt ab da die Schläge, jeder eine Viertel.
/// Die Taktart des Metronoms spielt danach keine Rolle.
/// </summary>
/// <remarks>
/// Er sieht die Schläge so, wie sie die Oberfläche regelmäßig abholt, siehe <see cref="Metronome.TempoTrainer"/>. Schläge
/// zwischen zwei Abfragen zählt er an der Stelle im Takt mit.
/// </remarks>
public sealed class ScoreFollower
{
    /// <summary>Hat so lange niemand abgefragt, z. B. weil die Noten nicht zu sehen waren, beginnt er neu.</summary>
    private static readonly TimeSpan MaxPause = TimeSpan.FromSeconds(0.5);

    private long? _lastFrame;
    private int _lastIndex;
    private int _lastBeats;
    private int? _beat;
    private TimeSpan _beatAt;
    private TimeSpan _seenAt;

    /// <summary>Das Metronom steht; sein nächster Start beginnt sofort mit der ersten Note.</summary>
    public void Stop()
    {
        _lastFrame = null;
        _beat = null;
    }

    /// <summary>Es stehen andere Noten da: Sie beginnen mit der nächsten Eins.</summary>
    public void Restart() => _beat = null;

    /// <summary>Nimmt den zuletzt gespielten Schlag auf.</summary>
    /// <param name="now">die Zeit seit einem festen Punkt</param>
    /// <returns>wie viele Achtel seit der ersten Note vergangen sind; <c>null</c>, solange er auf die Eins wartet</returns>
    public int? Observe(long frame, int indexInBar, int beatsInBar, int bpm, TimeSpan now)
    {
        if (now - _seenAt > MaxPause || beatsInBar != _lastBeats)
        {
            _beat = null;
        }

        _seenAt = now;
        _lastBeats = beatsInBar;
        if (frame != _lastFrame)
        {
            if (_beat is { } beat)
            {
                var passed = (((indexInBar - _lastIndex) % beatsInBar) + beatsInBar) % beatsInBar;
                _beat = beat + (passed == 0 ? beatsInBar : passed);
            }
            else if (indexInBar == 0)
            {
                _beat = 0;
            }

            _lastFrame = frame;
            _lastIndex = indexInBar;
            _beatAt = now;
        }

        return _beat is { } current ? (2 * current) + (now - _beatAt >= TimeSpan.FromMinutes(0.5 / bpm) ? 1 : 0) : null;
    }
}
