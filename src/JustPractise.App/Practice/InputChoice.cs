using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>
/// Womit man antwortet: Mikrofon, Klaviatur, Tonnamen oder Noten, immer genau eines. MIDI hört unabhängig davon mit.
/// </summary>
public sealed class InputChoice : ObservableObject
{
    private readonly Action<ScreenInput> _changed;

    /// <param name="changed">Der Übende hat umgeschaltet; die Übung speichert es.</param>
    public InputChoice(Action<ScreenInput> changed)
    {
        ArgumentNullException.ThrowIfNull(changed);
        _changed = changed;
        Options = new OptionList(
            [(int)ScreenInput.Microphone, (int)ScreenInput.Keyboard, (int)ScreenInput.NoteNames, (int)ScreenInput.Staff],
            _ =>
            {
                Notify();
                _changed(Value);
            },
            value => (ScreenInput)value switch
            {
                ScreenInput.Microphone => "MicrophoneIcon",
                ScreenInput.NoteNames => "NoteNamesIcon",
                ScreenInput.Staff => "NotesIcon",
                _ => "PianoIcon",
            });
    }

    public OptionList Options { get; }

    public ScreenInput Value => (ScreenInput)Options.Value;

    public bool UsesMicrophone => Value == ScreenInput.Microphone;

    public bool ShowsKeyboard => Value == ScreenInput.Keyboard;

    public bool ShowsNoteNames => Value == ScreenInput.NoteNames;

    public bool ShowsStaff => Value == ScreenInput.Staff;

    public void Choose(ScreenInput input) => Options.Choose((int)input);

    /// <summary>
    /// Zeigt, was gespeichert ist, ohne es als Änderung zu melden. Wer noch nichts gewählt hat, bekommt die Klaviatur:
    /// Das Mikrofon geht nur an, wenn man es selbst gewählt hat.
    /// </summary>
    public void Load(ScreenInput value)
    {
        Options.Load((int)(value == ScreenInput.None ? ScreenInput.Keyboard : value));
        Notify();
    }

    public void Describe(Translator translator)
    {
        ArgumentNullException.ThrowIfNull(translator);
        Options.Describe(value => translator.Get($"practice.input.{JsonNamingPolicy.CamelCase.ConvertName(((ScreenInput)value).ToString())}"));
    }

    /// <summary>Was bei dieser Eingabe zu tun ist: spielen, wählen oder zeichnen.</summary>
    /// <param name="exercise">der Abschnitt der Übung in den Übersetzungen, z. B. <c>intervals</c></param>
    public string Prompt(string exercise, Translator translator)
    {
        ArgumentNullException.ThrowIfNull(translator);
        return translator.Get(Value switch
        {
            ScreenInput.NoteNames => $"practice.{exercise}.choose",
            ScreenInput.Staff => $"practice.{exercise}.draw",
            _ => $"exercises.{exercise}.play",
        });
    }

    private void Notify()
    {
        OnPropertyChanged(nameof(Value));
        OnPropertyChanged(nameof(UsesMicrophone));
        OnPropertyChanged(nameof(ShowsKeyboard));
        OnPropertyChanged(nameof(ShowsNoteNames));
        OnPropertyChanged(nameof(ShowsStaff));
    }
}
