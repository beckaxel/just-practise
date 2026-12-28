using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Exercises;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>
/// Was die Übungen unter der Aufgabe zum Antippen anbieten, gemeinsam für Intervalle und Akkorde: Klaviertastatur,
/// Tonnamen und Notensystem. Jeder Tipp klingt wie eine Taste der Klaviertastatur und geht dann an die Übung; was
/// richtig und falsch war, zeigt die Übung über <see cref="Mark"/> und <see cref="Staff"/>.
/// </summary>
public sealed partial class AnswerPads : ObservableObject
{
    private readonly ExerciseSound _sound;
    private readonly Action<int> _keyed;

    /// <param name="clefs">der Schlüssel des Notensystems, für alle Übungen derselbe</param>
    /// <param name="keyed">eine Taste der Klaviertastatur: zählt nur die Tonhöhe, wie gespielt</param>
    /// <param name="named">ein Tonname: die Schreibweise zählt</param>
    /// <param name="written">eine Note im System: die Schreibweise zählt</param>
    /// <param name="keyOf">die Taste, wie die ein Tonname klingt, in Halbtönen über dem untersten C</param>
    public AnswerPads(
        InputChoice choice,
        ClefChoice clefs,
        ExerciseSound sound,
        ExerciseInput input,
        Action<int> keyed,
        Action<SpelledNote> named,
        Action<WrittenNote> written,
        Func<SpelledNote, int> keyOf)
    {
        ArgumentNullException.ThrowIfNull(choice);
        ArgumentNullException.ThrowIfNull(sound);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(keyed);
        ArgumentNullException.ThrowIfNull(named);
        ArgumentNullException.ThrowIfNull(written);
        ArgumentNullException.ThrowIfNull(keyOf);
        ArgumentNullException.ThrowIfNull(clefs);
        Choice = choice;
        Clefs = clefs;
        Input = input;
        _sound = sound;
        _keyed = keyed;
        Names = new NoteNamePad(note =>
        {
            sound.PlayKey(keyOf(note));
            named(note);
        });

        // Die Taste über dem untersten C der Klaviertastatur; das eingestrichene C (C4) ist dieses C.
        Staff = new StaffPad(note =>
        {
            sound.PlayKey(note.Midi - 60);
            written(note);
        }) { Clef = clefs.Value };
        clefs.PropertyChanged += (_, _) => Staff.Clef = clefs.Value;
    }

    /// <summary>Was zu sehen ist.</summary>
    public InputChoice Choice { get; }

    /// <summary>Der Schlüssel des Notensystems zum Wechseln.</summary>
    public ClefChoice Clefs { get; }

    /// <summary>Mikrofon und MIDI; von MIDI kommen die gehaltenen Tasten der Klaviertastatur.</summary>
    public ExerciseInput Input { get; }

    public NoteNamePad Names { get; }

    public StaffPad Staff { get; }

    /// <summary>Die richtigen Tasten als Tonklassen; <c>null</c>, solange keine zu zeigen ist.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<int>? CorrectKeys { get; private set; }

    /// <summary>Die falsch gespielte Taste als Tonklasse; sonst −1.</summary>
    [ObservableProperty]
    public partial int WrongKey { get; private set; } = -1;

    /// <summary>Nur diese Taste leuchtet als Antwort (<see cref="PianoKeyboard.AnswerKey"/>); <c>null</c>: in jeder Oktave.</summary>
    [ObservableProperty]
    public partial int? AnswerKey { get; private set; }

    /// <summary>Eine Taste der Klaviertastatur, in Halbtönen über ihrem untersten C.</summary>
    [RelayCommand]
    private void PlayKey(int key)
    {
        _sound.PlayKey(key);
        _keyed(key);
    }

    /// <summary>Eine neue Aufgabe: Nichts leuchtet, das Notensystem ist leer.</summary>
    public void Clear()
    {
        Mark([], [], null, null);
        Staff.Clear();
    }

    /// <summary>
    /// Zeigt auf Klaviertastatur und Tonnamen, was richtig ist und was falsch war; das Notensystem zeigt die Übung
    /// selbst.
    /// </summary>
    /// <param name="correctNames">die richtigen Tonnamen, wie sie auf den Knöpfen heißen</param>
    /// <param name="answerKey">die Taste der Antwort, wenn nur sie leuchten soll und nicht jede Oktave</param>
    public void Mark(IReadOnlyList<int> correctKeys, IReadOnlyList<SpelledNote> correctNames, int? wrongKey, SpelledNote? wrongName, int? answerKey = null)
    {
        ArgumentNullException.ThrowIfNull(correctKeys);
        ArgumentNullException.ThrowIfNull(correctNames);
        CorrectKeys = correctKeys.Count == 0 ? null : correctKeys;
        WrongKey = wrongKey ?? -1;
        AnswerKey = answerKey;
        Names.Mark(correctNames, wrongName);
    }
}
