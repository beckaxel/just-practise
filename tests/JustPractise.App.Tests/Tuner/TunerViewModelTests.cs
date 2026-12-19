using System.Globalization;
using JustPractise.App.Localization;
using JustPractise.App.Tuner;
using JustPractise.Audio;
using JustPractise.Audio.Tuner;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Tests.Tuner;

public sealed class TunerViewModelTests : IAsyncDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly ToneInput _input = new();
    private readonly SteppedTime _time = new();
    private readonly PitchTracker _tracker;
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly Translator _translator = new(TranslationCatalog.Load(null), "de", CultureInfo.GetCultureInfo("de-DE"));

    public TunerViewModelTests()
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

    private TunerViewModel Create() => new(_tracker, _settings, _memory, _translator, _time);

    /// <summary>Misst einmal und gibt das Ergebnis an das ViewModel weiter.</summary>
    private void Measure(TunerViewModel tuner)
    {
        _input.Fill();
        _tracker.Measure();
        tuner.Tick();
    }

    [Fact]
    public void IsOffAtStartAndOpensTheMicrophoneOnlyWhenSwitchedOn()
    {
        var tuner = Create();
        Assert.False(tuner.IsOn);
        Assert.False(_input.IsOpen);
        Assert.Equal("–", tuner.NoteName);

        tuner.ToggleCommand.Execute(null);
        Assert.True(tuner.IsOn);
        Assert.True(_input.IsOpen);

        tuner.ToggleCommand.Execute(null);
        Assert.False(tuner.IsOn);
        Assert.False(_input.IsOpen);
    }

    [Fact]
    public void ShowsTheNoteAndHowFarItIsOff()
    {
        var tuner = Create();
        _input.Frequency = 440 * Math.Pow(2, 20 / 1200.0); // A, 20 Cent zu hoch
        tuner.ToggleCommand.Execute(null);

        Measure(tuner);

        Assert.True(tuner.HasNote);
        Assert.Equal("A", tuner.NoteName);
        Assert.Equal(0.4, tuner.Deviation, 1);
        Assert.Equal("+20", tuner.CentsText);
        Assert.Matches(@"^\d+[.,]\d Hz$", tuner.FrequencyText);
        Assert.False(tuner.IsInTune);

        _input.Frequency = 440 * Math.Pow(2, -3 / 1200.0);
        for (var i = 0; i < 10; i++)
        {
            Measure(tuner); // geglättet nähert sich die Anzeige an
        }

        Assert.True(tuner.IsInTune);
        Assert.True(tuner.Deviation < 0);
    }

    [Fact]
    public void ShowsTheWrittenNoteOfAnAltoSaxophone()
    {
        var tuner = Create();
        tuner.UseTranspositionCommand.Execute(tuner.Transpositions.Single(choice => choice.Label == "E♭"));
        _input.Frequency = 261.6256; // klingendes C
        tuner.ToggleCommand.Execute(null);

        Measure(tuner);

        Assert.Equal("A", tuner.NoteName); // steht für das Altsax als A in den Noten
        Assert.Equal("in E♭", tuner.Hint);
        Assert.Equal(["C", "B", "E♭", "F", "A"], tuner.Transpositions.Select(choice => choice.Label));
    }

    [Fact]
    public void UsesSharpsByDefaultAndFlatsOnRequest()
    {
        var tuner = Create();
        _input.Frequency = 233.0819; // klingendes Ais/B
        tuner.ToggleCommand.Execute(null);
        Measure(tuner);
        Assert.True(tuner.UsesSharps);
        Assert.Equal("A♯", tuner.NoteName);

        tuner.UseFlatsCommand.Execute(null);

        Assert.Equal("B", tuner.NoteName);
        Assert.Equal(Core.Tuner.Accidentals.Flat, _settings.Value.Language.EffectiveAccidentals);
    }

    [Fact]
    public void ShowsTheSoundingNoteOnRequestWithoutChangingTheTuning()
    {
        var tuner = Create();
        Assert.False(tuner.IsTransposing);
        tuner.Transposition = 9; // E♭
        _input.Frequency = 261.6256;
        tuner.ToggleRecordingCommand.Execute(null);
        Measure(tuner);
        Assert.Equal(("A", "in E♭"), (tuner.NoteName, tuner.Hint));

        tuner.ShowSoundingCommand.Execute(null);

        Assert.Equal(("C", "klingend"), (tuner.NoteName, tuner.Hint));
        Assert.Equal("C", tuner.Trace.NameOf(60));
        Assert.Equal(9, _settings.Value.Tuner.EffectiveTransposeSemitones);
        Assert.True(Create().ShowsSounding);
    }

    [Fact]
    public void RecordsOnlyOnRequestAndSwitchesTheMicrophoneOn()
    {
        var tuner = Create();
        Assert.False(tuner.HasRecording);

        tuner.ToggleRecordingCommand.Execute(null);

        Assert.True(tuner.IsOn);
        Assert.True(tuner.IsRecording);
        Assert.True(tuner.HasRecording);
        Assert.False(tuner.CloseRecordingCommand.CanExecute(null));
    }

    [Fact]
    public void ReportsEveryNewPointOfTheRecording()
    {
        var tuner = Create();
        tuner.ToggleCommand.Execute(null);
        Measure(tuner);
        Assert.Empty(tuner.Trace.Points); // ohne Aufzeichnung nichts

        tuner.ToggleRecordingCommand.Execute(null);
        var reported = 0;
        tuner.PropertyChanged += (_, e) => reported += e.PropertyName == nameof(TunerViewModel.Trace) ? 1 : 0;
        for (var i = 0; i < 3; i++)
        {
            Measure(tuner);
        }

        Assert.Equal(3, reported);
        Assert.Equal(PitchTracker.Interval, tuner.Trace.Points[0].At);
        Assert.Equal(PitchTracker.Interval, tuner.Trace.Points[2].At - tuner.Trace.Points[1].At); // im Takt der Messung
    }

    [Fact]
    public void KeepsTheWholeRecordingAfterTheStopUntilClosed()
    {
        var tuner = Create();
        tuner.ToggleRecordingCommand.Execute(null);
        for (var i = 0; i < 300; i++)
        {
            Measure(tuner);
        }

        _input.Frequency = 0;
        Measure(tuner);
        Assert.Equal(PitchTracker.Interval, tuner.Trace.Duration - tuner.Trace.Points[^1].At); // läuft ohne Ton weiter
        Assert.False(tuner.Trace.CanScroll);

        tuner.ToggleRecordingCommand.Execute(null);
        Measure(tuner);
        Assert.True(tuner.IsOn); // das Stimmgerät läuft weiter
        Assert.Equal(300, tuner.Trace.Points.Count);
        Assert.Equal("0:12", tuner.RecordingTime);
        Assert.True(tuner.Trace.CanScroll);

        tuner.CloseRecordingCommand.Execute(null);
        Assert.False(tuner.HasRecording);
        Assert.Empty(tuner.Trace.Points);
        Assert.False(tuner.CloseRecordingCommand.CanExecute(null));
    }

    [Fact]
    public void StopsRecordingWithTheMicrophoneAndStartsAnew()
    {
        var tuner = Create();
        tuner.ToggleRecordingCommand.Execute(null);
        Measure(tuner);
        Measure(tuner);

        tuner.ToggleCommand.Execute(null);
        Assert.False(tuner.IsRecording);
        Assert.Equal(2, tuner.Trace.Points.Count);

        _input.Fails = true;
        tuner.ToggleRecordingCommand.Execute(null);
        Assert.False(tuner.IsRecording);
        Assert.Equal(2, tuner.Trace.Points.Count); // ohne Mikrofon bleibt die alte

        _input.Fails = false;
        tuner.ToggleRecordingCommand.Execute(null);
        Measure(tuner);
        Assert.Single(tuner.Trace.Points);
    }

    [Fact]
    public void KeepsTheVisiblePartInsideTheRecording()
    {
        static double Clamp(double duration, double position) =>
            new PitchTrace([], TimeSpan.FromSeconds(duration), false, _ => "").Clamp(TimeSpan.FromSeconds(position)).TotalSeconds;

        Assert.Equal(10, Clamp(60, 3)); // am Anfang
        Assert.Equal(30, Clamp(60, 30));
        Assert.Equal(60, Clamp(60, 99));
        Assert.Equal(4, Clamp(4, 1)); // kürzer als der Ausschnitt
    }

    [Fact]
    public void ShowsBothNamesOfASemitoneOnRequest()
    {
        var tuner = Create();
        _input.Frequency = 415.3047;
        tuner.ToggleCommand.Execute(null);
        Measure(tuner);

        tuner.UseBothCommand.Execute(null);

        Assert.True(tuner.UsesBoth);
        Assert.Equal("G♯/A♭", tuner.NoteName);
        Assert.Equal(Core.Tuner.Accidentals.Both, _settings.Value.Language.EffectiveAccidentals);
        Assert.Equal(Core.Tuner.Accidentals.Both, Create().Accidentals);
    }

    [Fact]
    public void NamesNotesInEnglishWhenTheAppIsInEnglish()
    {
        var tuner = Create();
        _input.Frequency = 233.0819;
        tuner.ToggleCommand.Execute(null);
        Measure(tuner);

        _translator.SetLanguage("en");

        Assert.Equal("A♯", tuner.NoteName);
        Assert.Equal(["C", "B♭", "E♭", "F", "A"], tuner.Transpositions.Select(choice => choice.Label));
    }

    [Fact]
    public void FollowsTheReferencePitchAndRemembersIt()
    {
        var tuner = Create();
        tuner.ReferenceHz = 442;
        _input.Frequency = 442;
        tuner.ToggleCommand.Execute(null);
        Measure(tuner);

        Assert.True(tuner.IsInTune);
        Assert.Equal("442 Hz", tuner.ReferenceText);
        Assert.Equal(442, _settings.Value.Tuner.EffectiveReferenceHz);

        tuner.RaiseReferenceCommand.Execute(null);
        Assert.Equal(443, tuner.ReferenceHz);
        tuner.LowerReferenceCommand.Execute(null);
        tuner.LowerReferenceCommand.Execute(null);
        Assert.Equal(441, tuner.ReferenceHz);

        tuner.ResetReferenceCommand.Execute(null);
        Assert.Equal(440, tuner.ReferenceHz);
        Assert.True(_settings.Value.Tuner.IsDefault);
    }

    [Fact]
    public void DoesNotFlickerBetweenTwoSemitonesWhenANoteSitsInBetween()
    {
        var tuner = Create();
        _input.Frequency = 440 * Math.Pow(2, 45 / 1200.0); // A, 45 Cent zu hoch
        tuner.ToggleCommand.Execute(null);
        Measure(tuner);
        Assert.Equal("A", tuner.NoteName);

        // Der Ton eiert um die Grenze zum A♯: 52, 48, 55, 49 Cent über A
        foreach (var cents in new[] { 52.0, 48, 55, 49, 53 })
        {
            _input.Frequency = 440 * Math.Pow(2, cents / 1200);
            Measure(tuner);
            Assert.Equal("A", tuner.NoteName);
        }

        Assert.Equal(1, tuner.Deviation, 1); // ganz rechts: so hoch wie es geht
    }

    [Fact]
    public void SwitchesAtOnceWhenTheNextNoteIsClearlyPlayed()
    {
        var tuner = Create();
        _input.Frequency = 440;
        tuner.ToggleCommand.Execute(null);
        Measure(tuner);

        _input.Frequency = 493.8833; // H, deutlich weg vom A
        Measure(tuner);

        Assert.Equal("H", tuner.NoteName);
        Assert.True(tuner.IsInTune);
    }

    [Fact]
    public void ShowsTheLevelRisingAtOnceAndFallingSlowly()
    {
        var tuner = Create();
        _input.Frequency = 440;
        tuner.ToggleCommand.Execute(null);
        Measure(tuner);
        var loud = tuner.Level;
        Assert.True(loud > 0.7);

        _input.Frequency = 0;
        Measure(tuner);
        Assert.InRange(tuner.Level, 0.1, loud - 0.01);

        tuner.ToggleCommand.Execute(null);
        Assert.Equal(0, tuner.Level);
    }

    [Fact]
    public void KeepsTheLastNoteUntilTheNextOneOrSwitchedOff()
    {
        var tuner = Create();
        _input.Frequency = 440 * Math.Pow(2, 20 / 1200.0);
        tuner.ToggleCommand.Execute(null);
        Assert.False(tuner.HasNote);
        Measure(tuner);
        var (deviation, frequency) = (tuner.Deviation, tuner.FrequencyText);

        _input.Frequency = 0; // Stille
        _time.Advance(TimeSpan.FromSeconds(10));
        Measure(tuner);
        Assert.Equal("A", tuner.NoteName);
        Assert.Equal(deviation, tuner.Deviation);
        Assert.Equal(frequency, tuner.FrequencyText);

        _input.Frequency = 440; // nach der Pause ohne Glättung
        Measure(tuner);
        Assert.Equal(0, tuner.Deviation, 1);
        Assert.True(tuner.IsInTune);

        _input.Frequency = 450;
        Measure(tuner);
        ((JustPractise.App.Shell.ITool)tuner).SwitchOff(); // wie beim Ausblenden
        Assert.False(tuner.HasNote);
        Assert.Equal("–", tuner.NoteName);
        Assert.Equal(0, tuner.Deviation);
        Assert.Equal("", tuner.FrequencyText);
    }

    [Fact]
    public void RemembersTheInputDeviceForThisComputerAndListsTheDefaultFirst()
    {
        var tuner = Create();
        tuner.RefreshDevices();
        Assert.Equal(["Standardgerät", "Mikrofon", "Interface"], tuner.InputDevices);
        Assert.Equal("Standardgerät", tuner.InputDevice);

        tuner.InputDevice = "Interface";
        tuner.ToggleCommand.Execute(null);

        Assert.Equal("Interface", _memory.Value.InputDevice);
        Assert.Equal("Interface", _input.OpenedDevice);

        tuner.InputDevice = "Standardgerät";
        Assert.Null(_memory.Value.InputDevice);
        Assert.Null(_input.OpenedDevice); // läuft auf dem Standardgerät weiter
        Assert.True(tuner.IsOn);
    }

    [Fact]
    public void PausesWhileTheMicrophoneIsMutedAndItsButtonUnmutes()
    {
        var tuner = Create();
        tuner.ToggleCommand.Execute(null);

        _ = _tracker.SetMuted(true); // in der Statusleiste
        tuner.Tick();
        Assert.Equal((true, true, false), (tuner.IsOn, tuner.IsMuted, tuner.IsHearing));
        Assert.False(_input.IsOpen);

        tuner.ToggleCommand.Execute(null);
        Assert.True(tuner.IsHearing); // läuft weiter, statt auszugehen
        Assert.True(_input.IsOpen);

        // War es aus, gibt der Knopf frei und schaltet ein.
        tuner.ToggleCommand.Execute(null);
        _ = _tracker.SetMuted(true);
        tuner.Tick();
        tuner.ToggleCommand.Execute(null);
        Assert.True(tuner.IsHearing);
        Assert.True(_input.IsOpen);
    }

    [Fact]
    public void SwitchingOffWhileMutedKeepsTheMicrophoneMuted()
    {
        var tuner = Create();
        tuner.ToggleCommand.Execute(null);
        _ = _tracker.SetMuted(true);

        ((JustPractise.App.Shell.ITool)tuner).SwitchOff();

        Assert.False(tuner.IsOn);
        Assert.True(_tracker.IsMuted);
        Assert.False(_tracker.IsWanted);
    }

    [Fact]
    public void IsOffWhenTheMicrophoneDoesNotComeBackAfterMuting()
    {
        var tuner = Create();
        tuner.ToggleCommand.Execute(null);
        _ = _tracker.SetMuted(true);
        _input.Fails = true;

        tuner.ToggleCommand.Execute(null);

        Assert.Equal((false, true), (tuner.IsOn, tuner.IsUnavailable));
        Assert.False(_tracker.IsWanted);
    }

    [Fact]
    public void ReportsAMissingMicrophone()
    {
        _input.Fails = true;
        var tuner = Create();

        tuner.ToggleCommand.Execute(null);

        Assert.False(tuner.IsOn);
        Assert.True(tuner.IsUnavailable);
    }
}
