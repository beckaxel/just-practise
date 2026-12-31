using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Instruments;
using JustPractise.App.Localization;
using JustPractise.App.Practice;
using JustPractise.Audio;
using JustPractise.Core.Exercises;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Keys;

/// <summary>
/// Der Tonleitertrainer im Quintenzirkel: In seinem Tab steht die gewählte Tonleiter auf und ab in Noten da, auf Wunsch
/// in Terzen oder, schrittweise, über zwei Oktaven und in einem Rhythmus. Läuft das Metronom, zeigt er, welche Note dran ist, und beginnt
/// am Ende von vorn. Er stellt keine Aufgaben und prüft nichts.
/// </summary>
/// <remarks>Aufrufe kommen vom UI-Thread. Was sich außen ändert (Tonart, Sprache, Schlüssel), meldet der Zirkel über <see cref="Show"/>.</remarks>
public sealed partial class ScaleTrainer : ObservableObject
{
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly Translator _translator;
    private readonly RootGeneratorViewModel _rootGenerator;
    private readonly ClefChoice _clef;
    private readonly InstrumentScope _scope;
    private readonly IMetronome _metronome;
    private readonly TimeProvider _time;
    private readonly Random _random;
    private readonly ScoreFollower _follower = new();
    private ScaleTask _scale;
    private ScaleExercise? _exercise;

    /// <param name="rootGenerator">sagt hier nur, ob es F♯ oder G♭ heißt</param>
    public ScaleTrainer(
        DataFileKeeper<AppSettings> settings,
        Translator translator,
        RootGeneratorViewModel rootGenerator,
        ClefChoice clef,
        InstrumentScope scope,
        IMetronome metronome,
        TimeProvider time,
        Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
        _translator = translator;
        _rootGenerator = rootGenerator;
        _clef = clef;
        _scope = scope;
        _metronome = metronome;
        _time = time;
        _random = random ?? Random.Shared;
        Motions = new OptionList(
            new[] { ScaleMotions.Stepwise.Reverse(), ScaleMotions.Intervals, ScaleMotions.Chords }.SelectMany(group => group).Select(motion => (int)motion),
            value => Change(scales => scales.WithMotion((ScaleMotion)value)));
        Octaves = new OptionList([1, 2], value => Change(scales => scales.WithOctaves(value)));
        Levels = new OptionList(
            Enumerable.Range(ScaleRhythm.MinLevel, ScaleRhythm.MaxLevel), value => Change(scales => scales.WithLevel(value)));
        MelodicMinorDowns = new OptionList(
            Enum.GetValues<MelodicMinorDown>().Select(value => (int)value), value => Change(scales => scales.WithMelodicMinorDown((MelodicMinorDown)value)));
    }

    public OptionList Motions { get; }

    /// <summary>Eine oder zwei Oktaven; was so nicht in den Tonumfang des Instruments passt, kommt über eine.</summary>
    public OptionList Octaves { get; }

    /// <summary>Der Rhythmus in Stufen; die erste ist ohne.</summary>
    public OptionList Levels { get; }

    public OptionList MelodicMinorDowns { get; }

    /// <summary>Nur bei Moll melodisch steht zur Wahl, wie es abwärts geht.</summary>
    [ObservableProperty]
    public partial bool ShowsMelodicMinorDown { get; private set; }

    /// <summary>Schrittweise: Nur dann stehen Umfang und Rhythmus zur Wahl.</summary>
    [ObservableProperty]
    public partial bool IsStepwise { get; private set; }

    /// <summary>Es gibt einen Rhythmus, also auch einen neuen.</summary>
    [ObservableProperty]
    public partial bool HasRhythm { get; private set; }

    /// <summary>Die Noten nehmen die ganze Karte ein, der Zirkel ist solange nicht zu sehen; beim nächsten Start ist er wieder da.</summary>
    [ObservableProperty]
    public partial bool IsEnlarged { get; private set; }

    [ObservableProperty]
    public partial ScaleScore? Score { get; private set; }

    [ObservableProperty]
    public partial Clef Clef { get; private set; }

    /// <summary>Welche Achtel der Noten gerade dran ist; <c>null</c>, wenn das Metronom steht oder ein Schlag ausfällt.</summary>
    [ObservableProperty]
    public partial int? Position { get; private set; }

    /// <summary>
    /// Was gilt: Zwei Oktaven und Rhythmus nur schrittweise, sonst würde es zu schwer, um dabei voranzukommen. Gemerkt
    /// bleibt beides für die Rückkehr zu „Schrittweise“.
    /// </summary>
    private ScaleExerciseSettings Current
    {
        get
        {
            var saved = _settings.Value.CircleOfFifths.EffectiveScales;
            return saved.EffectiveMotion == ScaleMotion.Steps ? saved : saved.WithOctaves(1).WithLevel(ScaleRhythm.MinLevel);
        }
    }

    /// <summary>Zeigt diese Tonleiter; ist es noch dieselbe, bleibt ihr Rhythmus.</summary>
    public void Show(ScaleTask scale)
    {
        var same = scale == _scale;
        _scale = scale;
        Describe();
        Write(keepRhythm: same);
    }

    /// <summary>Dieselbe Tonleiter in einem neuen Rhythmus.</summary>
    [RelayCommand]
    private void NewRhythm() => Write(keepRhythm: false);

    [RelayCommand]
    private void ToggleEnlarged() => IsEnlarged = !IsEnlarged;

    /// <summary>Folgt dem Metronom; nur aufrufen, solange die Noten zu sehen sind.</summary>
    public void Tick()
    {
        if (!_metronome.IsRunning)
        {
            _follower.Stop();
            Position = null;
        }
        else if (Score is { } score && _metronome.LastBeat is { } last)
        {
            var position = _follower.Observe(last.Frame, last.IndexInBar, _metronome.Meter.Beats, _metronome.Bpm, _time.GetElapsedTime(0));

            // Wie die Schlaganzeige: Bei einem ausgefallenen Schlag hält man den Takt selbst.
            Position = last.Skipped ? null : position % (score.Bars.Count * ScaleRhythm.Bar);
        }
    }

    private void Change(Func<ScaleExerciseSettings, ScaleExerciseSettings> change)
    {
        _settings.Update(settings => settings with { CircleOfFifths = settings.CircleOfFifths.WithScales(change(settings.CircleOfFifths.EffectiveScales)) });
        Describe();
        Write(keepRhythm: false);
    }

    private void Write(bool keepRhythm)
    {
        var transposition = _settings.Value.Tuner.EffectiveTransposeSemitones;
        var before = _exercise;
        _exercise = keepRhythm && _exercise is { } exercise
            ? exercise.Rewrite(Current, transposition, _rootGenerator.FlatSixth, _random, _scope.Range, _clef.Value)
            : ScaleExercise.ForTask(_scale, Current, transposition, _rootGenerator.FlatSixth, _random, _scope.Range, _clef.Value);
        if (before is null || _exercise.Rhythm != before.Rhythm || !keepRhythm)
        {
            // Andere Noten beginnen mit der nächsten Eins von vorn.
            _follower.Restart();
            Position = null;
        }

        Clef = _clef.Value;
        Score = _exercise.Score;
    }

    private void Describe()
    {
        var current = Current;
        Motions.Load((int)current.EffectiveMotion);
        Octaves.Load(current.EffectiveOctaves);
        Levels.Load(current.EffectiveLevel);
        MelodicMinorDowns.Load((int)current.EffectiveMelodicMinorDown);
        Motions.Describe(value => _translator.Get($"practice.scales.motion.{JsonNamingPolicy.CamelCase.ConvertName(((ScaleMotion)value).ToString())}"));
        Octaves.Describe(value => _translator.Get(value == 1 ? "circle.trainer.oneOctave" : "circle.trainer.twoOctaves"));
        Levels.Describe(value => _translator.Get(value == ScaleRhythm.MinLevel ? "circle.trainer.noRhythm" : $"practice.scales.level.{value}"));
        MelodicMinorDowns.Describe(value => _translator.Get((MelodicMinorDown)value == MelodicMinorDown.Natural ? "exercises.melodicNatural" : "exercises.melodicAsUp"));

        // Zwei Oktaven gibt es nur, wenn das Instrument sie hergibt; gemerkt bleibt der Wunsch.
        var fits = ScaleExercise.FitsTwoOctaves(_scale, current, _rootGenerator.FlatSixth, _scope.Range);
        Octaves.Options[1].IsEnabled = fits;
        if (!fits)
        {
            Octaves.Load(1);
        }

        ShowsMelodicMinorDown = _scale.Kind == ScaleKind.MelodicMinor;
        IsStepwise = current.EffectiveMotion == ScaleMotion.Steps;
        HasRhythm = current.EffectiveLevel > ScaleRhythm.MinLevel;
    }
}
