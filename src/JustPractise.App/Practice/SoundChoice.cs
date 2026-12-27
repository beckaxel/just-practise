using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>
/// Was eine Übung vorspielt und ob es zu Beginn jeder Aufgabe von selbst klingt. Einstellungsseite und Übung
/// zeigen dieselbe Wahl.
/// </summary>
/// <param name="sounds">was die Übung vorspielen kann</param>
/// <param name="texts">wo die Namen dafür stehen, z. B. <c>practice.intervals.sound</c></param>
/// <param name="changed">Der Übende hat umgeschaltet; die Übung speichert es.</param>
public sealed partial class SoundChoice(IReadOnlyList<TaskSound> sounds, string texts, Action<TaskSound, bool> changed) : ObservableObject
{
    private OptionList? _modes;
    private bool _loading;

    /// <summary>Zum Beispiel Grundton, Zielton, beide nacheinander oder gleichzeitig.</summary>
    public OptionList Modes => _modes ??= new OptionList(sounds.Select(sound => (int)sound), _ => Report());

    public TaskSound Value => (TaskSound)Modes.Value;

    /// <summary>Es klingt zu Beginn jeder Aufgabe von selbst.</summary>
    [ObservableProperty]
    public partial bool IsAutomatic { get; set; }

    /// <summary>Zeigt, was gespeichert ist, ohne es als Änderung zu melden.</summary>
    public void Load(TaskSound sound, bool automatic)
    {
        _loading = true;
        Modes.Load((int)sound);
        IsAutomatic = automatic;
        _loading = false;
    }

    public void Describe(Translator translator)
    {
        ArgumentNullException.ThrowIfNull(translator);
        Modes.Describe(value => translator.Get($"{texts}.{TaskSounds.Write((TaskSound)value)}"));
    }

    partial void OnIsAutomaticChanged(bool value) => Report();

    private void Report()
    {
        if (!_loading)
        {
            changed(Value, IsAutomatic);
        }
    }
}
