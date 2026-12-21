using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>
/// Was unter der Aufgabe zum Antippen steht: Klaviatur, Tonnamen, Noten oder nichts. Drei Schalter, von denen höchstens
/// einer an ist; ausschalten heißt, es steht nichts da.
/// </summary>
/// <param name="changed">Der Übende hat umgeschaltet; die Übung speichert es.</param>
public sealed partial class InputChoice(Action<ScreenInput> changed) : ObservableObject
{
    private bool _applying;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsKeyboard), nameof(ShowsNoteNames), nameof(ShowsStaff))]
    public partial ScreenInput Value { get; set; }

    public bool ShowsKeyboard
    {
        get => Value == ScreenInput.Keyboard;
        set => Show(ScreenInput.Keyboard, value);
    }

    public bool ShowsNoteNames
    {
        get => Value == ScreenInput.NoteNames;
        set => Show(ScreenInput.NoteNames, value);
    }

    public bool ShowsStaff
    {
        get => Value == ScreenInput.Staff;
        set => Show(ScreenInput.Staff, value);
    }

    /// <summary>Zeigt, was gespeichert ist, ohne es als Änderung zu melden.</summary>
    public void Load(ScreenInput value)
    {
        _applying = true;
        Value = value;
        _applying = false;
    }

    partial void OnValueChanged(ScreenInput value)
    {
        if (!_applying)
        {
            changed(value);
        }
    }

    private void Show(ScreenInput input, bool shown)
    {
        if (shown)
        {
            Value = input;
        }
        else if (Value == input)
        {
            Value = ScreenInput.None;
        }
    }
}
