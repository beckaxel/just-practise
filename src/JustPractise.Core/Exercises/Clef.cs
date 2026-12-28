using System.Text.Json;
using JustPractise.Core.Instruments;

namespace JustPractise.Core.Exercises;

/// <summary>Der Schlüssel des Notensystems, in das man Antworten einträgt.</summary>
public enum Clef
{
    Treble,
    Bass,
    Alto,
    Tenor,
}

/// <summary>Wo die Töne in einem Schlüssel stehen, sein Name in der Datei und welcher zu einem Tonumfang passt.</summary>
public static class Clefs
{
    /// <summary>Höher spielt keines der Instrumente, die im Bassschlüssel lesen; Tasteninstrumente reichen weiter hinauf.</summary>
    private const int HighestForBass = 84;

    public static IReadOnlyList<Clef> All { get; } = Enum.GetValues<Clef>();

    /// <summary>
    /// Die Stufe (<see cref="WrittenNote.Step"/>) auf der Mittellinie. Die Übungen rechnen in jedem Schlüssel in
    /// derselben Lage wie die Klaviertastatur: Das C3 im Bass- und im Tenorschlüssel zählt wie das C4 im Violin- und im
    /// Altschlüssel, auf der Mittellinie steht dort also D4 statt D3 und A4 statt A3. So klingt eine Note immer etwa so
    /// hoch wie das Vorgespielte.
    /// </summary>
    public static int MiddleStep(Clef clef) => clef switch
    {
        Clef.Bass => 29,
        Clef.Alto => 28,
        Clef.Tenor => 33,
        _ => 34,
    };

    /// <summary>
    /// Der übliche Schlüssel für ein Instrument: der Altschlüssel für Bratsche und Tenorgambe, sonst nach dem Tonumfang;
    /// ohne Instrument der Violinschlüssel.
    /// </summary>
    /// <param name="template">die Kennung der <see cref="InstrumentTemplate">Vorlage</see></param>
    public static Clef For(NoteRange? range, string? template = null) =>
        template is "viola" or "tenorViol" ? Clef.Alto
        : range is { } notes && notes.Lowest + notes.Highest <= 2 * 60 && notes.Highest <= HighestForBass ? Clef.Bass : Clef.Treble;

    /// <summary>Liest den Namen aus der Datei; unbekannte (z. B. aus einer neueren Version) ergeben <c>null</c>.</summary>
    public static Clef? Read(string? name) => Enum.TryParse<Clef>(name, ignoreCase: true, out var clef) && Enum.IsDefined(clef) ? clef : null;

    public static string Write(Clef clef) => JsonNamingPolicy.CamelCase.ConvertName(clef.ToString());
}
