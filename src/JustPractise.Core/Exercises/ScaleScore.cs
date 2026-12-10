namespace JustPractise.Core.Exercises;

/// <summary>Eine Note oder Pause im Notensatz.</summary>
/// <param name="Start">Lage im Takt in Achteln, 0 bis 7</param>
/// <param name="Length">Dauer in Achteln: 1 Achtel, 2 Viertel, 4 Halbe, 6 punktierte Halbe, 8 Ganze</param>
/// <param name="Note">der Ton; <c>null</c> bei einer Pause</param>
/// <param name="Accidental">das Vorzeichen vor der Note (0 = Auflösungszeichen); <c>null</c> heißt keines</param>
/// <param name="BeamedWithNext">ein Balken verbindet die Achtel mit der nächsten</param>
public sealed record ScoreEvent(int Start, int Length, WrittenNote? Note, int? Accidental, bool BeamedWithNext)
{
    public bool IsRest => Note is null;
}

/// <summary>Ein Takt im 4/4-Takt.</summary>
public sealed record ScoreBar(IReadOnlyList<ScoreEvent> Events);

/// <summary>
/// Die Tonleiter im Rhythmus als Noten im Violinschlüssel: Takte, Vorzeichnung und welche Vorzeichen vor den Noten
/// stehen.
/// </summary>
/// <param name="Fifths">die Vorzeichnung: positiv Kreuze, negativ Be, 0 keine</param>
/// <param name="DownBar">der Takt, mit dem die Abwärtsbewegung beginnt; die Zahl der Takte, wenn es keine gibt</param>
public sealed record ScaleScore(int Fifths, IReadOnlyList<ScoreBar> Bars, int DownBar)
{
    /// <summary>Reihenfolge der Kreuze und Be als Stammtöne: F C G D A E H bzw. H E A D G C F.</summary>
    private static readonly int[] SharpOrder = [3, 0, 4, 1, 5, 2, 6];
    private static readonly int[] FlatOrder = [6, 2, 5, 1, 4, 0, 3];

    /// <summary>
    /// Setzt die Töne in den Rhythmus. Ein Vorzeichen gilt bis zum Taktstrich für dieselbe Linie bzw. denselben
    /// Zwischenraum; was die Vorzeichnung schon sagt, steht nicht noch einmal da.
    /// </summary>
    /// <param name="fifths">die Vorzeichnung; 0, wenn die Vorzeichen vor den Noten stehen sollen</param>
    /// <param name="downNote">der erste Ton der Abwärtsbewegung; <c>null</c>, wenn es keine gibt</param>
    public static ScaleScore Build(IReadOnlyList<WrittenNote> notes, IReadOnlyList<RhythmEvent> rhythm, int fifths, int? downNote = null)
    {
        ArgumentNullException.ThrowIfNull(notes);
        ArgumentNullException.ThrowIfNull(rhythm);
        var signature = Signature(fifths);
        var bars = new List<ScoreBar>();
        var events = new List<ScoreEvent>();
        var inBar = new Dictionary<int, int>();
        var next = 0;
        var bar = 0;
        int? downBar = null;
        foreach (var item in rhythm)
        {
            var itemBar = item.Start / ScaleRhythm.Bar;
            while (bar < itemBar)
            {
                bars.Add(new ScoreBar(Beam(events)));
                events = [];
                inBar.Clear();
                bar++;
            }

            var start = item.Start % ScaleRhythm.Bar;
            if (item.IsRest || next >= notes.Count)
            {
                events.Add(new ScoreEvent(start, item.Length, null, null, false));
                continue;
            }

            if (next == downNote)
            {
                downBar = bar;
            }

            var note = notes[next++];
            var current = inBar.TryGetValue(note.Step, out var alter) ? alter : signature[note.Letter];
            int? accidental = current == note.Alter ? null : note.Alter;
            inBar[note.Step] = note.Alter;
            events.Add(new ScoreEvent(start, item.Length, note, accidental, false));
        }

        if (events.Count > 0)
        {
            bars.Add(new ScoreBar(Beam(events)));
        }

        return new ScaleScore(fifths, bars, downBar ?? bars.Count);
    }

    /// <summary>Die Stammtöne mit Vorzeichen in der Vorzeichnung.</summary>
    public static IReadOnlyList<int> SignatureLetters(int fifths) =>
        fifths >= 0 ? SharpOrder[..Math.Min(fifths, 7)] : FlatOrder[..Math.Min(-fifths, 7)];

    private static int[] Signature(int fifths)
    {
        var alter = new int[7];
        foreach (var letter in SignatureLetters(fifths))
        {
            alter[letter] = Math.Sign(fifths);
        }

        return alter;
    }

    /// <summary>Zwei Achtelnoten im selben Schlag bekommen einen Balken.</summary>
    private static List<ScoreEvent> Beam(List<ScoreEvent> events)
    {
        for (var i = 0; i + 1 < events.Count; i++)
        {
            var (first, second) = (events[i], events[i + 1]);
            if (first is { Length: 1, IsRest: false } && second is { Length: 1, IsRest: false }
                && first.Start % 2 == 0 && second.Start == first.Start + 1)
            {
                events[i] = first with { BeamedWithNext = true };
            }
        }

        return events;
    }
}
