using JustPractise.App.Instruments;
using System.Globalization;
using JustPractise.App.Exercises;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.App.Tests.Tuner;
using JustPractise.Audio.Tuner;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Exercises;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Tests.Exercises;

public sealed class ChordExerciseViewModelTests : IAsyncDisposable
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

    public ChordExerciseViewModelTests()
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

    /// <summary>Die Übung mit festem Grundton und nur einem Akkord, ohne Angabe immer „Cm7“.</summary>
    private ChordExerciseViewModel Create(ChordKind only = ChordKind.MinorSeventh, int root = 0)
    {
        _settings.Update(settings => settings with
        {
            Exercises = settings.Exercises with
            {
                Chords = ChordExerciseSettings.Default.WithRoots(roots => roots.WithFixedRoot(root, false)).WithChords([only]),
            },
        });
        var store = new ExerciseStore(_settings, _scope);
        var sound = new ExerciseSound(_settings, store, _memory, _translator, _tones, _midi, _time);
        var input = new ExerciseInput(_settings, store, _memory, _translator, _tracker, _midi, sound);
        return new ChordExerciseViewModel(
            store, _translator, new RootGeneratorViewModel(_settings, _translator, new Random(1)), sound, input, _time, new Random(2))
        {
            IsShown = true,
        };
    }

    private static void Tap(ChordExerciseViewModel exercise, params int[] keys)
    {
        foreach (var key in keys)
        {
            exercise.PlayKeyCommand.Execute(key);
        }
    }

    [Fact]
    public void ShowsTheSymbolAndTheDegreesButNoNames()
    {
        var exercise = Create();

        Assert.Equal("Cm7", exercise.TaskText);
        Assert.Equal("Moll-Septakkord", exercise.ChordName);
        Assert.Equal(["1", "♭3", "5", "♭7"], exercise.Fields.Select(field => field.Degree));
        Assert.All(exercise.Fields, field => Assert.Equal("", field.Name));
        Assert.True(exercise.IsWaiting);
    }

    [Fact]
    public void IsSolvedOnceAllNotesArePlayedInAnyOrderAndOctave()
    {
        var exercise = Create();

        Tap(exercise, 22, 7, 7, 3);
        Assert.False(exercise.IsSolved);
        Assert.Equal(["", "E♭", "G", "B"], exercise.Fields.Select(field => field.Name));
        Assert.Equal([3, 7, 10], exercise.CorrectKeys);

        Tap(exercise, 12);
        Assert.True(exercise.IsSolved);
        Assert.Equal("Richtig", exercise.ResultText);
        Assert.False(exercise.ShowSolutionCommand.CanExecute(null));

        Tap(exercise, 1); // danach zählt nichts mehr
        Assert.False(exercise.IsWrong);
    }

    [Fact]
    public void AWrongNoteFadesAndKeepsWhatIsPlayed()
    {
        var exercise = Create();
        Tap(exercise, 0, 9);

        Assert.True(exercise.IsWrong);
        Assert.Equal(9, exercise.WrongKey);
        Assert.Equal("A gehört nicht dazu", exercise.ResultText);
        Assert.True(exercise.Fields[0].IsPlayed);

        _time.Advance(ChordExerciseViewModel.WrongTime);
        exercise.Tick();
        Assert.False(exercise.IsWrong);
        Assert.Equal(-1, exercise.WrongKey);
        Assert.True(exercise.Fields[0].IsPlayed);

        Tap(exercise, 3, 7, 10);
        Assert.True(exercise.IsSolved);
    }

    [Fact]
    public void ShowsTheSolutionAndStillListens()
    {
        var exercise = Create();

        exercise.ShowSolutionCommand.Execute(null);
        Assert.Equal(["C", "E♭", "G", "B"], exercise.Fields.Select(field => field.Name));
        Assert.All(exercise.Fields, field => Assert.False(field.IsPlayed));
        Assert.False(exercise.IsSolved);

        Tap(exercise, 0, 3, 7, 10);
        Assert.True(exercise.IsSolved);

        exercise.NextCommand.Execute(null);
        Assert.False(exercise.IsRevealed);
        Assert.False(exercise.IsSolved);
        Assert.All(exercise.Fields, field => Assert.Equal("", field.Name));
    }

    [Fact]
    public void AnswersWithAChordOnAMidiKeyboard()
    {
        var exercise = Create(ChordKind.Major);

        _midi.Press(60);
        _midi.Press(64);
        _midi.Press(67);
        exercise.Tick();

        Assert.True(exercise.IsSolved);
    }

    [Fact]
    public void AnswersWithAnArpeggioThroughTheMicrophone()
    {
        var exercise = Create(ChordKind.Major);
        exercise.Input.ToggleListeningCommand.Execute(null);

        foreach (var frequency in new[] { 261.6256, 329.6276, 391.9954 })
        {
            _input.Frequency = frequency;
            for (var i = 0; i < StableNote.DefaultRequired; i++)
            {
                _input.Fill();
                _tracker.Measure();
                exercise.Tick();
            }
        }

        Assert.True(exercise.IsSolved);
    }

    [Fact]
    public void PlaysAllNotesOfTheChordAtOnce()
    {
        var exercise = Create(ChordKind.Major);

        exercise.PlayRootCommand.Execute(null);
        exercise.PlayChordCommand.Execute(null);

        Assert.Equal([261.63, 261.63, 329.63, 392.0], _tones.Played.Select(frequency => Math.Round(frequency, 2)));
        Assert.True(exercise.IsWaiting);
    }

    [Fact]
    public void PlaysTheChordOnAMidiDeviceAndDoesNotTakeItBack()
    {
        _midi.Devices.Add("E-Piano");
        _memory.Update(memory => memory with { ToneOutput = "E-Piano" });
        var exercise = Create(ChordKind.Major);

        exercise.PlayChordCommand.Execute(null);
        Assert.Equal(["E-Piano 90 60", "E-Piano 90 64", "E-Piano 90 67"], _midi.Sent);

        _midi.Press(60);
        _midi.Press(64);
        _midi.Press(67);
        exercise.Tick();
        Assert.All(exercise.Fields, field => Assert.False(field.IsPlayed));
    }

    [Fact]
    public void SharesVolumeRangeAndKeyboardSoundWithTheIntervals()
    {
        var exercise = Create();

        exercise.Sound.VolumeDb = -9;
        exercise.Sound.UseLowCommand.Execute(null);
        exercise.Sound.ToggleKeyboardSoundCommand.Execute(null);

        Assert.Equal(new ToneSettings { VolumeDb = -9, Range = "low", KeyboardSound = false }, _settings.Value.Exercises.Tones);
        Tap(exercise, 0);
        Assert.Empty(_tones.Played);
    }

    [Fact]
    public void ShowsTheHeldMidiKeysUntilTheyAreReleased()
    {
        var exercise = Create(ChordKind.Major);

        _midi.Down(60);
        _midi.Down(76);
        _midi.Down(36);
        exercise.Tick();
        Assert.Equal([-24, 0, 16], exercise.Input.HeldKeys);

        exercise.Sound.UseLowCommand.Execute(null);
        exercise.Tick();
        Assert.Equal([-12, 12, 28], exercise.Input.HeldKeys);

        _midi.Up(60);
        exercise.Tick();
        Assert.Equal([-12, 28], exercise.Input.HeldKeys);
    }

    [Fact]
    public void PlaysTheMidiKeysOnlyWhenChosen()
    {
        var exercise = Create(ChordKind.Major);
        _midi.Down(60);
        Assert.DoesNotContain(_tones.Keys, key => key.StartsWith('+'));
        _midi.Up(60);
        _tones.Keys.Clear();

        exercise.Sound.UseMidiKeysSoundCommand.Execute(null);
        _midi.Down(60); // klingt sofort, ohne auf Tick zu warten
        _midi.Up(60);

        Assert.Equal(["+60 261.6 90", "-60"], _tones.Keys);
        Assert.True(_memory.Value.MidiKeysSound);

        exercise.Sound.UseNoMidiKeysSoundCommand.Execute(null);
        Assert.Equal("-", _tones.Keys[^1]);
    }

    [Fact]
    public void TheMidiKeysSoundLikeATransposingInstrument()
    {
        var exercise = Create(ChordKind.Major);
        exercise.Sound.UseMidiKeysSoundCommand.Execute(null);
        _settings.Update(settings => settings with { Tuner = settings.Tuner with { TransposeSemitones = 9 } });

        _midi.Down(69); // ein A klingt auf dem Altsaxofon als C

        Assert.Equal(["+69 261.6 90"], _tones.Keys);
    }

    [Fact]
    public void DoesNotPlayTheEchoOfItsOwnToneAgain()
    {
        _midi.Devices.Add("E-Piano");
        _memory.Update(memory => memory with { ToneOutput = "E-Piano", MidiKeysSound = true });
        var exercise = Create(ChordKind.Major);

        exercise.PlayRootCommand.Execute(null);
        _midi.Down(60);

        Assert.Empty(_tones.Keys);
    }

    [Fact]
    public void TheMicrophoneDoesNotHearTheMidiKeys()
    {
        var exercise = Create(ChordKind.Major);
        exercise.Sound.UseMidiKeysSoundCommand.Execute(null);

        _midi.Down(60);
        exercise.Tick();
        _time.Advance(TimeSpan.FromSeconds(5));
        exercise.Tick();
        Assert.True(exercise.Sound.IsSounding); // die Taste ist noch unten

        _midi.Up(60);
        exercise.Tick();
        Assert.True(exercise.Sound.IsSounding);
        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.False(exercise.Sound.IsSounding);
    }

    [Fact]
    public void LeavingTheExerciseReleasesTheHeldKeys()
    {
        var exercise = Create(ChordKind.Major);
        exercise.Input.SetShown(true);
        exercise.Sound.UseMidiKeysSoundCommand.Execute(null);
        _midi.Down(60);
        exercise.Tick();

        exercise.Input.SetShown(false);

        Assert.Empty(exercise.Input.HeldKeys);
        Assert.Equal("-", _tones.Keys[^1]);
    }

    [Fact]
    public void ChoosesALevel()
    {
        var exercise = Create();
        Assert.Equal("Eigene Auswahl an Akkorden.", exercise.Options.LevelText);

        exercise.Options.SelectLevelCommand.Execute(exercise.Options.Levels[0]);

        Assert.Equal([ChordKind.Major, ChordKind.Minor], _settings.Value.Exercises.Chords.EffectiveChords);
        Assert.Equal(["Dur", "m"], exercise.Options.Kinds.Where(choice => choice.IsSelected).Select(choice => choice.Label));
    }
}
