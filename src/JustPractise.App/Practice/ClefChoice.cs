using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.App.Exercises;
using JustPractise.App.Instruments;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;

namespace JustPractise.App.Practice;

/// <summary>
/// Der Schlüssel, in dem man Noten einträgt: einer für alle Übungen, gemerkt pro Instrument. Wer noch keinen gewählt
/// hat, bekommt den üblichen für sein Instrument. Zu wechseln im Notensystem und in den Einstellungen.
/// </summary>
public sealed class ClefChoice : ObservableObject
{
    private readonly ExerciseStore _store;
    private readonly InstrumentScope _scope;
    private readonly Translator _translator;

    public ClefChoice(ExerciseStore store, InstrumentScope scope, Translator translator)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(translator);
        _store = store;
        _scope = scope;
        _translator = translator;
        Options = new OptionList(Clefs.All.Select(clef => (int)clef), _ =>
        {
            _store.Update(all => all with { Clef = Clefs.Write(Value) });
            OnPropertyChanged(nameof(Value));
        });
        Load();
        Describe();
        store.Switched += (_, _) => Load();
        translator.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Translator.Language))
            {
                Describe();
            }
        };
    }

    public OptionList Options { get; }

    public Clef Value => (Clef)Options.Value;

    private void Load()
    {
        Options.Load((int)(Clefs.Read(_store.Value.Clef) ?? Clefs.For(_scope.Range, _scope.Template)));
        OnPropertyChanged(nameof(Value));
    }

    private void Describe() => Options.Describe(value => _translator.Get($"practice.clef.{Clefs.Write((Clef)value)}"));
}
