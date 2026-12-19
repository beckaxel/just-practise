using JustPractise.App.Instruments;
using System.Globalization;
using JustPractise.App.Exercises;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.App.Tests.Tuner;
using JustPractise.App.Tuner;
using JustPractise.Audio.Tuner;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Exercises;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Tests.Exercises;

public sealed class IntervalExerciseViewModelTests : IAsyncDisposable
{
    private readonly InstrumentScope _scope = new();
    private readonly TemporaryDirectory _directory = new();
    private readonly ToneInput _input = new();
    private readonly SteppedTime _time = new();
    private readonly FakeTones _tones = new();
    private readonly FakeMidi _midi = new();
    private readonly PitchTracker _tracker;
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly Translator _translator = new(TranslationCatalog.Load(null), "de", CultureInfo.GetCultureInfo("de-DE"));

    public IntervalExerciseViewModelTests()
    {
        _tracker = new PitchTracker(_input, _time);
        _settings = new DataFileKeeper<AppSettings>(new DataFileStore<AppSettings>(_directory.File("settings.json"), AppDataFiles.Settings));
        _memory = new DataFileKeeper<DeviceMemory>(new DataFileStore<DeviceMemory>(_directory.File("device.json"), AppDataFiles.Device));
    }

    public async ValueTask DisposeAsync()
    {
        await _settings.FlushAsync();
        await _memory.FlushAsync();
        _directory.Dispose();
    }

    /// <summary>Die Übung mit festem Grundton C und nur der kleinen Septime: Die Aufgabe ist immer „♭7 von C“.</summary>
    private IntervalExerciseViewModel Create(IntervalKind only = IntervalKind.FlatSeventh, int root = 0)
    {
        _settings.Update(settings => settings with
        {
            Exercises = settings.Exercises with
            {
                Intervals = IntervalExerciseSettings.Default.WithRoots(roots => roots.WithFixedRoot(root, false)).WithIntervals([only]),
            },
        });
        return Open();
    }

    private IntervalExerciseViewModel Open()
    {
        var store = new ExerciseStore(_settings, _scope);
        var sound = new ExerciseSound(_settings, store, _memory, _translator, _tones, _midi, _time);
        var input = new ExerciseInput(_settings, store, _memory, _translator, _tracker, _midi, sound);
        return new IntervalExerciseViewModel(
            store, _translator, new RootGeneratorViewModel(_settings, _translator, new Random(1)), sound, input, new Random(2))
        {
            IsShown = true,
        };
    }

    /// <summary>Misst einmal den Ton am Eingang und gibt das Ergebnis an die Übung.</summary>
    private void Hear(IntervalExerciseViewModel exercise, double frequency, int times = StableNote.DefaultRequired)
    {
        _input.Frequency = frequency;
        for (var i = 0; i < times; i++)
        {
            _input.Fill();
            _tracker.Measure();
            exercise.Tick();
        }
    }

    [Fact]
    public void AsksForAnIntervalAboveTheRoot()
    {
        var exercise = Create();

        Assert.Equal("♭7 von C", exercise.TaskText);
        Assert.Equal("kleine Septime", exercise.IntervalName);
        Assert.True(exercise.IsWaiting);
        Assert.False(exercise.Options.ShowsKeyboard);
    }

    [Fact]
    public void ShowsTheTargetWhenTheRightKeyIsTapped()
    {
        var exercise = Create();

        exercise.PlayKeyCommand.Execute(10);

        Assert.True(exercise.IsCorrect);
        Assert.Equal("Richtig: B", exercise.ResultText); // deutsch heißt B♭ einfach B
        Assert.Equal(10, exercise.CorrectKey);
        Assert.Equal(-1, exercise.WrongKey);
    }

    [Fact]
    public void ShowsTheRightAnswerAfterAWrongOneAndCountsOnlyTheFirst()
    {
        var exercise = Create();

        exercise.PlayKeyCommand.Execute(9);
        exercise.PlayKeyCommand.Execute(10);

        Assert.True(exercise.IsWrong);
        Assert.Equal("Gespielt A · richtig ist B", exercise.ResultText);
        Assert.Equal(10, exercise.CorrectKey);
        Assert.Equal(9, exercise.WrongKey);
    }

    [Fact]
    public void IgnoresTheRoot()
    {
        var exercise = Create();

        exercise.PlayKeyCommand.Execute(0);

        Assert.True(exercise.IsWaiting);
    }

    [Fact]
    public void WaitsForNextBeforeTheNextTask()
    {
        var exercise = Create(IntervalKind.Third);
        exercise.PlayKeyCommand.Execute(4);
        Assert.True(exercise.IsCorrect);

        exercise.NextCommand.Execute(null);

        Assert.True(exercise.IsWaiting);
        Assert.Equal(-1, exercise.CorrectKey);
        Assert.Equal("", exercise.ResultText);
    }

    [Fact]
    public void HearsTheAnswerThroughTheMicrophone()
    {
        var exercise = Create();
        exercise.Input.ToggleListeningCommand.Execute(null);
        Assert.True(exercise.Input.IsListening);
        Assert.True(_input.IsOpen);

        Hear(exercise, 466.1638); // B♭4

        Assert.True(exercise.IsCorrect);
        Assert.Equal("A♯", exercise.Input.HeardText); // was das Mikrofon hört, mit Kreuz wie beim Stimmgerät

        exercise.Input.ToggleListeningCommand.Execute(null);
        Assert.False(_input.IsOpen);
    }

    [Fact]
    public void CountsANoteOnlyWhenItIsSteady()
    {
        var exercise = Create();
        exercise.Input.ToggleListeningCommand.Execute(null);

        Hear(exercise, 440, times: StableNote.DefaultRequired - 1);

        Assert.True(exercise.IsWaiting);
    }

    [Fact]
    public void DoesNotCountANoteThatStillSoundsFromTheLastTask()
    {
        var exercise = Create(IntervalKind.Third);
        exercise.Input.ToggleListeningCommand.Execute(null);
        Hear(exercise, 329.6276); // E: richtig
        Assert.True(exercise.IsCorrect);

        exercise.NextCommand.Execute(null);
        Hear(exercise, 329.6276, times: 5);

        Assert.True(exercise.IsWaiting);
    }

    [Fact]
    public void HearsTheWrittenNoteOfAnAltoSaxophone()
    {
        _settings.Update(settings => settings with { Tuner = settings.Tuner.WithTransposeSemitones(9) });
        var exercise = Create(IntervalKind.Sixth); // 6 von C ist A
        exercise.Input.ToggleListeningCommand.Execute(null);

        Hear(exercise, 261.6256); // klingendes C ist für das Altsax ein A

        Assert.True(exercise.IsCorrect);
        Assert.Equal("in E♭", exercise.TranspositionText);
    }

    [Fact]
    public void SharesTheMicrophoneWithTheTuner()
    {
        var tuner = new TunerViewModel(_tracker, _settings, _memory, _translator, _time);
        var exercise = Create();
        tuner.ToggleCommand.Execute(null);
        exercise.Input.ToggleListeningCommand.Execute(null);

        exercise.Input.StopListening();
        Assert.True(_input.IsOpen); // das Stimmgerät misst weiter

        tuner.ToggleCommand.Execute(null);
        Assert.False(_input.IsOpen);
    }

    [Fact]
    public void UnmutingInTheExerciseResumesTheTunerToo()
    {
        var tuner = new TunerViewModel(_tracker, _settings, _memory, _translator, _time);
        var exercise = Create();
        tuner.ToggleCommand.Execute(null);
        exercise.Input.ToggleListeningCommand.Execute(null);

        _ = _tracker.SetMuted(true);
        exercise.Tick();
        tuner.Tick();
        Assert.Equal((true, false, false), (exercise.Input.IsMuted, exercise.Input.IsHearing, tuner.IsHearing));
        Assert.False(_input.IsOpen);

        exercise.Input.ToggleListeningCommand.Execute(null);
        tuner.Tick();
        Assert.True(exercise.Input.IsHearing);
        Assert.True(tuner.IsHearing);
        Assert.True(_input.IsOpen);
    }

    [Fact]
    public void ReportsAMissingMicrophone()
    {
        _input.Fails = true;
        var exercise = Create();

        exercise.Input.ToggleListeningCommand.Execute(null);

        Assert.False(exercise.Input.IsListening);
        Assert.True(exercise.Input.IsMicrophoneUnavailable);
    }

    [Fact]
    public void ChoosesALevelAndRemembersTheKeyboard()
    {
        var exercise = Create();
        Assert.Null(exercise.Options.Levels.SingleOrDefault(level => level.IsSelected));
        Assert.Equal("Eigene Auswahl an Intervallen.", exercise.Options.LevelText);

        exercise.Options.SelectLevelCommand.Execute(exercise.Options.Levels[0]);
        Assert.True(exercise.Options.Levels[0].IsSelected);
        Assert.Equal(3, exercise.Options.Kinds.Count(choice => choice.IsSelected));
        Assert.Equal(1, _settings.Value.Exercises.Intervals.Level);

        exercise.Options.ShowKeyboardCommand.Execute(null);
        Assert.True(exercise.Options.ShowsKeyboard);
        Assert.True(_settings.Value.Exercises.Intervals.ShowsKeyboard);
    }

    [Fact]
    public void TogglingAnIntervalLeavesTheLevel()
    {
        var exercise = Create();
        exercise.Options.SelectLevelCommand.Execute(exercise.Options.Levels[1]);

        exercise.Options.Kinds.Single(choice => choice.Value.Equals(IntervalKind.Ninth)).IsSelected = true;

        Assert.Null(_settings.Value.Exercises.Intervals.Level);
        Assert.Equal(7, _settings.Value.Exercises.Intervals.EffectiveIntervals.Count);
        Assert.DoesNotContain(exercise.Options.Levels, level => level.IsSelected);
    }

    [Fact]
    public void PlaysTheRootHighOrLow()
    {
        var exercise = Create(IntervalKind.FlatSeventh, root: 9);

        exercise.PlayRootCommand.Execute(null);
        exercise.Sound.UseLowCommand.Execute(null);
        exercise.PlayRootCommand.Execute(null);

        Assert.Equal([440.0, 220.0], _tones.Played.Select(frequency => Math.Round(frequency)));
        Assert.True(exercise.Sound.IsLow);
        Assert.True(_settings.Value.Exercises.EffectiveTones.IsLow);
    }

    [Fact]
    public void PlaysTheTargetAboveTheRootBeforeAndAfterTheAnswer()
    {
        var exercise = Create(IntervalKind.Ninth); // 9 von C: D über der Oktave
        exercise.Sound.ToggleKeyboardSoundCommand.Execute(null);

        exercise.PlayTargetCommand.Execute(null);
        Assert.True(exercise.IsWaiting);
        exercise.PlayKeyCommand.Execute(2);
        exercise.PlayTargetCommand.Execute(null);

        Assert.Equal([587.33, 587.33], _tones.Played.Select(frequency => Math.Round(frequency, 2))); // D5
    }

    [Fact]
    public void TheKeyboardSoundsUnlessItIsMuted()
    {
        var exercise = Create();

        exercise.PlayKeyCommand.Execute(9);
        exercise.PlayKeyCommand.Execute(0); // auch nach der Antwort
        Assert.Equal([440.0, 261.63], _tones.Played.Select(frequency => Math.Round(frequency, 2)));

        exercise.Sound.ToggleKeyboardSoundCommand.Execute(null);
        exercise.PlayKeyCommand.Execute(9);
        Assert.Equal(2, _tones.Played.Count);
        Assert.False(exercise.Sound.KeyboardSounds);
        Assert.False(_settings.Value.Exercises.EffectiveTones.KeyboardSounds);

        exercise.PlayRootCommand.Execute(null); // der Grundton klingt trotzdem
        Assert.Equal(3, _tones.Played.Count);
    }

    [Fact]
    public void AKeyInTheUpperOctaveSoundsHigherAndCountsTheSame()
    {
        var exercise = Create(IntervalKind.Third); // 3 von C ist E

        exercise.PlayKeyCommand.Execute(12); // das obere C ist auch der Grundton
        Assert.True(exercise.IsWaiting);
        exercise.PlayKeyCommand.Execute(16);

        Assert.True(exercise.IsCorrect);
        Assert.Equal(4, exercise.CorrectKey);
        Assert.Equal([523.25, 659.26], _tones.Played.Select(frequency => Math.Round(frequency, 2)));
    }

    [Fact]
    public void RemembersTheVolumeAndKeepsTheTask()
    {
        var exercise = Create();
        exercise.PlayKeyCommand.Execute(10);

        exercise.Sound.VolumeDb = -12;

        Assert.Equal(-12, _tones.VolumeDb);
        Assert.Equal(-12, _settings.Value.Exercises.EffectiveTones.EffectiveVolumeDb);
        Assert.True(exercise.IsCorrect);

        _ = Open();
        Assert.Equal(-12, _tones.VolumeDb);

        exercise.Sound.ResetVolumeCommand.Execute(null);
        Assert.Equal(0, _tones.VolumeDb);
        Assert.Null(_settings.Value.Exercises.EffectiveTones.VolumeDb);
    }

    [Fact]
    public void PlaysTheSoundingRootOfATransposingInstrument()
    {
        _settings.Update(settings => settings with { Tuner = settings.Tuner.WithTransposeSemitones(9) });
        var exercise = Create(IntervalKind.Third, root: 9); // „A“ fürs Altsax

        exercise.PlayRootCommand.Execute(null);

        Assert.Equal(261.63, _tones.Played.Single(), 2); // klingt als C4
    }

    [Fact]
    public void PlaysTheRootWithEveryNewTaskWhenChosen()
    {
        var exercise = Create();
        exercise.NextCommand.Execute(null);
        Assert.Empty(_tones.Played);

        exercise.Options.UsePlayRootCommand.Execute(null);
        exercise.NextCommand.Execute(null);

        Assert.Single(_tones.Played);
        Assert.True(_settings.Value.Exercises.Intervals.PlaysRoot);
    }

    [Fact]
    public void PlaysNothingByItselfWhileItIsHidden()
    {
        var exercise = Create();
        exercise.Options.UsePlayRootCommand.Execute(null);
        exercise.IsShown = false;

        exercise.NextCommand.Execute(null);

        Assert.Empty(_tones.Played);
    }

    [Fact]
    public void DoesNotListenToItsOwnTone()
    {
        var exercise = Create(IntervalKind.Third); // 3 von C ist E
        exercise.Input.ToggleListeningCommand.Execute(null);

        exercise.PlayRootCommand.Execute(null);
        Hear(exercise, 329.6276, times: 5); // E, während der Ton noch klingt
        Assert.True(exercise.IsWaiting);

        _time.Advance(TimeSpan.FromSeconds(2));
        Hear(exercise, 329.6276);
        Assert.True(exercise.IsCorrect);
    }

    [Fact]
    public void AnswersFromAMidiKeyboardAtConcertPitch()
    {
        var exercise = Create(IntervalKind.Third); // 3 von C ist E
        exercise.Input.SetShown(true);
        Assert.True(_midi.IsRunning);

        _midi.Press(60); // der Grundton zählt nicht
        exercise.Tick();
        Assert.True(exercise.IsWaiting);

        _midi.Press(76); // E5: die Oktave ist egal
        exercise.Tick();
        Assert.True(exercise.IsCorrect);

        exercise.Input.SetShown(false);
        Assert.False(_midi.IsRunning);
    }

    [Fact]
    public void AMidiKeyboardIsNotTransposed()
    {
        _settings.Update(settings => settings with { Tuner = settings.Tuner.WithTransposeSemitones(9) });
        var exercise = Create(IntervalKind.Third); // 3 von C fürs Altsax: E

        _midi.Press(64);
        exercise.Tick();

        Assert.True(exercise.IsCorrect);
    }

    [Fact]
    public void PlaysTheNotesOnTheChosenMidiDevice()
    {
        _midi.Devices.Add("E-Piano");
        var exercise = Create(IntervalKind.Fifth);
        exercise.Options.IsOpen = true;
        Assert.True(exercise.Sound.IsSpeakerOutput);
        var piano = Assert.Single(exercise.Sound.Outputs);

        exercise.Sound.UseOutputCommand.Execute(piano);
        exercise.PlayRootCommand.Execute(null);

        Assert.Equal("E-Piano", _memory.Value.ToneOutput);
        Assert.False(exercise.Sound.IsSpeakerOutput);
        Assert.True(Assert.Single(exercise.Sound.Outputs).IsSelected);
        Assert.Equal(["E-Piano 90 60"], _midi.Sent);
        Assert.Empty(_tones.Played);
    }

    [Fact]
    public void FallsBackToTheSpeakersWhenTheDeviceIsGone()
    {
        _memory.Update(memory => memory with { ToneOutput = "E-Piano" });
        var exercise = Create();

        exercise.PlayRootCommand.Execute(null);
        exercise.Options.IsOpen = true;

        Assert.Single(_tones.Played);
        Assert.Equal("E-Piano (nicht angeschlossen)", Assert.Single(exercise.Sound.Outputs).Label);
    }

    [Fact]
    public void DoesNotTakeItsOwnToneBackAsAnAnswer()
    {
        // Altsax: „A“ klingt als C. Schickt das E-Piano das C zurück (MIDI Thru), wäre das sonst eine falsche Antwort.
        _settings.Update(settings => settings with { Tuner = settings.Tuner.WithTransposeSemitones(9) });
        _memory.Update(memory => memory with { ToneOutput = "E-Piano" });
        _midi.Devices.Add("E-Piano");
        var exercise = Create(IntervalKind.Third, root: 9);

        exercise.PlayRootCommand.Execute(null);
        _midi.Press(60);
        exercise.Tick();

        Assert.True(exercise.IsWaiting);
    }

    [Fact]
    public void EveryInstrumentHasItsOwnSettings()
    {
        var exercise = Create();
        exercise.Sound.UseLowCommand.Execute(null);
        exercise.Options.ShowKeyboardCommand.Execute(null);

        _scope.Instrument = "klavier";
        Assert.False(exercise.Sound.IsLow);
        Assert.False(exercise.Options.ShowsKeyboard);
        exercise.Options.SelectLevelCommand.Execute(exercise.Options.Levels[2]);

        _scope.Instrument = null;
        Assert.True(exercise.Sound.IsLow);
        Assert.True(exercise.Options.ShowsKeyboard);
        Assert.Equal((IntervalKind.FlatSeventh, 0), (exercise.Task.Interval, exercise.Task.Root.Pitch));
        Assert.Equal(3, _settings.Value.ExercisesFor("klavier").Intervals.Level);
    }
}
