using JustPractise.Core.Tuner;

namespace JustPractise.Core.Instruments;

/// <summary>
/// Wie die Stimmung eines Instruments heißt: nach dem Ton, der bei einem notierten C klingt, mit ♭ geschrieben.
/// </summary>
public static class TuningName
{
    private const int SemitonesOfCFlat = 1;

    /// <summary>Alle zwölf Stimmungen als Halbtöne, die der notierte Ton über dem klingenden liegt, von C aufwärts bis C♭.</summary>
    public static IReadOnlyList<int> All { get; } = [0, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, SemitonesOfCFlat];

    /// <summary>
    /// Der Name, z. B. „E♭“. Einen Halbton unter C heißt es C♭ und nicht H, so wie bei den Spielmannsflöten.
    /// </summary>
    public static string Display(int transposeSemitones, NoteNaming naming) =>
        ((transposeSemitones % 12) + 12) % 12 == SemitonesOfCFlat
            ? "C♭"
            : new TunedNote(60 - transposeSemitones, 0).Name(naming, Accidentals.Flat);
}
