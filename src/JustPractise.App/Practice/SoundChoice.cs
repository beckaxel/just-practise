using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>
/// Was die Intervallübung vorspielt und ob es zu Beginn jeder Aufgabe von selbst klingt. Einstellungsseite und Übung
/// zeigen dieselbe Wahl.
/// </summary>
/// <param name="changed">Der Übende hat umgeschaltet; die Übung speichert es.</param>
public sealed partial class SoundChoice(Action<IntervalSound, bool> changed) : ObservableObject
{
    private OptionList? _modes;
    private bool _loading;

    /// <summary>Grundton, Zielton, beide nacheinander oder gleichzeitig.</summary>
    public OptionList Modes => _modes ??= new OptionList(Enum.GetValues<IntervalSound>().Select(sound => (int)sound), _ => Report());

    public IntervalSound Value => (IntervalSound)Modes.Value;

    /// <summary>Es klingt zu Beginn jeder Aufgabe von selbst.</summary>
    [ObservableProperty]
    public partial bool IsAutomatic { get; set; }

    /// <summary>Zeigt, was gespeichert ist, ohne es als Änderung zu melden.</summary>
    public void Load(IntervalSound sound, bool automatic)
    {
        _loading = true;
        Modes.Load((int)sound);
        IsAutomatic = automatic;
        _loading = false;
    }

    public void Describe(Translator translator)
    {
        ArgumentNullException.ThrowIfNull(translator);
        Modes.Describe(value => translator.Get($"practice.intervals.sound.{JsonNamingPolicy.CamelCase.ConvertName(((IntervalSound)value).ToString())}"));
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
