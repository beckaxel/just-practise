namespace JustPractise.Core.Metronome;

/// <summary>Ein Klick des Metronoms: ein Schlag oder eine Unterteilung dazwischen.</summary>
/// <param name="Frame">das Sample, in dem der Klick beginnt</param>
/// <param name="IndexInBar">der Schlag im Takt, 0 ist die Eins; bei einer Unterteilung der Schlag davor</param>
/// <param name="Accented">der Schlag ist betont</param>
/// <param name="Subdivision">0 für den Schlag selbst, sonst die wievielte Unterteilung nach ihm (ab 1)</param>
/// <param name="Skipped">der Schlag fällt zufällig aus; er zählt mit, ist aber nicht zu hören, auch seine Unterteilungen nicht</param>
public readonly record struct Beat(long Frame, int IndexInBar, bool Accented, int Subdivision = 0, bool Skipped = false)
{
    public bool IsSubdivision => Subdivision > 0;
}

/// <summary>
/// Der Taktgeber des Metronoms: Er rechnet in Samples aus, wann welcher Schlag kommt.
/// </summary>
/// <remarks>
/// Gehört dem Audio-Thread: nicht threadsicher, legt keinen Speicher an. Änderungen aus der Oberfläche
/// reicht die Audio-Schicht über eine lock-freie Warteschlange herein.
/// Die Schläge werden von einem Ankerpunkt aus berechnet statt aufaddiert, damit sich über lange Zeit
/// keine Rundungsfehler ansammeln. Ein Schlag ist eine Zählzeit der Taktart; die BPM beziehen sich auf sie.
/// Mit einer Unterteilung (<see cref="Subdivisions"/> Klicks pro Schlag) kommen zwischen den Schlägen gleichmäßig
/// verteilte Klicks, gerechnet vom letzten Schlag aus. Ändert sich das Tempo, gelten sie ab da im neuen Abstand.
/// Swing (<see cref="Swing"/>) verschiebt bei Achteln den Offbeat, bei Sechzehnteln den zweiten Sechzehntel jeder
/// Achtel: 0,5 ist gerade, 2/3 triolisch, 0,75 punktiert.
/// Auf Wunsch fallen Schläge zufällig aus (<see cref="SkipChance"/>), damit man den Takt selbst hält. Der erste Takt nach
/// dem Start ist immer vollständig, mindestens aber zwei Schläge, sonst gäbe es kein Tempo.
/// </remarks>
public sealed class BeatClock
{
    public const int MinBpm = 30;
    public const int MaxBpm = 250;

    /// <summary>Höchstens so viele Klicks pro Schlag (Sextolen); 1 heißt ohne Unterteilung.</summary>
    public const int MaxSubdivisions = 6;

    public const double StraightSwing = 0.5;
    public const double MaxSwing = 0.75;

    private readonly int _sampleRate;

    private double _framesPerBeat;
    private double _anchor;
    private long _beatsSinceAnchor;
    private double _lastBeat;
    private bool _hasLastBeat;
    private int _nextIndexInBar;
    private int _currentIndexInBar;
    private int _nextSubdivision;
    private readonly Random _random;
    private int _countIn;
    private bool _isSkipping;

    /// <param name="random">entscheidet, welche Schläge ausfallen; ohne Angabe jedes Mal anders</param>
    public BeatClock(int sampleRate, int bpm, Meter meter, Random? random = null)
    {
        _random = random ?? new Random();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        _sampleRate = sampleRate;
        Meter = meter;
        SetBpm(bpm);
    }

    public int SampleRate => _sampleRate;

    public int Bpm { get; private set; }

    public Meter Meter { get; private set; }

    /// <summary>Klicks pro Schlag: 1 ohne Unterteilung, 2 Achtel, 3 Triolen, 4 Sechzehntel, 5 Quintolen, 6 Sextolen.</summary>
    public int Subdivisions { get; private set; } = 1;

    /// <summary>
    /// Wo der Offbeat in seinem Paar liegt, als Anteil von 0,5 (gerade) bis 0,75 (punktiert). Wirkt nur bei Achteln und
    /// Sechzehnteln.
    /// </summary>
    public double Swing
    {
        get;
        set => field = Math.Clamp(value, StraightSwing, MaxSwing);
    } = StraightSwing;

    /// <summary>Mit welcher Wahrscheinlichkeit ein Schlag ausfällt, von 0 (nie) bis 1; gilt ab dem nächsten Schlag.</summary>
    public double SkipChance
    {
        get;
        set => field = Math.Clamp(value, 0, 1);
    }

    /// <summary>Die betonten Schläge, ab Werk nur die Eins.</summary>
    public BeatAccents Accents { get; set; } = BeatAccents.First;

    public bool IsRunning { get; private set; }

    /// <summary>Startet mit der Eins im angegebenen Sample.</summary>
    public void Start(long frame)
    {
        _anchor = frame;
        _beatsSinceAnchor = 0;
        _hasLastBeat = false;
        _nextIndexInBar = 0;
        _nextSubdivision = 0;
        _countIn = Math.Max(Meter.Beats, 2);
        IsRunning = true;
    }

    public void Stop() => IsRunning = false;

    /// <summary>
    /// Ändert das Tempo. Der nächste Schlag kommt im neuen Abstand zum letzten Schlag,
    /// liegt das schon zurück, sofort im Sample <paramref name="now"/>.
    /// </summary>
    public void SetTempo(int bpm, long now)
    {
        SetBpm(bpm);
        if (!IsRunning || !_hasLastBeat)
        {
            return;
        }

        _anchor = Math.Max(_lastBeat + _framesPerBeat, now);
        _beatsSinceAnchor = 0;
    }

    /// <summary>Ändert die Taktart. Passt der nächste Schlag nicht mehr in den Takt, kommt als Nächstes die Eins.</summary>
    public void SetMeter(Meter meter)
    {
        Meter = meter;
        if (_nextIndexInBar >= meter.Beats)
        {
            _nextIndexInBar = 0;
        }
    }

    /// <summary>Ändert die Unterteilung. Passt die nächste Unterteilung nicht mehr, kommt als Nächstes der Schlag.</summary>
    public void SetSubdivisions(int subdivisions)
    {
        Subdivisions = Math.Clamp(subdivisions, 1, MaxSubdivisions);
        if (_nextSubdivision >= Subdivisions)
        {
            _nextSubdivision = 0;
        }
    }

    /// <summary>
    /// Liefert den nächsten Klick, Schlag oder Unterteilung, falls er vor <paramref name="endFrame"/> beginnt.
    /// Der Audio-Callback ruft das pro Block so lange auf, bis es <c>false</c> liefert.
    /// </summary>
    public bool TryNextBeat(long endFrame, out Beat beat)
    {
        var isSubdivision = _nextSubdivision > 0 && _hasLastBeat;
        var time = isSubdivision
            ? _lastBeat + (SubdivisionOffset(_nextSubdivision) * _framesPerBeat)
            : _anchor + (_beatsSinceAnchor * _framesPerBeat);
        var frame = (long)Math.Round(time, MidpointRounding.AwayFromZero);
        if (!IsRunning || frame >= endFrame)
        {
            beat = default;
            return false;
        }

        if (isSubdivision)
        {
            beat = new Beat(frame, _currentIndexInBar, false, _nextSubdivision, _isSkipping);
            _nextSubdivision = (_nextSubdivision + 1) % Subdivisions;
            return true;
        }

        _isSkipping = _countIn == 0 && _random.NextDouble() < SkipChance;
        _countIn = Math.Max(0, _countIn - 1);
        beat = new Beat(frame, _nextIndexInBar, Accents.Contains(_nextIndexInBar), Skipped: _isSkipping);
        _lastBeat = time;
        _hasLastBeat = true;
        _beatsSinceAnchor++;
        _currentIndexInBar = _nextIndexInBar;
        _nextIndexInBar = (_nextIndexInBar + 1) % Meter.Beats;
        _nextSubdivision = Subdivisions > 1 ? 1 : 0;
        return true;
    }

    /// <summary>Wo die <paramref name="index"/>-te Unterteilung im Schlag liegt, als Anteil von 0 bis unter 1.</summary>
    private double SubdivisionOffset(int index) => Subdivisions switch
    {
        2 => Swing,
        4 => ((index / 2) * 0.5) + ((index % 2) * Swing * 0.5),
        _ => (double)index / Subdivisions,
    };

    private void SetBpm(int bpm)
    {
        Bpm = Math.Clamp(bpm, MinBpm, MaxBpm);
        _framesPerBeat = 60.0 * _sampleRate / Bpm;
    }
}
