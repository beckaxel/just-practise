using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.App.Localization;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Practice;

/// <summary>
/// Ob in allen Übungen nach der Antwort von selbst die nächste Aufgabe kommt („Automatisch weiter“), und nach welcher Zeit. Das
/// Einstellungsfenster zeigt beides getrennt, die Übung als ein Dropdown (<see cref="Options"/>).
/// </summary>
public sealed class AnswerTimeChoice : ObservableObject
{
    /// <summary>„Aus“ in <see cref="Options"/>.</summary>
    public const int Off = 0;

    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly Translator _translator;

    public AnswerTimeChoice(DataFileKeeper<AppSettings> settings, Translator translator)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(translator);
        _settings = settings;
        _translator = translator;
        Times = new OptionList(
            AppSettings.AnswerTimes.Select(Milliseconds),
            value => Change(all => all.WithAnswerTime(TimeSpan.FromMilliseconds(value))));
        Options = new OptionList(
            [Off, .. AppSettings.AnswerTimes.Select(Milliseconds)],
            value => Change(all => value == Off ? all.WithAutoAdvance(false) : all.WithAutoAdvance(true).WithAnswerTime(TimeSpan.FromMilliseconds(value))));
        Load();
        Describe();
        translator.PropertyChanged += OnTranslatorChanged;
    }

    /// <summary>Nach der Antwort geht es von selbst weiter; sonst bleibt sie stehen, bis man „Weiter“ drückt.</summary>
    public bool IsAutoAdvance
    {
        get => _settings.Value.EffectiveAutoAdvance;
        set
        {
            if (value != IsAutoAdvance)
            {
                Change(all => all.WithAutoAdvance(value));
            }
        }
    }

    /// <summary>Die Zeit von der Antwort bis zur nächsten Aufgabe.</summary>
    public TimeSpan Time => _settings.Value.EffectiveAnswerTime;

    /// <summary>Die festen Werte zur Wahl, in Millisekunden.</summary>
    public OptionList Times { get; }

    /// <summary>Dieselben Werte, davor <see cref="Off"/>.</summary>
    public OptionList Options { get; }

    /// <summary>Der Übende hat etwas geändert.</summary>
    public event EventHandler? Changed;

    private void Change(Func<AppSettings, AppSettings> change)
    {
        _settings.Update(change);
        Load();
        OnPropertyChanged(nameof(IsAutoAdvance));
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Load()
    {
        Times.Load(Milliseconds(Time));
        Options.Load(IsAutoAdvance ? Milliseconds(Time) : Off);
    }

    private static int Milliseconds(TimeSpan time) => (int)time.TotalMilliseconds;

    private void Describe()
    {
        Times.Describe(Name);
        Options.Describe(value => value == Off ? _translator.Get("practice.autoAdvanceOff") : Name(value));
    }

    private string Name(int value) => $"{(value / 1000.0).ToString("0.#", _translator.Culture)} s";

    private void OnTranslatorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Translator.Language))
        {
            Describe();
        }
    }
}
