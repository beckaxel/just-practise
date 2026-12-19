using JustPractise.Core.Tuner;

namespace JustPractise.App.Tuner;

/// <summary>Was Verlauf und Übersicht zeigen; nach jeder Messung ein neues Objekt, damit sie sich neu zeichnen.</summary>
/// <remarks>
/// Mit Absicht kein Record: Die Punkte sind immer dieselbe Liste. Zwei Objekte wären dann gleich, die Änderung würde
/// nicht gemeldet, und der Verlauf bliebe stehen.
/// </remarks>
/// <param name="duration">die Länge der Aufzeichnung, auch wenn am Ende kein Ton erkannt wird</param>
/// <param name="isRunning">es wird noch aufgezeichnet</param>
/// <param name="nameOf">der angezeigte Name zu einem klingenden Halbton</param>
public sealed class PitchTrace(IReadOnlyList<PitchPoint> points, TimeSpan duration, bool isRunning, Func<int, string> nameOf)
{
    /// <summary>So viel ist auf einmal zu sehen.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromSeconds(10);

    public static PitchTrace Empty { get; } = new([], TimeSpan.Zero, false, _ => "");

    public IReadOnlyList<PitchPoint> Points { get; } = points;

    public TimeSpan Duration { get; } = duration;

    public bool IsRunning { get; } = isRunning;

    /// <summary>Nach dem Stopp lässt sich zurückgehen, wenn nicht schon alles zu sehen ist.</summary>
    public bool CanScroll => !IsRunning && Duration > Window;

    public string NameOf(int midi) => nameOf(midi);

    /// <summary>Hält den rechten Rand des Ausschnitts in der Aufzeichnung.</summary>
    public TimeSpan Clamp(TimeSpan position)
    {
        var first = Duration < Window ? Duration : Window;
        return position < first ? first : position > Duration ? Duration : position;
    }
}
