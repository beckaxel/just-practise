namespace JustPractise.Core.Tuner;

/// <summary>Ein Punkt im Verlauf der Tonhöhe.</summary>
/// <param name="At">Zeit seit Beginn des Verlaufs</param>
/// <param name="Midi">der nächstgelegene Halbton, klingend</param>
/// <param name="Cents">Abweichung davon in Cent</param>
public readonly record struct PitchPoint(TimeSpan At, int Midi, double Cents);

/// <summary>
/// Der Verlauf der Tonhöhe über die letzten Sekunden. Die Zeit läuft mit <see cref="Advance"/> weiter, auch wenn gerade
/// kein Ton erkannt wird; dann entsteht eine Lücke.
/// </summary>
public sealed class PitchHistory
{
    public static readonly TimeSpan Length = TimeSpan.FromSeconds(10);

    /// <summary>So viel bleibt länger erhalten, weil die Anzeige der Messung etwas nachläuft.</summary>
    public static readonly TimeSpan Reserve = TimeSpan.FromSeconds(1);

    private readonly List<PitchPoint> _points = [];

    /// <summary>Vom ältesten zum jüngsten.</summary>
    public IReadOnlyList<PitchPoint> Points => _points;

    /// <summary>Das Ende des Verlaufs: die Zeit der jüngsten Messung, mit oder ohne Ton.</summary>
    public TimeSpan Now { get; private set; }

    /// <summary>Lässt die Zeit weiterlaufen; was zu alt ist, fällt weg.</summary>
    public void Advance(TimeSpan by)
    {
        Now += by;
        _points.RemoveAll(point => Now - point.At > Length + Reserve);
    }

    /// <summary>Ein Ton zur Zeit <see cref="Now"/>.</summary>
    public void Add(int midi, double cents) => _points.Add(new PitchPoint(Now, midi, cents));

    public void Clear() => _points.Clear();
}
