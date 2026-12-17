using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Localization;
using JustPractise.App.Tuner;
using JustPractise.Core.Instruments;
using JustPractise.Core.Tuner;

namespace JustPractise.App.Instruments;

/// <summary>Ein eigenes Instrument in der Auswahl; Name, Stimmung und Tonumfang lassen sich ändern und gelten sofort.</summary>
public sealed partial class InstrumentItem : ObservableObject
{
    private readonly Translator _translator;
    private readonly Action<InstrumentItem> _changed;

    /// <param name="changed">wird nach jeder Änderung am Instrument aufgerufen</param>
    public InstrumentItem(Instrument instrument, Translator translator, Action<InstrumentItem> changed)
    {
        Value = instrument;
        _translator = translator;
        _changed = changed;
        IsPitched = InstrumentTemplate.All.FirstOrDefault(template => template.Id == instrument.Template)?.IsPitched ?? true;
        Tunings = [.. TuningName.All.Select(semitones => new TranspositionChoice(semitones))];
        Relabel();
    }

    public Instrument Value { get; private set; }

    /// <summary>Der eigene Name, sonst der der Vorlage.</summary>
    [ObservableProperty]
    public partial string Label { get; private set; } = "";

    /// <summary>Die Stimmung, z. B. „in E♭“.</summary>
    [ObservableProperty]
    public partial string TuningText { get; private set; } = "";

    [ObservableProperty]
    public partial string LowestText { get; private set; } = "";

    [ObservableProperty]
    public partial string HighestText { get; private set; } = "";

    /// <summary>Wird gerade geübt.</summary>
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public IReadOnlyList<TranspositionChoice> Tunings { get; }

    /// <summary>Spielt Tonhöhen; sonst gibt es weder Stimmung noch Tonumfang einzustellen.</summary>
    public bool IsPitched { get; }

    /// <summary>Der Name im Textfeld; leer gilt wieder der Name der Vorlage, der dann blass im Feld steht.</summary>
    public string Name
    {
        get => Value.Name ?? "";
        set => Change(Value.WithName(value));
    }

    /// <summary>So heißt es ohne eigenen Namen.</summary>
    public string DefaultName => Value.Template is { } template
        ? _translator.Get($"instruments.names.{template}")
        : _translator.Get("instruments.ownName");

    /// <summary>Schreibt alle Texte neu, z. B. in einer anderen Sprache.</summary>
    public void Relabel()
    {
        foreach (var tuning in Tunings)
        {
            tuning.Label = TuningName.Display(tuning.Semitones, _translator.NoteNaming);
            tuning.IsSelected = tuning.Semitones == Value.EffectiveTransposeSemitones;
        }

        Label = Value.Name ?? DefaultName;
        TuningText = IsPitched ? Tuning(Value.EffectiveTransposeSemitones, _translator) : "";
        LowestText = NoteText(Value.EffectiveLowest);
        HighestText = NoteText(Value.EffectiveHighest);
        OnPropertyChanged(nameof(DefaultName));
    }

    /// <summary>Die Stimmung als Text, z. B. „in E♭“; sie heißt nach dem Ton, der bei einem notierten C klingt.</summary>
    public static string Tuning(int semitones, Translator translator) => translator.Format(
        "tuner.inKey", new Dictionary<string, object?> { ["key"] = TuningName.Display(semitones, translator.NoteNaming) });

    [RelayCommand]
    private void UseTuning(TranspositionChoice choice) => Change(Value.WithTransposeSemitones(choice.Semitones));

    [RelayCommand]
    private void LowestDown() => Change(Value.WithLowest(Value.EffectiveLowest - 1));

    [RelayCommand]
    private void LowestUp() => Change(Value.WithLowest(Value.EffectiveLowest + 1));

    [RelayCommand]
    private void HighestDown() => Change(Value.WithHighest(Value.EffectiveHighest - 1));

    [RelayCommand]
    private void HighestUp() => Change(Value.WithHighest(Value.EffectiveHighest + 1));

    /// <summary>Merkt sich, ob das Stimmgerät bei diesem Instrument den klingenden Ton zeigt.</summary>
    public void RememberTunerShowsSounding(bool value) => Change(Value.WithTunerShowsSounding(value));

    private string NoteText(int midi)
    {
        var note = new TunedNote(midi, 0);
        return note.Name(_translator.NoteNaming, Accidentals.Flat) + note.Octave.ToString(_translator.Culture);
    }

    private void Change(Instrument value)
    {
        if (value == Value)
        {
            return;
        }

        Value = value;
        Relabel();
        _changed(this);
    }
}
