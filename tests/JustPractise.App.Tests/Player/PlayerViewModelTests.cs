using JustPractise.App.Instruments;
using System.Globalization;
using JustPractise.App.FileBrowser;
using JustPractise.App.Localization;
using JustPractise.App.Player;
using JustPractise.Audio;
using JustPractise.Core.Analysis;
using JustPractise.Core.Pieces;
using JustPractise.Core.Settings;
using JustPractise.Core.Waveform;
using JustPractise.Storage;

namespace JustPractise.App.Tests.Player;

public sealed class PlayerViewModelTests : IAsyncDisposable
{
    private readonly InstrumentScope _scope = new();
    private readonly TemporaryDirectory _directory = new();
    private readonly FakePlayer _player = new();
    private readonly PlayerViewModel _viewModel;

    public PlayerViewModelTests()
    {
        var location = new AppDataLocation(_directory.File("config"));
        var translator = new Translator(TranslationCatalog.Load(null), "en", CultureInfo.GetCultureInfo("en-US"));
        var settings = new DataFileKeeper<AppSettings>(location.Settings());
        _viewModel = new PlayerViewModel(_player, new KeyTempoViewModel(translator, settings, TimeProvider.System), new AnalysisCache(location.Analysis()), _scope);
    }

    /// <summary>Erst warten, bis die Sidecar-Datei im Hintergrund geschrieben ist, dann den Ordner löschen.</summary>
    public async ValueTask DisposeAsync()
    {
        await _viewModel.FlushAsync();
        _directory.Dispose();
    }

    private PieceFile File(string fileName = "Blues - Playalong.mp3", string piece = "Blues") => new(_directory.Path, piece, fileName);

    private string SidecarPath => _directory.File("Blues.jps");

    private void WriteSidecar(string fileName, FileSettings settings)
    {
        var store = AppDataLocation.Sidecar(_directory.Path, "Blues");
        store.Load();
        store.TrySave(new SidecarFile().WithSettings(fileName, settings));
    }

    private FileSettings ReadSettings(string fileName) =>
        AppDataLocation.Sidecar(_directory.Path, "Blues").Load().Value.SettingsFor(fileName);

    [Fact]
    public async Task LoadsTheFileWithTempoAndVolumeFromTheSidecarWithoutWriting()
    {
        WriteSidecar("Blues - Playalong.mp3", FileSettings.Default.WithTempo(0.8).WithVolumeDb(-3));
        var written = System.IO.File.GetLastWriteTimeUtc(SidecarPath);

        await _viewModel.OpenAsync(File());
        await _viewModel.FlushAsync();

        Assert.True(_viewModel.IsReady);
        Assert.Equal(80, _viewModel.TempoPercent);
        Assert.Equal(-3, _viewModel.VolumeDb);
        Assert.Equal(0.8, _player.Tempo);
        Assert.Equal(-3, _player.VolumeDb);
        Assert.Equal("3:00", _viewModel.DurationText);
        Assert.Equal(written, System.IO.File.GetLastWriteTimeUtc(SidecarPath));
    }

    [Fact]
    public async Task UsesDefaultsForAFileWithoutSidecarAndDoesNotCreateOne()
    {
        WriteSidecar("Blues - Demo.mp3", FileSettings.Default.WithTempo(0.7));
        await _viewModel.OpenAsync(File("Blues - Demo.mp3"));

        await _viewModel.OpenAsync(File("Blues - Playalong.mp3"));
        await _viewModel.FlushAsync();

        Assert.Equal(100, _viewModel.TempoPercent);
        Assert.Equal(1.0, _player.Tempo);

        await _viewModel.OpenAsync(new PieceFile(_directory.Path, "Telstar", "Telstar.mp3"));
        await _viewModel.FlushAsync();
        Assert.False(System.IO.File.Exists(_directory.File("Telstar.jps")));
    }

    [Fact]
    public async Task SavesTempoAndVolumePerFile()
    {
        await _viewModel.OpenAsync(File());

        _viewModel.TempoPercent = 75;
        _viewModel.VolumeDb = 2.5;
        await _viewModel.FlushAsync();

        Assert.Equal(0.75, _player.Tempo);
        Assert.Equal(2.5, _player.VolumeDb);
        var settings = ReadSettings("Blues - Playalong.mp3");
        Assert.Equal(0.75, settings.Tempo);
        Assert.Equal(2.5, settings.VolumeDb);
        Assert.True(ReadSettings("Blues - Demo.mp3").IsDefault);
    }

    [Fact]
    public async Task ResettingRemovesTheValuesFromTheSidecar()
    {
        WriteSidecar("Blues - Playalong.mp3", FileSettings.Default.WithTempo(0.8).WithVolumeDb(-3));
        await _viewModel.OpenAsync(File());

        _viewModel.ResetTempoCommand.Execute(null);
        _viewModel.ResetVolumeCommand.Execute(null);
        await _viewModel.FlushAsync();

        Assert.Equal(1.0, _player.Tempo);
        Assert.Equal(0, _player.VolumeDb);
        Assert.True(ReadSettings("Blues - Playalong.mp3").IsDefault);
    }

    [Fact]
    public async Task ShowsOnlyTheFileChosenLast()
    {
        var first = File("Blues - Demo.mp3");
        var second = File("Blues - Playalong.mp3");
        _player.Hold(first.Path);

        var loadingFirst = _viewModel.OpenAsync(first);
        await _viewModel.OpenAsync(second);
        _player.Release(first.Path);
        await loadingFirst;

        Assert.Equal(second, _viewModel.File);
        Assert.True(_viewModel.IsReady);
    }

    [Fact]
    public async Task ReportsAFileThatCannotBeOpened()
    {
        _player.LoadFailure = new InvalidDataException("not audio");

        await _viewModel.OpenAsync(File());

        Assert.True(_viewModel.HasError);
        Assert.False(_viewModel.IsLoading);
        Assert.False(_viewModel.IsReady);
        _viewModel.PlayPauseCommand.Execute(null);
        Assert.DoesNotContain("play", _player.Calls);
    }

    [Fact]
    public async Task PlaysPausesAndStartsAgainFromTheBeginningAtTheEnd()
    {
        await _viewModel.OpenAsync(File());

        _viewModel.PlayPauseCommand.Execute(null);
        Assert.True(_viewModel.IsPlaying);
        _viewModel.PlayPauseCommand.Execute(null);
        Assert.False(_viewModel.IsPlaying);

        _player.State = _player.State with { Position = TimeSpan.FromMinutes(3), IsPlaying = false };
        _viewModel.Tick();
        _player.Calls.Clear();
        _viewModel.PlayPauseCommand.Execute(null);

        Assert.Equal(["seek 0", "play"], _player.Calls);
    }

    [Fact]
    public async Task ShowsThePositionWithoutSeekingAndSeeksWhenTheUserMovesIt()
    {
        await _viewModel.OpenAsync(File());

        _player.State = _player.State with { Position = TimeSpan.FromSeconds(65), IsPlaying = true };
        _viewModel.Tick();

        Assert.Equal(65, _viewModel.PositionSeconds);
        Assert.Equal("1:05", _viewModel.PositionText);
        Assert.True(_viewModel.IsPlaying);
        Assert.DoesNotContain(_player.Calls, call => call.StartsWith("seek", StringComparison.Ordinal));

        _viewModel.PositionSeconds = 90;

        Assert.Contains("seek 90", _player.Calls);
        Assert.Equal("1:30", _viewModel.PositionText);
    }

    [Fact]
    public async Task GoesBackToTheStart()
    {
        await _viewModel.OpenAsync(File());
        _player.State = _player.State with { Position = TimeSpan.FromSeconds(30) };
        _viewModel.Tick();

        _viewModel.ToStartCommand.Execute(null);

        Assert.Contains("seek 0", _player.Calls);
        Assert.Equal(0, _viewModel.PositionSeconds);
    }

    [Fact]
    public async Task ClosesTheFileAndWritesNothingAfterwards()
    {
        await _viewModel.OpenAsync(File());
        _viewModel.TempoPercent = 80;

        await _viewModel.CloseAsync();
        _viewModel.TempoPercent = 90;
        await _viewModel.FlushAsync();

        Assert.False(_viewModel.HasFile);
        Assert.Contains("unload", _player.Calls);
        Assert.Contains("\"tempo\": 0.8", System.IO.File.ReadAllText(SidecarPath), StringComparison.Ordinal);
    }

    [Fact]
    public async Task StepsThroughTheFileTempoAndVolumeWithinTheirLimits()
    {
        await _viewModel.OpenAsync(File());

        _viewModel.SeekBy(-5);
        Assert.Equal(0, _viewModel.PositionSeconds);
        _viewModel.SeekBy(5);
        Assert.Contains("seek 5", _player.Calls);
        _viewModel.SeekBy(1000);
        Assert.Equal(180, _viewModel.PositionSeconds);

        for (var i = 0; i < 20; i++)
        {
            _viewModel.ChangeTempo(-5);
            _viewModel.ChangeVolume(1);
        }

        Assert.Equal(50, _viewModel.TempoPercent);
        Assert.Equal(0.5, _player.Tempo);
        Assert.Equal(10, _viewModel.VolumeDb);
        _viewModel.ChangeTempo(5);
        Assert.Equal(55, _viewModel.TempoPercent);
    }

    private void PlayAt(double seconds)
    {
        _player.State = _player.State with { Position = TimeSpan.FromSeconds(seconds) };
        _viewModel.Tick();
    }

    [Fact]
    public async Task SetsMarkersWhereItPlaysAndSavesThem()
    {
        await _viewModel.OpenAsync(File());

        PlayAt(30);
        _viewModel.AddMarkerCommand.Execute(null);
        PlayAt(12.345);
        _viewModel.AddMarker();
        Assert.Equal([12_345, 30_000], _viewModel.Sections.Markers);
        _viewModel.AddMarkerAt(45.5); // Doppeltipp in die Wellenform
        await _viewModel.FlushAsync();

        Assert.Equal([12_345, 30_000, 45_500], _viewModel.Sections.Markers);
        Assert.Equal([0, 12_345, 30_000, 45_500], ReadSettings("Blues - Playalong.mp3").Sections?.Select(section => section.StartMs));
    }

    [Fact]
    public async Task ASelectedSectionLimitsTheControls()
    {
        await _viewModel.OpenAsync(File());
        PlayAt(30);
        _viewModel.AddMarker();
        PlayAt(60);
        _viewModel.AddMarker();
        PlayAt(100);
        _player.Calls.Clear();

        _viewModel.TapSection(1);

        Assert.Equal(1, _viewModel.Sections.Selected);
        Assert.False(_viewModel.IsWholePieceSelected);
        Assert.Equal(["range 30-60", "seek 30"], _player.Calls); // die Stelle lag außerhalb
        _viewModel.SeekBy(PlayerViewModel.SeekSeconds * 10);
        Assert.Equal(60, _viewModel.PositionSeconds);
        _viewModel.SeekBy(-PlayerViewModel.SeekSeconds * 10);
        Assert.Equal(30, _viewModel.PositionSeconds);
        PlayAt(45);
        _viewModel.ToStart();
        Assert.Equal(30, _viewModel.PositionSeconds);
        Assert.Equal("0:30", _viewModel.PositionText); // Zeiten im ganzen Stück

        _viewModel.TapSection(1);
        Assert.True(_viewModel.IsWholePieceSelected);
        Assert.Equal("range 0-end", _player.Calls[^1]);
    }

    [Fact]
    public async Task PagesThroughTheSectionsWithTheWholePieceFirst()
    {
        await _viewModel.OpenAsync(File());
        PlayAt(30);
        _viewModel.AddMarker();

        _viewModel.NextSection();
        Assert.Equal(0, _viewModel.Sections.Selected);
        _viewModel.NextSection();
        _viewModel.NextSection();
        Assert.Equal(1, _viewModel.Sections.Selected);
        _viewModel.PreviousSection();
        _viewModel.PreviousSection();
        Assert.Null(_viewModel.Sections.Selected);
        _viewModel.PreviousSection();
        Assert.Null(_viewModel.Sections.Selected);

        _viewModel.SelectWholePieceCommand.Execute(null);
        Assert.True(_viewModel.IsWholePieceSelected);
    }

    [Fact]
    public async Task DeletesTheTappedMarker()
    {
        await _viewModel.OpenAsync(File());
        PlayAt(30);
        _viewModel.AddMarker();
        PlayAt(60);
        _viewModel.AddMarker();

        _viewModel.DeleteMarker();
        Assert.Equal(2, _viewModel.Sections.Markers.Count); // ohne angetippten Marker passiert nichts

        _viewModel.TapMarker(1);
        Assert.Equal(2, _viewModel.Sections.Selected); // der Abschnitt, der am Marker beginnt
        Assert.Equal(60, _viewModel.PositionSeconds);
        _viewModel.TapMarker(1);
        Assert.False(_viewModel.HasSelectedMarker);
        Assert.Equal(2, _viewModel.Sections.Selected);

        _viewModel.TapMarker(0);
        Assert.True(_viewModel.HasSelectedMarker);
        Assert.Equal(1, _viewModel.Sections.Selected);
        _viewModel.DeleteMarkerCommand.Execute(null);

        Assert.Equal([60_000], _viewModel.Sections.Markers);
        Assert.False(_viewModel.HasSelectedMarker);
        Assert.Equal(0, _viewModel.Sections.Selected); // zusammengelegt mit dem Abschnitt davor
    }

    [Fact]
    public async Task MovesAMarkerWithTheMagnifierAndSavesOnRelease()
    {
        await _viewModel.OpenAsync(File());
        PlayAt(30);
        _viewModel.AddMarker();
        await _viewModel.FlushAsync();

        // 30 s von 3 min: Der Marker steht bei einem Sechstel, in der Lupe also auch, 0,5 s nach ihrem Anfang.
        _viewModel.BeginMoveMarker(0);
        Assert.Equal(29.5, _viewModel.MagnifierStart, 6);
        _viewModel.MoveMarker(30.25);
        await _viewModel.FlushAsync();
        Assert.Equal(29.5, _viewModel.MagnifierStart, 6);
        Assert.Equal([30_250], _viewModel.Sections.Markers);

        // Über den Rand der Lupe hinaus scrollt sie mit.
        _viewModel.MoveMarker(35);
        Assert.Equal(32, _viewModel.MagnifierStart, 6);
        _viewModel.MoveMarker(28);
        Assert.Equal(28, _viewModel.MagnifierStart, 6);
        _viewModel.MoveMarker(30.25);
        Assert.Equal(28, _viewModel.MagnifierStart, 6);
        Assert.Equal(30_000, ReadSettings("Blues - Playalong.mp3").Sections?[1].StartMs);

        _viewModel.EndMoveMarker();
        await _viewModel.FlushAsync();

        Assert.True(double.IsNaN(_viewModel.MagnifierStart));
        Assert.Equal(30_250, ReadSettings("Blues - Playalong.mp3").Sections?[1].StartMs);
    }

    [Fact]
    public async Task SwitchesTheLoopAndSavesIt()
    {
        await _viewModel.OpenAsync(File());

        _viewModel.ToggleLoopCommand.Execute(null);
        await _viewModel.FlushAsync();

        Assert.True(_viewModel.IsLooping);
        Assert.True(_player.Loop);
        Assert.True(ReadSettings("Blues - Playalong.mp3").Loop);

        _viewModel.ToggleLoop();
        await _viewModel.FlushAsync();

        Assert.False(_player.Loop);
        Assert.True(ReadSettings("Blues - Playalong.mp3").IsDefault);
    }

    [Fact]
    public async Task RestoresTheLoopPerFile()
    {
        WriteSidecar("Blues - Playalong.mp3", FileSettings.Default.WithLoop(true));

        await _viewModel.OpenAsync(File());
        Assert.True(_viewModel.IsLooping);
        Assert.True(_player.Loop);

        await _viewModel.OpenAsync(File("Blues - Demo.mp3"));
        Assert.False(_viewModel.IsLooping);
        Assert.False(_player.Loop);
    }

    [Fact]
    public async Task RestoresTheSectionsAndStartsAtTheSelectedOne()
    {
        var sections = PracticeSections.None.AddMarker(30_000, null).AddMarker(60_000, null).Select(1);
        WriteSidecar("Blues - Playalong.mp3", FileSettings.Default.WithSections(sections));

        await _viewModel.OpenAsync(File());

        Assert.Equal([30_000, 60_000], _viewModel.Sections.Markers);
        Assert.Equal(1, _viewModel.Sections.Selected);
        Assert.Contains("range 30-60", _player.Calls);
        Assert.Equal(30, _viewModel.PositionSeconds);
    }

    [Fact]
    public async Task ShowsTheWaveformOnceItIsReady()
    {
        await _viewModel.OpenAsync(File());
        Assert.Null(_viewModel.Waveform);

        var waveform = new WaveformPeaksBuilder(1, 48000, 48000).Build();
        _player.State = _player.State with { Waveform = waveform };
        _viewModel.Tick();
        Assert.Same(waveform, _viewModel.Waveform);

        await _viewModel.CloseAsync();
        Assert.Null(_viewModel.Waveform);
    }

    [Fact]
    public void IgnoresStepsBeforeAFileIsLoaded()
    {
        _viewModel.SeekBy(5);
        _viewModel.ChangeTempo(5);
        _viewModel.ChangeVolume(1);

        Assert.Equal(100, _viewModel.TempoPercent);
        Assert.Equal(0, _viewModel.VolumeDb);
        Assert.Empty(_player.Calls);
    }

    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(65.4, "1:05")]
    [InlineData(600, "10:00")]
    [InlineData(3725, "1:02:05")]
    public void FormatsTimes(double seconds, string expected) =>
        Assert.Equal(expected, PlayerViewModel.FormatTime(TimeSpan.FromSeconds(seconds)));

    [Fact]
    public void ShowsNothingBeforeAFileIsChosen()
    {
        _viewModel.Tick();
        _viewModel.PlayPauseCommand.Execute(null);

        Assert.False(_viewModel.HasFile);
        Assert.Empty(_player.Calls);
        Assert.Equal(default(PlayerState), _player.State);
    }

    private static readonly PieceAnalysis Analysis = new(new PieceKey(7, false), new PieceKey(4, true), 132, 20);

    [Fact]
    public async Task DetectsKeyAndTempoOnceAndRemembersThemWithoutASidecar()
    {
        _directory.Create("Blues - Playalong.mp3");
        await _viewModel.OpenAsync(File());
        Assert.True(_player.Analyzes);
        Assert.Equal("Key –", _viewModel.KeyTempo.KeyText);

        _player.State = _player.State with { Analysis = Analysis };
        _viewModel.Tick();
        await _viewModel.FlushAsync();

        Assert.Equal("G major", _viewModel.KeyTempo.KeyText);
        Assert.Equal("132 BPM", _viewModel.KeyTempo.BpmText);
        Assert.False(System.IO.File.Exists(SidecarPath));

        await _viewModel.CloseAsync();
        Assert.Null(_viewModel.KeyTempo.Key);

        await _viewModel.OpenAsync(File());
        Assert.False(_player.Analyzes);
        Assert.Equal("G major", _viewModel.KeyTempo.KeyText);
    }

    [Fact]
    public async Task ACorrectionGoesToTheSidecarAndWinsOverTheDetection()
    {
        await _viewModel.OpenAsync(File());
        _player.State = _player.State with { Analysis = Analysis };
        _viewModel.Tick();

        _viewModel.KeyTempo.UseKeyCommand.Execute(_viewModel.KeyTempo.Suggestions[0]);
        _viewModel.KeyTempo.HalveCommand.Execute(null);
        await _viewModel.FlushAsync();

        Assert.Equal("Em", ReadSettings("Blues - Playalong.mp3").Key);
        Assert.Equal(66, ReadSettings("Blues - Playalong.mp3").Bpm);

        await _viewModel.OpenAsync(File());
        Assert.Equal("E minor", _viewModel.KeyTempo.KeyText);
        Assert.False(_viewModel.KeyTempo.IsKeyPale);
        Assert.Equal(66, _viewModel.KeyTempo.Bpm);
    }

    [Fact]
    public async Task TransposesPerFileAndKeepsItInTheSidecar()
    {
        await _viewModel.OpenAsync(File());
        _viewModel.Transpose.DownCommand.Execute(null);
        _viewModel.Transpose.DownCommand.Execute(null);
        Assert.Equal(-2, _player.Pitch);

        await _viewModel.OpenAsync(File("Blues - Demo.mp3"));
        Assert.Equal(0, _player.Pitch);

        await _viewModel.OpenAsync(File()); // ohne zu warten: Öffnen schreibt erst die letzte Änderung

        Assert.Equal(-2, ReadSettings("Blues - Playalong.mp3").Transpose);
        Assert.Equal(-2, _viewModel.Transpose.Semitones);
        Assert.Equal(-2, _player.Pitch);
    }

    [Fact]
    public async Task EveryInstrumentHasItsOwnSettingsButSharesKeyAndBpm()
    {
        WriteSidecar("Blues - Playalong.mp3", FileSettings.Default.WithTempo(0.8).WithBpm(96));
        _scope.Instrument = "klavier";
        await _viewModel.OpenAsync(File());
        Assert.Equal(100, _viewModel.TempoPercent);
        Assert.Equal(96, _viewModel.KeyTempo.Bpm);

        _viewModel.TempoPercent = 70;
        await _viewModel.CloseAsync();
        var saved = ReadSettings("Blues - Playalong.mp3");
        Assert.Equal(0.8, saved.For(null).Tempo);
        Assert.Equal(0.7, saved.For("klavier").Tempo);
        Assert.Equal(96, saved.For("klavier").Bpm);

        _scope.Instrument = null;
        await _viewModel.OpenAsync(File());
        Assert.Equal(80, _viewModel.TempoPercent);
    }
}
