using System.Text;
using JustPractise.Core.Tuner;

namespace JustPractise.Core.Exercises;

/// <summary>
/// Ein Ton mit Stammton und Vorzeichen, so wie er in Noten steht: E♯ und F sind derselbe Ton, aber verschieden
/// geschrieben. Die Übungen brauchen das, damit Namen musikalisch richtig sind (D♯-Moll in einer Kreuz-Tonart).
/// </summary>
/// <param name="Letter">Stammton von 0 = C bis 6 = H (englisch B)</param>
/// <param name="Alter">Vorzeichen: +1 = ♯, −1 = ♭, 0 = ohne</param>
public readonly record struct SpelledNote(int Letter, int Alter)
{
    /// <summary>Die Tonhöhe der Stammtöne C D E F G A H als Tonklasse.</summary>
    private static readonly int[] NaturalPitch = [0, 2, 4, 5, 7, 9, 11];

    private static readonly string[] GermanLetters = ["C", "D", "E", "F", "G", "A", "H"];
    private static readonly string[] EnglishLetters = ["C", "D", "E", "F", "G", "A", "B"];

    /// <summary>Die Tonklasse, 0 = C bis 11 = H.</summary>
    public int Pitch => Mod(NaturalPitch[Mod(Letter, 7)] + Alter, 12);

    /// <summary>Schreibt <paramref name="pitch"/> mit dem Stammton <paramref name="letter"/>, z. B. Tonklasse 5 mit E als E♯.</summary>
    public static SpelledNote On(int letter, int pitch)
    {
        var natural = NaturalPitch[Mod(letter, 7)];
        var alter = Mod(pitch - natural + 6, 12) - 6;
        return new SpelledNote(Mod(letter, 7), alter);
    }

    /// <summary>
    /// Ein Grundton in Tonart-Schreibweise wie bei der Tonart der Woche: D♭, E♭, A♭ und B♭ mit ♭, die übrigen ohne
    /// Vorzeichen bzw. mit ♯; die Sechs als F♯ oder, mit <paramref name="flatSixth"/>, als G♭.
    /// </summary>
    public static SpelledNote Key(int pitch, bool flatSixth)
    {
        var p = Mod(pitch, 12);
        int[] letters = [0, 1, 1, 2, 2, 3, 3, 4, 5, 5, 6, 6];
        var letter = p == 6 && flatSixth ? 4 : letters[p];
        return On(letter, p);
    }

    /// <summary>
    /// Der Name in der Oberfläche, z. B. „F♯“ oder „E♭“. Deutsch heißt der Stammton H und H♭ heißt B, wie bei den
    /// übrigen Tonnamen der App (siehe <see cref="TunedNote.Name"/>).
    /// </summary>
    public string Name(NoteNaming naming)
    {
        if (naming == NoteNaming.German && Letter == 6 && Alter == -1)
        {
            return "B";
        }

        var text = new StringBuilder(naming == NoteNaming.German ? GermanLetters[Letter] : EnglishLetters[Letter]);
        text.Append(Alter > 0 ? '♯' : '♭', Math.Abs(Alter));
        return text.ToString();
    }

    private static int Mod(int value, int modulus) => ((value % modulus) + modulus) % modulus;
}
