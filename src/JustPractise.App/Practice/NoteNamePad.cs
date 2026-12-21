using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.Core.Exercises;
using JustPractise.Core.Tuner;

namespace JustPractise.App.Practice;

/// <summary>Ein Knopf der <see cref="NoteNamePad"/>: ein geschriebener Ton und, nach einer Antwort, ob er richtig war.</summary>
public sealed partial class NoteNameKey(SpelledNote note, IRelayCommand<SpelledNote> tap) : ObservableObject
{
    public SpelledNote Note { get; } = note;

    public IRelayCommand<SpelledNote> TapCommand { get; } = tap;

    [ObservableProperty]
    public partial string Label { get; set; } = "";

    [ObservableProperty]
    public partial bool IsCorrect { get; set; }

    [ObservableProperty]
    public partial bool IsWrong { get; set; }
}

/// <summary>
/// Die Tonnamen zum Antippen: in der Mitte die Stammtöne C bis H, darüber mit ♯, darunter mit ♭, je sieben. Ein Tipp
/// gibt den geschriebenen Ton an die Übung.
/// </summary>
public sealed class NoteNamePad
{
    public NoteNamePad(Action<SpelledNote> tapped)
    {
        ArgumentNullException.ThrowIfNull(tapped);
        var tap = new RelayCommand<SpelledNote>(tapped);
        Sharps = Row(1);
        Naturals = Row(0);
        Flats = Row(-1);
        All = [.. Sharps, .. Naturals, .. Flats];

        IReadOnlyList<NoteNameKey> Row(int alter) => [.. Enumerable.Range(0, 7).Select(letter => new NoteNameKey(new SpelledNote(letter, alter), tap))];
    }

    public IReadOnlyList<NoteNameKey> Sharps { get; }

    public IReadOnlyList<NoteNameKey> Naturals { get; }

    public IReadOnlyList<NoteNameKey> Flats { get; }

    public IReadOnlyList<NoteNameKey> All { get; }

    /// <summary>Beschriftet die Knöpfe in der Sprache der Tonnamen; deutsch heißt H♭ wie überall B.</summary>
    public void Label(NoteNaming naming)
    {
        foreach (var key in All)
        {
            key.Label = key.Note.Name(naming);
        }
    }

    /// <summary>Die richtigen Knöpfe grün, ein falsch getippter bernsteinfarben.</summary>
    public void Mark(IReadOnlyCollection<SpelledNote> correct, SpelledNote? wrong)
    {
        ArgumentNullException.ThrowIfNull(correct);
        foreach (var key in All)
        {
            key.IsCorrect = correct.Contains(key.Note);
            key.IsWrong = key.Note == wrong;
        }
    }
}
