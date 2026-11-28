namespace JustPractise.Core.Pieces;

/// <summary>
/// Die Übeabschnitte einer Datei: Übemarker teilen das Stück wie Lesezeichen, dazu der gewählte Abschnitt.
/// Unveränderlich; jede Änderung liefert neue Abschnitte.
/// </summary>
/// <remarks>
/// Zeiten in ganzen Millisekunden vom Anfang des Stücks. Abschnitt 0 beginnt am Anfang, Abschnitt <c>i</c> am
/// Übemarker <c>i − 1</c>, der letzte endet am Ende des Stücks. Ohne Übemarker gibt es nur einen Abschnitt, das
/// ganze Stück; einzeln wählen lässt er sich dann nicht.
/// </remarks>
public sealed class PracticeSections
{
    /// <summary>So kurz darf ein Abschnitt höchstens werden; näher setzt oder schiebt man keinen Übemarker heran.</summary>
    public const int MinLengthMs = 100;

    private readonly int[] _markers;

    private PracticeSections(int[] markers, int? selected)
    {
        _markers = markers;
        Selected = selected is { } index && index >= 0 && index < markers.Length + 1 && markers.Length > 0 ? index : null;
    }

    public static PracticeSections None { get; } = new([], null);

    /// <summary>Die Übemarker, aufsteigend.</summary>
    public IReadOnlyList<int> Markers => _markers;

    /// <summary>Die Zahl der Abschnitte, eins mehr als Übemarker.</summary>
    public int Count => _markers.Length + 1;

    /// <summary>Der gewählte Abschnitt, <c>null</c> heißt das ganze Stück.</summary>
    public int? Selected { get; }

    /// <summary>Liest die Abschnitte aus der Sidecar-Datei; Unsinniges (doppelt, vor dem Anfang) fällt weg.</summary>
    public static PracticeSections From(FileSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (settings.Sections is not { Count: > 1 } sections)
        {
            return None;
        }

        var markers = sections.Select(section => section.StartMs).Where(start => start > 0).Distinct().Order().ToArray();
        return new PracticeSections(markers, settings.Selected);
    }

    public int StartMs(int section) => section == 0 ? 0 : _markers[section - 1];

    /// <summary>Das Ende eines Abschnitts, <c>null</c> für den letzten: Er endet mit dem Stück.</summary>
    public int? EndMs(int section) => section < _markers.Length ? _markers[section] : null;

    /// <summary>Der Abschnitt, in dem die Stelle liegt.</summary>
    public int SectionAt(double ms)
    {
        var section = 0;
        while (section < _markers.Length && ms >= _markers[section])
        {
            section++;
        }

        return section;
    }

    /// <summary>Wählt einen Abschnitt oder mit <c>null</c> das ganze Stück.</summary>
    public PracticeSections Select(int? section) => new(_markers, section);

    /// <summary>
    /// Setzt einen Übemarker. Zu nah an einem anderen, am Anfang oder am Ende (<paramref name="durationMs"/>, soweit
    /// bekannt) bleibt alles, wie es ist. War der geteilte Abschnitt gewählt, ist danach der Teil ab dem Marker
    /// gewählt, denn dort spielt es gerade.
    /// </summary>
    public PracticeSections AddMarker(int ms, int? durationMs)
    {
        if (ms < MinLengthMs || (durationMs is { } duration && ms > duration - MinLengthMs) ||
            _markers.Any(marker => Math.Abs(marker - ms) < MinLengthMs))
        {
            return this;
        }

        var split = SectionAt(ms);
        int[] markers = [.. _markers.Take(split), ms, .. _markers.Skip(split)];
        var selected = Selected is { } index && index >= split ? index + 1 : Selected;
        return new PracticeSections(markers, selected);
    }

    /// <summary>Löscht einen Übemarker; die beiden Abschnitte daneben werden zu einem.</summary>
    public PracticeSections RemoveMarker(int marker)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(marker);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(marker, _markers.Length);
        int[] markers = [.. _markers.Take(marker), .. _markers.Skip(marker + 1)];
        var selected = Selected is { } index && index > marker ? index - 1 : Selected;
        return new PracticeSections(markers, selected);
    }

    /// <summary>Verschiebt einen Übemarker, höchstens bis <see cref="MinLengthMs"/> an seine Nachbarn heran.</summary>
    public PracticeSections MoveMarker(int marker, int ms, int? durationMs)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(marker);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(marker, _markers.Length);
        var low = (marker == 0 ? 0 : _markers[marker - 1]) + MinLengthMs;
        var high = marker + 1 < _markers.Length ? _markers[marker + 1] - MinLengthMs : (durationMs ?? int.MaxValue) - MinLengthMs;
        var clamped = Math.Clamp(ms, low, Math.Max(low, high));
        if (clamped == _markers[marker])
        {
            return this;
        }

        var markers = (int[])_markers.Clone();
        markers[marker] = clamped;
        return new PracticeSections(markers, Selected);
    }
}
