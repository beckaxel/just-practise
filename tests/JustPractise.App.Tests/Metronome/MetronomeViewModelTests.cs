using System.Globalization;
using JustPractise.App.Localization;
using JustPractise.App.Metronome;
using JustPractise.Audio.Graph;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Metronome;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Tests.Metronome;

public sealed class MetronomeViewModelTests : IAsyncDisposable
{
    private static readonly Translator German = new(TranslationCatalog.Load(null), "de", CultureInfo.GetCultureInfo("de-DE"));

    private readonly TemporaryDirectory _directory = new();
    private readonly FakeMetronome _metronome = new();
    private readonly List<DataFileKeeper<AppSettings>> _settings = [];

    /// <summary>Erst warten, bis die Einstellungen im Hintergrund geschrieben sind, dann den Ordner löschen.</summary>
    public async ValueTask DisposeAsync()
    {
        foreach (var settings in _settings)
        {
            await settings.FlushAsync();
        }

        _directory.Dispose();
    }

    private DataFileStore<AppSettings> Store() => new(_directory.File("settings.json"), AppDataFiles.Settings);

    private DataFileKeeper<AppSettings> Settings(AppSettings? value = null)
    {
        if (value is not null)
        {
            var store = Store();
            store.Load();
            store.TrySave(value);
        }

        var settings = new DataFileKeeper<AppSettings>(Store());
        _settings.Add(settings);
        return settings;
    }

    private static AppSettings Saved(int bpm, Meter meter, double volumeDb) => new()
    {
        Metronome = new MetronomeSettings { Current = MetronomeSetup.Default.WithBpm(bpm).WithMeter(meter) }.WithVolumeDb(volumeDb),
    };

    [Fact]
    public async Task KeepsThreeVolumesAndResetsThemTogether()
    {
        var settings = Settings();
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German);
        Assert.Equal((4.0, 0.0, -6.0), (viewModel.AccentVolumeDb, viewModel.VolumeDb, viewModel.SubdivisionVolumeDb));
        Assert.Equal((4.0, 0.0, -6.0), (_metronome.AccentVolumeDb, _metronome.VolumeDb, _metronome.SubdivisionVolumeDb));
        Assert.False(viewModel.HasSubdivisions);

        viewModel.AccentVolumeDb = 8;
        viewModel.SubdivisionVolumeDb = -12.5;
        await settings.FlushAsync();

        Assert.Equal((8.0, -12.5), (_metronome.AccentVolumeDb, _metronome.SubdivisionVolumeDb));
        Assert.Equal((8.0, -12.5), (settings.Value.Metronome.AccentVolumeDb, settings.Value.Metronome.SubdivisionVolumeDb));

        viewModel.ResetVolumeCommand.Execute(null);
        await settings.FlushAsync();

        Assert.Equal((4.0, 0.0, -6.0), (viewModel.AccentVolumeDb, viewModel.VolumeDb, viewModel.SubdivisionVolumeDb));
        Assert.True(settings.Value.Metronome.IsDefault);
    }

    [Fact]
    public void KeepsTheOrderOfHandEditedVolumes()
    {
        var saved = new AppSettings
        {
            Metronome = new MetronomeSettings { VolumeDb = 2, AccentVolumeDb = -5, SubdivisionVolumeDb = 6 },
        };

        var viewModel = new MetronomeViewModel(_metronome, Settings(saved), TimeProvider.System, German);

        Assert.Equal((2.0, 2.0, 2.0), (viewModel.AccentVolumeDb, viewModel.VolumeDb, viewModel.SubdivisionVolumeDb));
    }

    [Fact]
    public async Task SwingsGentlyWhenSwitchedOnAndRestoresIt()
    {
        var settings = Settings();
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German);
        Assert.False(viewModel.CanSwing);
        viewModel.SubdivisionValue = 2;
        Assert.True(viewModel.CanSwing);
        Assert.False(viewModel.IsSwinging);
        Assert.Equal(0.5, _metronome.Swing);

        viewModel.IsSwinging = true;
        Assert.Equal(60, viewModel.SwingPercent);
        Assert.Equal(0.6, _metronome.Swing, 6);

        viewModel.SwingPercent = 67;
        await settings.FlushAsync();
        Assert.Equal(0.67, _metronome.Swing, 6);
        Assert.True(settings.Value.Metronome.Current.Swing);
        Assert.Equal(67, settings.Value.Metronome.Current.SwingPercent);

        var restored = new MetronomeViewModel(new FakeMetronome(), Settings(), TimeProvider.System, German);
        Assert.True(restored.IsSwinging);
        Assert.Equal(67, restored.SwingPercent);

        viewModel.ResetSwingCommand.Execute(null);
        viewModel.IsSwinging = false;
        await settings.FlushAsync();
        Assert.Equal(0.5, _metronome.Swing);
        Assert.Null(settings.Value.Metronome.Current.Swing);
        Assert.Null(settings.Value.Metronome.Current.SwingPercent);
        viewModel.SubdivisionValue = 4;
        Assert.True(viewModel.CanSwing);
        viewModel.SubdivisionValue = 3;
        Assert.False(viewModel.CanSwing);
    }

    [Fact]
    public async Task SwitchesTheAccentOfTheOneAndRestoresIt()
    {
        var settings = Settings();
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German);
        Assert.True(viewModel.AccentFirst);
        Assert.True(viewModel.Beats[0].IsAccent);

        viewModel.AccentFirst = false;
        await settings.FlushAsync();

        Assert.False(_metronome.AccentFirst);
        Assert.False(viewModel.Beats[0].IsAccent);
        Assert.False(settings.Value.Metronome.Current.AccentFirst);

        var restored = new MetronomeViewModel(new FakeMetronome(), Settings(), TimeProvider.System, German);
        Assert.False(restored.AccentFirst);
        Assert.All(restored.Beats, beat => Assert.False(beat.IsAccent));

        viewModel.AccentFirst = true;
        viewModel.MoreBeatsCommand.Execute(null);
        await settings.FlushAsync();
        Assert.True(viewModel.Beats[0].IsAccent);
        Assert.Null(settings.Value.Metronome.Current.AccentFirst);
    }

    [Fact]
    public async Task ChoosesTheSubdivisionAndRestoresIt()
    {
        var settings = Settings();
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German);
        Assert.Equal(1, viewModel.Subdivisions);
        Assert.Equal("ohne", viewModel.SubdivisionName);

        viewModel.SubdivisionValue = 3;
        await settings.FlushAsync();

        Assert.Equal(3, viewModel.Subdivisions);
        Assert.Equal(3, _metronome.Subdivisions);
        Assert.Equal("Triolen", viewModel.SubdivisionName);
        Assert.Equal(3, settings.Value.Metronome.Current.Subdivisions);

        var restored = new MetronomeViewModel(new FakeMetronome(), Settings(), TimeProvider.System, German);
        Assert.Equal(3, restored.Subdivisions);

        viewModel.SubdivisionValue = 0.6; // auf den nächsten Schritt, höchstens bis 1
        await settings.FlushAsync();
        Assert.Null(settings.Value.Metronome.Current.Subdivisions);
    }

    [Fact]
    public async Task RaisesTheTempoEveryFewBarsWhileRunning()
    {
        var settings = Settings();
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German) { IsTrainerOn = true };
        Assert.Equal((4, 4), (viewModel.TrainerBars, viewModel.TrainerStepBpm));
        viewModel.StartStopCommand.Execute(null);

        void PlayBars(int bars, int startBeat)
        {
            for (var beat = startBeat; beat < startBeat + (bars * 4); beat++)
            {
                _metronome.LastBeat = new BeatInfo(beat * 1000L, beat % 4);
                viewModel.Tick();
            }
        }

        PlayBars(4, 0);
        Assert.Equal(120, viewModel.Bpm);
        PlayBars(1, 16); // die Eins von Takt 5
        Assert.Equal(124, viewModel.Bpm);
        Assert.Equal(124, _metronome.Bpm);

        viewModel.FewerTrainerBarsCommand.Execute(null);
        viewModel.LargerTrainerStepCommand.Execute(null);
        await settings.FlushAsync();
        Assert.True(settings.Value.Metronome.Current.Trainer);
        Assert.Equal((3, 5), (settings.Value.Metronome.Current.TrainerBars, settings.Value.Metronome.Current.TrainerStepBpm));

        var restored = new MetronomeViewModel(new FakeMetronome(), Settings(), TimeProvider.System, German);
        Assert.True(restored.IsTrainerOn);
        Assert.Equal((3, 5), (restored.TrainerBars, restored.TrainerStepBpm));
    }

    [Fact]
    public void LeavesTheTempoAloneWithoutTrainer()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German);
        viewModel.StartStopCommand.Execute(null);

        for (var beat = 0; beat < 40; beat++)
        {
            _metronome.LastBeat = new BeatInfo(beat * 1000L, beat % 4);
            viewModel.Tick();
        }

        Assert.Equal(120, viewModel.Bpm);
    }

    [Fact]
    public void AddsSwingToTheCaptionOnlyWhileItIsHeard()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German) { IsSwinging = true };
        Assert.Equal("Allegro", viewModel.TempoCaption); // ohne Achtel kein Swing

        viewModel.SubdivisionValue = 2;
        Assert.Equal("Allegro · Swing", viewModel.TempoCaption);

        viewModel.IsSwinging = false;
        Assert.Equal("Allegro", viewModel.TempoCaption);
    }

    [Fact]
    public async Task ChoosesASoundPreviewsItAndRestoresIt()
    {
        var settings = Settings();
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German);
        Assert.Equal((ClickSet.Click, "Klick", 0), (viewModel.Sound, viewModel.SoundName, _metronome.Previews));

        viewModel.SoundValue = 2;
        await settings.FlushAsync();

        Assert.Equal((ClickSet.Woodblock, "Holzblock"), (viewModel.Sound, viewModel.SoundName));
        Assert.Equal((ClickSet.Woodblock, 1), (_metronome.Sound, _metronome.Previews));
        Assert.Equal("woodblock", settings.Value.Metronome.Sound);

        var other = new FakeMetronome();
        var restored = new MetronomeViewModel(other, Settings(), TimeProvider.System, German);
        Assert.Equal((ClickSet.Woodblock, ClickSet.Woodblock, 0), (restored.Sound, other.Sound, other.Previews));

        viewModel.SoundValue = 5;
        viewModel.SoundValue = 99;
        await settings.FlushAsync();
        Assert.Equal((ClickSet.Mechanical, "hiHat"), (viewModel.Sound, AppSettingsSoundAfter(ClickSet.HiHat)));
        viewModel.SoundValue = 1;
        await settings.FlushAsync();
        Assert.Null(settings.Value.Metronome.Sound);
    }

    private static string? AppSettingsSoundAfter(ClickSet set) => MetronomeSettings.Default.WithSound(set).Sound;

    [Fact]
    public void NamesTheTempoInItalian()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German);
        Assert.Equal("Allegro", viewModel.TempoName);

        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        viewModel.Bpm = 90;

        Assert.Equal("Andante", viewModel.TempoName);
        Assert.Contains(nameof(MetronomeViewModel.TempoName), changed);
    }

    [Fact]
    public async Task TapsTheTempoAndSavesIt()
    {
        var time = new ManualTime();
        var settings = Settings();
        var viewModel = new MetronomeViewModel(_metronome, settings, time, German);

        viewModel.TapCommand.Execute(null);
        Assert.Equal(120, viewModel.Bpm); // ein Tipp allein ändert nichts
        foreach (var _ in Enumerable.Range(0, 3))
        {
            time.Advance(TimeSpan.FromSeconds(0.6));
            viewModel.Tap();
        }

        await settings.FlushAsync();
        Assert.Equal(100, viewModel.Bpm);
        Assert.Equal(100, _metronome.Bpm);
        Assert.Equal(100, settings.Value.Metronome.Current.EffectiveBpm);
    }

    [Fact]
    public async Task StartsWithDefaultsWithoutWritingSettings()
    {
        var settings = Settings();
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German);
        await settings.FlushAsync();

        Assert.Equal(120, viewModel.Bpm);
        Assert.Equal(Meter.FourFour, viewModel.Meter);
        Assert.True(viewModel.TempoPresets.Single(choice => choice.Value == 120).IsSelected);
        Assert.Equal(0, viewModel.VolumeDb);
        Assert.Equal(4, viewModel.Beats.Count);
        Assert.Equal((120, Meter.FourFour, 0.0), (_metronome.Bpm, _metronome.Meter, _metronome.VolumeDb));
        Assert.False(viewModel.IsRunning);
        Assert.False(File.Exists(Store().Path));
    }

    [Fact]
    public void RestoresTheLastSetting()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(Saved(92, Meter.ThreeFour, -4)), TimeProvider.System, German);

        Assert.Equal(92, viewModel.Bpm);
        Assert.Equal(Meter.ThreeFour, viewModel.Meter);
        Assert.Equal(-4, viewModel.VolumeDb);
        Assert.Equal(3, viewModel.Beats.Count);
        Assert.Equal((92, Meter.ThreeFour, -4.0), (_metronome.Bpm, _metronome.Meter, _metronome.VolumeDb));
    }

    [Fact]
    public async Task SavesTempoMeterAndVolume()
    {
        var settings = Settings();
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German);

        viewModel.Bpm = 100;
        viewModel.FewerBeatsCommand.Execute(null);
        viewModel.VolumeDb = -6;
        await settings.FlushAsync();

        Assert.Equal((100, Meter.ThreeFour, -6.0), (_metronome.Bpm, _metronome.Meter, _metronome.VolumeDb));
        var saved = Store().Load().Value.Metronome;
        Assert.Equal(100, saved.Current.EffectiveBpm);
        Assert.Equal(Meter.ThreeFour, saved.Current.EffectiveMeter);
        Assert.Equal(-6, saved.EffectiveVolumeDb);
    }

    [Theory]
    [InlineData(10, 30)]
    [InlineData(400, 250)]
    public void LimitsTheTempo(int input, int expected)
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German);

        viewModel.BpmInput = input;

        Assert.Equal(expected, viewModel.Bpm);
        Assert.Equal(expected, _metronome.Bpm);
    }

    [Fact]
    public void ChangesTheTempoInStepsWithinTheLimits()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German);

        viewModel.ChangeTempo(10);
        Assert.Equal(130, _metronome.Bpm);
        viewModel.ChangeTempo(-1);
        Assert.Equal(129, viewModel.Bpm);
        viewModel.ChangeTempo(500);
        Assert.Equal(250, viewModel.Bpm);
    }

    [Fact]
    public void KeepsTheTempoWhenTheInputIsCleared()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German);

        viewModel.BpmInput = null;

        Assert.Equal(120, viewModel.Bpm);
        Assert.Equal(120m, viewModel.BpmInput);
    }

    [Fact]
    public void StartsStopsAndLightsTheCurrentBeat()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German);

        viewModel.StartStopCommand.Execute(null);
        _metronome.LastBeat = new BeatInfo(48000, 2);
        viewModel.Tick();

        Assert.True(viewModel.IsRunning);
        Assert.Equal([false, false, true, false], viewModel.Beats.Select(beat => beat.IsCurrent));

        viewModel.StartStopCommand.Execute(null);

        Assert.False(viewModel.IsRunning);
        Assert.DoesNotContain(viewModel.Beats, beat => beat.IsCurrent);
    }

    [Fact]
    public void ShowsThreeBeatsWithTheFirstAccentedAfterSwitchingTheMeter()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German);

        viewModel.FewerBeatsCommand.Execute(null);

        Assert.Equal(Meter.ThreeFour, viewModel.Meter);
        Assert.Equal([true, false, false], viewModel.Beats.Select(beat => beat.IsAccent));
    }

    [Fact]
    public async Task SetsTheBeatsPerBarAndRemembersThem()
    {
        var settings = Settings();
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German);

        for (var i = 0; i < 3; i++)
        {
            viewModel.MoreBeatsCommand.Execute(null);
        }

        Assert.Equal(7, viewModel.Meter.Beats);
        Assert.Equal(7, _metronome.Meter.Beats);
        Assert.Equal(7, viewModel.Beats.Count);
        Assert.Equal([true, false, false, false, false, false, false], viewModel.Beats.Select(beat => beat.IsAccent));
        await settings.FlushAsync();
        Assert.Equal(7, new MetronomeViewModel(new FakeMetronome(), Settings(), TimeProvider.System, German).Meter.Beats);
    }

    [Fact]
    public void TakesOnlyTheBeatsOfASavedMeter()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(Saved(120, new Meter(6, 8), 0)), TimeProvider.System, German);

        Assert.Equal(new Meter(6, 4), viewModel.Meter);
        Assert.Equal(6, viewModel.Beats.Count);
    }

    [Fact]
    public void KeepsTheBeatsPerBarWithinOneToSixteen()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(Saved(120, new Meter(2, 4), 0)), TimeProvider.System, German);

        for (var i = 0; i < 5; i++)
        {
            viewModel.FewerBeatsCommand.Execute(null);
        }

        Assert.Equal(new Meter(1, 4), viewModel.Meter);
        for (var i = 0; i < 30; i++)
        {
            viewModel.MoreBeatsCommand.Execute(null);
        }

        Assert.Equal(new Meter(16, 4), viewModel.Meter);
    }

    [Fact]
    public void ChoosesATempoPreset()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German);

        viewModel.UseTempoPresetCommand.Execute(viewModel.TempoPresets.Single(choice => choice.Value == 60));

        Assert.Equal(60, viewModel.Bpm);
        Assert.Equal(60, _metronome.Bpm);
        Assert.Equal([40, 60, 80, 100, 120, 140, 160, 180, 200], viewModel.TempoPresets.Select(choice => choice.Value));
        Assert.True(viewModel.TempoPresets[1].IsSelected);
        Assert.False(viewModel.TempoPresets[4].IsSelected);

        viewModel.Bpm = 61;
        Assert.DoesNotContain(viewModel.TempoPresets, choice => choice.IsSelected);
    }

    [Fact]
    public async Task ResetsTheVolume()
    {
        var settings = Settings(Saved(120, Meter.FourFour, -4));
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German);

        viewModel.ResetVolumeCommand.Execute(null);
        await settings.FlushAsync();

        Assert.Equal(0, _metronome.VolumeDb);
        Assert.True(Store().Load().Value.Metronome.IsDefault);
    }
}
