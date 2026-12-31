namespace JustPractise.Core.Exercises;

/// <summary>Die rhythmischen Elemente, aus denen die Tonleiterübung ihre Rhythmen baut.</summary>
public enum RhythmElement
{
    Half,
    HalfRest,
    Quarter,
    QuarterRest,
    Eighth,
    EighthRest,
}

/// <summary>Eine Note oder Pause im Rhythmus; Lage und Dauer in Achteln ab dem Anfang.</summary>
public readonly record struct RhythmEvent(int Start, int Length, bool IsRest);

/// <summary>
/// Erzeugt Rhythmen im 4/4-Takt für eine Tonleiter: Jede Phrase (aufwärts, abwärts) geht in ganzen Takten auf, ihr
/// letzter Ton klingt bis zum Taktende. Die Stufe (1 bis 5) bestimmt, wie komplex es wird.
/// </summary>
public static class ScaleRhythm
{
    public const int Bar = 8;
    public const int MinLevel = 1;
    public const int MaxLevel = 5;
    public const int DefaultLevel = 2;

    public static IReadOnlyList<RhythmElement> AllElements { get; } = Enum.GetValues<RhythmElement>();

    /// <summary>Ein Baustein: Noten (<c>true</c>) und Pausen mit ihrer Dauer in Achteln.</summary>
    private sealed record Cell(string Name, (int Length, bool IsRest)[] Parts, int MinLevel, RhythmElement[] Needs, double Weight)
    {
        public int Length => Parts.Sum(part => part.Length);

        public int Notes => Parts.Count(part => !part.IsRest);

        public bool StartsWithRest => Parts[0].IsRest;
    }

    private static readonly Cell[] Cells =
    [
        new("Q", [(2, false)], 2, [RhythmElement.Quarter], 1),
        new("EE", [(1, false), (1, false)], 2, [RhythmElement.Eighth], 1),
        new("H", [(4, false)], 2, [RhythmElement.Half], 0.8),
        new("q", [(2, true)], 2, [RhythmElement.QuarterRest], 0.4),
        new("h", [(4, true)], 2, [RhythmElement.HalfRest], 0.25),
        new("eE", [(1, true), (1, false)], 3, [RhythmElement.EighthRest, RhythmElement.Eighth], 0.5),
        new("Ee", [(1, false), (1, true)], 3, [RhythmElement.EighthRest, RhythmElement.Eighth], 0.4),
        new("EQE", [(1, false), (2, false), (1, false)], 4, [RhythmElement.Eighth, RhythmElement.Quarter], 0.6),
        new("eQE", [(1, true), (2, false), (1, false)], 5, [RhythmElement.EighthRest, RhythmElement.Eighth, RhythmElement.Quarter], 0.5),
    ];

    /// <summary>
    /// Ein neuer Rhythmus für Phrasen mit so vielen Tönen wie in <paramref name="phrases"/> (z. B. aufwärts und
    /// abwärts), nach Möglichkeit ein anderer als <paramref name="previous"/>. Jede Phrase beginnt mit einem neuen
    /// Takt, ihr letzter Ton klingt bis zum Taktende. Ohne gewählten Notenwert gelten Viertel.
    /// </summary>
    public static IReadOnlyList<RhythmEvent> Generate(
        IReadOnlyList<int> phrases,
        IReadOnlyCollection<RhythmElement> elements,
        int level,
        IReadOnlyList<RhythmEvent>? previous,
        Random random)
    {
        ArgumentNullException.ThrowIfNull(phrases);
        ArgumentNullException.ThrowIfNull(elements);
        ArgumentNullException.ThrowIfNull(random);
        if (phrases.Count == 0 || phrases.Any(notes => notes < 1))
        {
            throw new ArgumentOutOfRangeException(nameof(phrases), "Every phrase needs at least one note.");
        }

        level = Math.Clamp(level, MinLevel, MaxLevel);
        var chosen = elements.ToHashSet();
        if (!chosen.Overlaps([RhythmElement.Half, RhythmElement.Quarter, RhythmElement.Eighth]))
        {
            chosen.Add(RhythmElement.Quarter);
        }

        IReadOnlyList<RhythmEvent>? fallback = null;
        for (var attempt = 0; attempt < 400; attempt++)
        {
            var rhythm = level == 1 || attempt >= 300 ? Uniform(phrases, chosen, random) : Build(phrases, chosen, level, random);
            if (rhythm is null)
            {
                continue;
            }

            fallback ??= rhythm;
            if (previous is null || !rhythm.SequenceEqual(previous))
            {
                return rhythm;
            }
        }

        return fallback ?? Uniform(phrases, [RhythmElement.Quarter], random)!;
    }

    /// <summary>
    /// Wo der letzte Ton einer Phrase beginnen darf: auf einem Schlag, auf der letzten Achtel des Takts (dann ist er
    /// eine Achtel) oder auf „3 und“ (dann eine punktierte Viertel). So geht es ohne Überbindung bis zum Taktende.
    /// </summary>
    private static bool CanEnd(int position) => position % 2 == 0 || position % Bar is 5 or 7;

    /// <summary>
    /// Stufe 1: ein Notenwert durchgehend, in allen Phrasen derselbe. Das sind Viertel, wenn sie gewählt sind: Halbe
    /// oder Achtel wären dasselbe in anderem Tempo, und das gibt das Metronom vor.
    /// </summary>
    private static List<RhythmEvent>? Uniform(IReadOnlyList<int> phrases, HashSet<RhythmElement> chosen, Random random)
    {
        var lengths = new[] { (RhythmElement.Half, 4), (RhythmElement.Quarter, 2), (RhythmElement.Eighth, 1) }
            .Where(value => chosen.Contains(value.Item1) && phrases.All(notes => CanEnd((notes - 1) * value.Item2)))
            .Select(value => value.Item2)
            .ToArray();
        if (lengths.Length == 0)
        {
            return null;
        }

        var length = lengths.Contains(2) ? 2 : lengths[random.Next(lengths.Length)];
        var events = new List<RhythmEvent>();
        var position = 0;
        foreach (var notes in phrases)
        {
            for (var i = 0; i < notes - 1; i++)
            {
                events.Add(new RhythmEvent(position, length, false));
                position += length;
            }

            position = Finish(events, position);
        }

        return events;
    }

    /// <summary>Stufen 2 bis 5: Bausteine Takt für Takt, bei Stufe 2 ein Takt, der sich in allen Phrasen wiederholt.</summary>
    private static List<RhythmEvent>? Build(IReadOnlyList<int> phrases, HashSet<RhythmElement> chosen, int level, Random random)
    {
        var cells = Cells.Where(cell => cell.MinLevel <= level && cell.Needs.All(chosen.Contains)).ToArray();
        if (!cells.Any(cell => cell.Notes > 0))
        {
            return null;
        }

        var pattern = level == 2 ? Pattern(cells, random) : null;
        var events = new List<RhythmEvent>();
        var position = 0;
        foreach (var notes in phrases)
        {
            var end = Phrase(events, position, notes, cells, level, pattern, random);
            if (end is not { } next)
            {
                return null;
            }

            position = next;
        }

        return events;
    }

    /// <summary>Eine Phrase ab <paramref name="start"/> (Taktanfang); gibt zurück, wo die nächste beginnt.</summary>
    private static int? Phrase(List<RhythmEvent> events, int start, int notes, Cell[] cells, int level, List<Cell>? pattern, Random random)
    {
        var first = events.Count;
        var position = start;
        var count = 0;
        var index = 0;
        Cell? last = null;
        while (count < notes - 1)
        {
            var cell = pattern is not null
                ? pattern[index++ % pattern.Count]
                : Pick(cells, position, level, last, events.Count == first, random);
            if (cell is null || count + cell.Notes > notes - 1)
            {
                return null;
            }

            var at = position;
            foreach (var (length, isRest) in cell.Parts)
            {
                events.Add(new RhythmEvent(at, length, isRest));
                at += length;
            }

            position = at;
            count += cell.Notes;
            last = cell;
        }

        // Pausen hinter dem letzten Ton vor dem Schluss gehören nicht dazu.
        while (events.Count > first && events[^1].IsRest)
        {
            position = events[^1].Start;
            events.RemoveAt(events.Count - 1);
        }

        return CanEnd(position) ? Finish(events, position) : null;
    }

    /// <summary>
    /// Stufe 2: ein Takt aus Bausteinen auf den Schlägen, mit mindestens zwei verschiedenen, wenn es geht. Nur aus Halben und halben Pausen wäre er zu
    /// träge: Etwas so Kurzes wie ein Viertel ist immer dabei, außer es ist nicht gewählt.
    /// </summary>
    private static List<Cell>? Pattern(Cell[] cells, Random random)
    {
        var onBeat = cells.Where(cell => cell.Name is "Q" or "EE" or "H" or "q" or "h").ToArray();
        List<Cell>? best = null;
        for (var attempt = 0; attempt < 20; attempt++)
        {
            var bar = new List<Cell>();
            var position = 0;
            while (position < Bar)
            {
                var cell = Pick(onBeat, position, 2, bar.Count > 0 ? bar[^1] : null, bar.Count == 0, random);
                if (cell is null)
                {
                    break;
                }

                bar.Add(cell);
                position += cell.Length;
            }

            if (position != Bar || bar.Sum(cell => cell.Notes) == 0)
            {
                continue;
            }

            var lively = bar.Any(cell => cell.Parts.Any(part => part.Length <= 2));
            best = best is null || (lively && best.TrueForAll(cell => cell.Length > 2)) ? bar : best;
            if (lively && bar.Select(cell => cell.Name).Distinct().Count() > 1)
            {
                return bar;
            }
        }

        return best;
    }

    /// <summary>
    /// Ein Baustein, der an <paramref name="position"/> passt: nicht über den Taktstrich, Halbe und halbe Pausen auf
    /// 1 oder 3 (ab Stufe 4 die Halbe auch auf 2), nicht mit einer Pause anfangen, nicht zwei Pausen hintereinander.
    /// </summary>
    private static Cell? Pick(Cell[] cells, int position, int level, Cell? last, bool first, Random random)
    {
        var inBar = position % Bar;
        var fitting = cells.Where(cell =>
            inBar + cell.Length <= Bar
            && (cell.Name is not ("H" or "h") || inBar % 4 == 0 || (cell.Name == "H" && level >= 4 && inBar == 2))
            && !(cell.StartsWithRest && (first || last is { Notes: 0 } || last?.Parts[^1].IsRest == true)))
            .ToArray();
        if (fitting.Length == 0)
        {
            return null;
        }

        double Weight(Cell cell) =>
            cell.Weight * (level == 5 && cell.Name is "EQE" or "eQE" ? 2 : 1) * (cell.Name == "H" && inBar == 2 ? 0.6 : 1);
        var total = fitting.Sum(Weight);
        var pick = random.NextDouble() * total;
        foreach (var cell in fitting)
        {
            pick -= Weight(cell);
            if (pick < 0)
            {
                return cell;
            }
        }

        return fitting[^1];
    }

    /// <summary>Der letzte Ton der Phrase klingt bis zum Taktende; gibt den Anfang des nächsten Takts zurück.</summary>
    private static int Finish(List<RhythmEvent> events, int position)
    {
        var rest = Bar - (position % Bar);
        events.Add(new RhythmEvent(position, rest, false));
        return position + rest;
    }
}
