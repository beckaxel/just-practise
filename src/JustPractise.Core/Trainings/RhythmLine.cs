namespace JustPractise.Core.Trainings;

/// <summary>Zeichen an einer Note: gestoßen (Punkt) oder betont (Akzent).</summary>
public enum Articulation
{
    None,
    Staccato,
    Accent,
}

/// <summary>Eine Note der Rhythmuszeile.</summary>
/// <param name="Value">der Notenwert</param>
/// <param name="Start">Beginn im Takt in Zwölfteln eines Viertels (ein Takt hat 48)</param>
/// <param name="Beam">Noten mit derselben Nummer hängen an einem Balken; <c>null</c> heißt ohne Balken (Viertel)</param>
/// <param name="Articulation">Punkt oder Akzent</param>
/// <param name="SlurStart">hier beginnt ein Bogen</param>
/// <param name="SlurEnd">hier endet ein Bogen</param>
public sealed record RhythmNote(NoteValue Value, int Start, int? Beam, Articulation Articulation, bool SlurStart, bool SlurEnd);

/// <summary>
/// Ein Takt in Notenschrift, der zeigt, wie man die Tonleiter spielt: Rhythmus und Phrasierung auf einer Linie, ohne
/// Tonhöhen. Das Muster wiederholt sich Takt für Takt.
/// </summary>
public sealed record RhythmLine(IReadOnlyList<RhythmNote> Notes, bool Swing, bool Triplets)
{
    /// <summary>Ein Viertel in den Einheiten von <see cref="RhythmNote.Start"/>.</summary>
    public const int Quarter = 12;

    public static RhythmLine For(Rhythm rhythm, Phrasing phrasing)
    {
        var values = Rhythms.Bar(rhythm);
        var notes = new List<RhythmNote>(values.Count);
        var start = 0;
        for (var i = 0; i < values.Count; i++)
        {
            var value = values[i];
            int? beam = value == NoteValue.Quarter ? null : start / Quarter;
            var (articulation, slurStart, slurEnd) = Mark(phrasing, i, values.Count);
            notes.Add(new RhythmNote(value, start, beam, articulation, slurStart, slurEnd));
            start += Length(value);
        }

        return new RhythmLine(notes, rhythm == Rhythm.SwingEighths, rhythm == Rhythm.Triplets);
    }

    /// <summary>Die Dauer in Zwölfteln eines Viertels.</summary>
    public static int Length(NoteValue value) => value switch
    {
        NoteValue.Quarter => 12,
        NoteValue.Eighth => 6,
        NoteValue.DottedEighth => 9,
        NoteValue.Sixteenth => 3,
        _ => 4,
    };

    private static (Articulation Articulation, bool SlurStart, bool SlurEnd) Mark(Phrasing phrasing, int index, int count)
    {
        var position = index % Rhythms.Period(phrasing);
        return phrasing switch
        {
            Phrasing.AllSlurred => (Articulation.None, index == 0, index == count - 1),
            Phrasing.AllTongued => (Articulation.Staccato, false, false),
            Phrasing.TwoSlurredTwoTongued => position < 2 ? Slur(position, 0, 1) : Tongued,
            Phrasing.TwoTonguedTwoSlurred => position < 2 ? Tongued : Slur(position, 2, 3),
            Phrasing.OneTonguedThreeSlurred => position == 0 ? Tongued : Slur(position, 1, 3),
            Phrasing.ThreeSlurredOneTongued => position == 3 ? Tongued : Slur(position, 0, 2),
            _ => (position == 0 ? Articulation.Accent : Articulation.None, false, false),
        };
    }

    private static (Articulation, bool, bool) Tongued => (Articulation.Staccato, false, false);

    private static (Articulation, bool, bool) Slur(int position, int first, int last) =>
        (Articulation.None, position == first, position == last);
}
