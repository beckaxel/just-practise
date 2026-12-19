namespace JustPractise.Core.Tuner;

/// <summary>Ein Punkt in der Aufzeichnung der Tonhöhe.</summary>
/// <param name="At">Zeit seit Beginn der Aufzeichnung</param>
/// <param name="Midi">der nächstgelegene Halbton, klingend</param>
/// <param name="Cents">Abweichung davon in Cent</param>
public readonly record struct PitchPoint(TimeSpan At, int Midi, double Cents);

/// <summary>
/// Eine Aufzeichnung der Tonhöhe vom Start bis zum Stopp, ohne den Ton selbst. Die Zeit läuft mit <see cref="Advance"/>
/// weiter, auch wenn gerade kein Ton erkannt wird; dann entsteht eine Lücke.
/// </summary>
/// <remarks>Eine Stunde sind höchstens 90 000 Punkte, gut 2 MB; eine Grenze braucht es deshalb nicht.</remarks>
public sealed class PitchRecording
{
    private readonly List<PitchPoint> _points = [];

    /// <summary>Vom ältesten zum jüngsten.</summary>
    public IReadOnlyList<PitchPoint> Points => _points;

    /// <summary>Die Länge bis zur jüngsten Messung, mit oder ohne Ton.</summary>
    public TimeSpan Duration { get; private set; }

    /// <summary>Lässt die Zeit weiterlaufen.</summary>
    public void Advance(TimeSpan by) => Duration += by;

    /// <summary>Ein Ton zur Zeit <see cref="Duration"/>.</summary>
    public void Add(int midi, double cents) => _points.Add(new PitchPoint(Duration, midi, cents));

    /// <summary>Der Index des ersten Punkts ab dieser Zeit; die Anzahl, wenn danach keiner mehr kommt.</summary>
    public static int FirstFrom(IReadOnlyList<PitchPoint> points, TimeSpan time)
    {
        ArgumentNullException.ThrowIfNull(points);
        var (low, high) = (0, points.Count);
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (points[middle].At < time)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }
}
