using static JustPractise.App.Exercises.Staff;

namespace JustPractise.App.Keys;

/// <summary>Wo im Notensystem die Noten stehen: gleichmäßig verteilt hinter Schlüssel und Vorzeichnung.</summary>
/// <param name="Space">ein Zwischenraum in Pixeln; alle anderen Maße sind in Zwischenräumen</param>
/// <param name="Left">wo die erste Spalte beginnt</param>
/// <param name="Slot">die Breite einer Spalte</param>
public readonly record struct StaffColumns(double Space, double Left, double Slot)
{
    /// <summary>Platz für den Schlüssel, zwischen Vorzeichnung und erster Note und für eine Note samt Vorzeichen.</summary>
    public const double ClefWidth = 3.8;
    private const double HeaderGap = 1;
    private const double EndGap = 1;
    private const double NarrowestNote = 3.7;

    /// <summary>So breit ist eine Spalte bei acht Tönen mindestens, damit darunter auch „G♯dim“ Platz hat.</summary>
    private const double UsualNote = 4.3;

    private const double MinSpace = 6;
    private const double MaxSpace = 10;

    /// <summary>In jeder Tonart gleich groß, damit beim Wechseln nichts springt; nur mehr als acht Töne können enger stehen.</summary>
    public static StaffColumns Create(int fifths, int count, double width)
    {
        var left = Header(Math.Abs(fifths));
        var usual = Header(6) + (8 * UsualNote);
        var space = Math.Clamp(width / (Math.Max(usual, left + (count * NarrowestNote)) + EndGap), MinSpace, MaxSpace);
        return new StaffColumns(space, left, ((width / space) - left - EndGap) / count);
    }

    /// <summary>Der linke Rand des Notenkopfs; er steht so, dass links auch ein Doppel-Be Platz hat.</summary>
    public double HeadX(int index) => Left + (index * Slot) + ((Slot - NarrowestNote) / 2) + NarrowestNote - WholeWidth;

    private static double Header(int accidentals) => ClefWidth + (accidentals * SignatureAdvance) + HeaderGap;
}
