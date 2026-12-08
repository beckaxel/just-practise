namespace JustPractise.Core.Exercises;

/// <summary>
/// Ein Ton, wie er im Notensystem steht: auf welcher Linie bzw. in welchem Zwischenraum und mit welchem Vorzeichen.
/// </summary>
/// <param name="Step">Stammton über alle Oktaven gezählt: 7 × Oktave + Stammton, C4 (eingestrichenes C) ist 28</param>
/// <param name="Alter">Vorzeichen: +1 = ♯, −1 = ♭, 0 = ohne</param>
public readonly record struct WrittenNote(int Step, int Alter)
{
    /// <summary>Die Tonhöhe der Stammtöne C D E F G A H als Tonklasse.</summary>
    private static readonly int[] NaturalPitch = [0, 2, 4, 5, 7, 9, 11];

    /// <summary>Stammton von 0 = C bis 6 = H.</summary>
    public int Letter => Mod(Step, 7);

    public int Octave => (Step - Letter) / 7;

    /// <summary>Die Tonhöhe als MIDI-Nummer, C4 = 60.</summary>
    public int Midi => (12 * (Octave + 1)) + NaturalPitch[Letter] + Alter;

    public SpelledNote Spelled => new(Letter, Alter);

    private static int Mod(int value, int modulus) => ((value % modulus) + modulus) % modulus;
}

/// <summary>Schreibt eine Tonleiter mit ihren Tönen aus, im Violinschlüssel.</summary>
public static class ScaleNotes
{
    /// <summary>Der Violinschlüssel ohne Hilfslinien: von D4 unter der untersten bis G5 über der obersten Linie.</summary>
    private const int LowestFree = 29;
    private const int HighestFree = 39;

    /// <summary>
    /// Die Töne auf und ab über eine oder zwei Oktaven, vom Grundton bis zum Grundton; der obere Grundton steht zweimal
    /// da, als Ende der ersten und Anfang der zweiten Hälfte. Die Oktave ist so gewählt, dass möglichst wenige
    /// Hilfslinien nötig sind; bei Gleichstand die tiefere.
    /// </summary>
    /// <param name="root">der Grundton, wie er geschrieben wird</param>
    public static IReadOnlyList<WrittenNote> UpAndDown(
        SpelledNote root,
        ScaleKind kind,
        int octaves,
        MelodicMinorDown melodicDown = MelodicMinorDown.Natural)
    {
        octaves = Math.Clamp(octaves, 1, 2);
        IReadOnlyList<WrittenNote>? best = null;
        var bestCost = int.MaxValue;
        for (var octave = 3; octave <= 5; octave++)
        {
            var notes = Build(root, kind, octaves, melodicDown, (7 * octave) + root.Letter);
            var cost = notes.Sum(note => LedgerLines(note.Step));
            if (cost < bestCost)
            {
                best = notes;
                bestCost = cost;
            }
        }

        return best!;
    }

    /// <summary>Wie viele Hilfslinien ein Ton im Violinschlüssel braucht.</summary>
    public static int LedgerLines(int step) =>
        step < LowestFree ? (LowestFree + 1 - step) / 2 : step > HighestFree ? (step - HighestFree + 1) / 2 : 0;

    private static List<WrittenNote> Build(SpelledNote root, ScaleKind kind, int octaves, MelodicMinorDown melodicDown, int rootStep)
    {
        var up = ScaleKinds.Degrees(kind, descending: false);
        var down = ScaleKinds.Degrees(kind, descending: true, melodicDown);
        var rootMidi = new WrittenNote(rootStep, root.Alter).Midi;
        var notes = new List<WrittenNote>();
        for (var octave = 0; octave < octaves; octave++)
        {
            notes.AddRange(up.Select(degree => Note(rootStep, rootMidi, degree, octave)));
        }

        // Der obere Grundton schließt die Phrase aufwärts und beginnt die abwärts: Er steht zweimal da.
        notes.Add(new WrittenNote(rootStep + (7 * octaves), root.Alter));
        notes.Add(new WrittenNote(rootStep + (7 * octaves), root.Alter));
        for (var octave = octaves - 1; octave >= 0; octave--)
        {
            notes.AddRange(down.Reverse().Select(degree => Note(rootStep, rootMidi, degree, octave)));
        }

        return notes;
    }

    private static WrittenNote Note(int rootStep, int rootMidi, (int Letters, int Semitones) degree, int octave)
    {
        var step = rootStep + degree.Letters + (7 * octave);
        var natural = new WrittenNote(step, 0).Midi;
        return new WrittenNote(step, rootMidi + degree.Semitones + (12 * octave) - natural);
    }
}
