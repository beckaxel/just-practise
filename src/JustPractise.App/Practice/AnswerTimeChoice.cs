using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.App.Localization;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Practice;

/// <summary>Ob in allen Übungen nach der Antwort von selbst die nächste Aufgabe kommt (AutoPlay), und nach welcher Zeit.</summary>
public sealed class AnswerTimeChoice : ObservableObject
{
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
            value => settings.Update(all => all.WithAnswerTime(TimeSpan.FromMilliseconds(value))));
        Times.Load(Milliseconds(settings.Value.EffectiveAnswerTime));
        Describe();
        translator.PropertyChanged += OnTranslatorChanged;
    }

    /// <summary>Nach der Antwort geht es von selbst weiter; sonst bleibt sie stehen, bis man „Weiter“ drückt.</summary>
    public bool IsAutoPlay
    {
        get => _settings.Value.EffectiveAutoPlay;
        set
        {
            if (value != IsAutoPlay)
            {
                _settings.Update(all => all.WithAutoPlay(value));
                OnPropertyChanged();
            }
        }
    }

    /// <summary>Die festen Werte zur Wahl, in Millisekunden.</summary>
    public OptionList Times { get; }

    private static int Milliseconds(TimeSpan time) => (int)time.TotalMilliseconds;

    private void Describe() => Times.Describe(value => $"{(value / 1000.0).ToString("0.#", _translator.Culture)} s");

    private void OnTranslatorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Translator.Language))
        {
            Describe();
        }
    }
}
