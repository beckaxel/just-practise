using System.ComponentModel;
using JustPractise.App.Localization;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Practice;

/// <summary>Wie lange in allen Übungen die Antwort stehen bleibt, bevor von selbst die nächste Aufgabe kommt.</summary>
public sealed class AnswerTimeChoice
{
    private readonly Translator _translator;

    public AnswerTimeChoice(DataFileKeeper<AppSettings> settings, Translator translator)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(translator);
        _translator = translator;
        Times = new OptionList(
            AppSettings.AnswerTimes.Select(Milliseconds),
            value => settings.Update(all => all.WithAnswerTime(TimeSpan.FromMilliseconds(value))));
        Times.Load(Milliseconds(settings.Value.EffectiveAnswerTime));
        Describe();
        translator.PropertyChanged += OnTranslatorChanged;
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
