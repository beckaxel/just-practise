using JustPractise.App.Instruments;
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
    private readonly InstrumentScope _scope = new();
    private static readonly Translator German = new(TranslationCatalog.Load(null), "de", CultureInfo.GetCultureInfo("de-DE"));

    private readonly TemporaryDirectory _directory = new();
    private readonly FakeClickFilePicker _picker = new();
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
    public void QuickChoiceSetsSwing()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German, _picker, _scope);
        viewModel.SubdivisionValue = 2;
        viewModel.IsSwinging = true;

        viewModel.UseSwingCommand.Execute(viewModel.SwingChoices.Single(choice => choice.Percent == 67));

        Assert.Equal(("67 %", 0.67), (viewModel.SwingText, Math.Round(_metronome.Swing, 6)));
        Assert.Equal(67, Assert.Single(viewModel.SwingChoices, choice => choice.IsSelected).Percent);
    }

    [Fact]
    public void TempoNamesSetTheirMiddleTempo()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German, _picker, _scope) { Bpm = 100 };
        viewModel.FasterNameCommand.Execute(null);
        Assert.Equal(("Moderato", 114), (viewModel.TempoName, viewModel.Bpm));
        viewModel.SlowerNameCommand.Execute(null);
        Assert.Equal(("Andante", 92), (viewModel.TempoName, viewModel.Bpm));

        viewModel.UseTempoNameCommand.Execute(viewModel.TempoNameChoices[^1]);
        Assert.Equal("Prestissimo", Assert.Single(viewModel.TempoNameChoices, choice => choice.IsSelected).Name);
        viewModel.Bpm = 240;
        viewModel.FasterNameCommand.Execute(null);
        Assert.Equal(240, viewModel.Bpm); // schneller geht es nicht
    }

    [Fact]
    public void QuickChoicesSetBeatsTempoAndSubdivision()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German, _picker, _scope);
        Assert.Equal([2, 3, 4, 6, 8, 16], viewModel.BeatChoices.Select(choice => choice.Value));
        Assert.Equal([1, 2, 3, 4, 5, 6], viewModel.SubdivisionChoices.Select(choice => choice.Value));

        viewModel.UseBeatsCommand.Execute(viewModel.BeatChoices[3]);
        viewModel.UseTempoPresetCommand.Execute(viewModel.TempoPresets[2]);
        viewModel.UseSubdivisionCommand.Execute(viewModel.SubdivisionChoices[2]);

        Assert.Equal((6, 80, 3), (viewModel.Meter.Beats, viewModel.Bpm, viewModel.Subdivisions));
        Assert.Equal(6, viewModel.Beats.Count);
        Assert.Equal(6, Assert.Single(viewModel.BeatChoices, choice => choice.IsSelected).Value);
        Assert.Equal("Triolen", Assert.Single(viewModel.SubdivisionChoices, choice => choice.IsSelected).Name);
    }

    [Fact]
    public async Task KeepsThreeVolumesAndResetsThemTogether()
    {
        var settings = Settings();
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German, _picker, _scope);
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

        var viewModel = new MetronomeViewModel(_metronome, Settings(saved), TimeProvider.System, German, _picker, _scope);

        Assert.Equal((2.0, 2.0, 2.0), (viewModel.AccentVolumeDb, viewModel.VolumeDb, viewModel.SubdivisionVolumeDb));
    }

    [Fact]
    public async Task SwingsGentlyWhenSwitchedOnAndRestoresIt()
    {
        var settings = Settings();
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German, _picker, _scope);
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

        var restored = new MetronomeViewModel(new FakeMetronome(), Settings(), TimeProvider.System, German, _picker, _scope);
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
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German, _picker, _scope);
        Assert.True(viewModel.AccentFirst);
        Assert.True(viewModel.Beats[0].IsAccent);

        viewModel.AccentFirst = false;
        await settings.FlushAsync();

        Assert.False(_metronome.Accents.Contains(0));
        Assert.False(viewModel.Beats[0].IsAccent);
        Assert.False(settings.Value.Metronome.Current.AccentFirst);

        var restored = new MetronomeViewModel(new FakeMetronome(), Settings(), TimeProvider.System, German, _picker, _scope);
        Assert.False(restored.AccentFirst);
        Assert.All(restored.Beats, beat => Assert.False(beat.IsAccent));

        viewModel.AccentFirst = true;
        viewModel.MoreBeatsCommand.Execute(null);
        await settings.FlushAsync();
        Assert.True(viewModel.Beats[0].IsAccent);
        Assert.Null(settings.Value.Metronome.Current.AccentFirst);
    }

    [Fact]
    public async Task AccentsAnyBeatByTappingItAndRestoresIt()
    {
        var settings = Settings();
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German, _picker, _scope);

        viewModel.ToggleAccentCommand.Execute(viewModel.Beats[2]);
        viewModel.ToggleAccentCommand.Execute(viewModel.Beats[0]);
        await settings.FlushAsync();

        Assert.Equal([false, false, true, false], viewModel.Beats.Select(beat => beat.IsAccent));
        Assert.Equal(new BeatAccents(0b100), _metronome.Accents);
        Assert.False(viewModel.AccentFirst);
        Assert.True(viewModel.HasAccents);
        Assert.Equal([3], settings.Value.Metronome.Current.Accents);

        var restored = new MetronomeViewModel(new FakeMetronome(), Settings(), TimeProvider.System, German, _picker, _scope);
        Assert.Equal([false, false, true, false], restored.Beats.Select(beat => beat.IsAccent));

        // In einem kürzeren Takt fehlt der Schlag, danach ist er wieder betont.
        viewModel.FewerBeatsCommand.Execute(null);
        viewModel.FewerBeatsCommand.Execute(null);
        Assert.False(viewModel.HasAccents);
        viewModel.MoreBeatsCommand.Execute(null);
        Assert.True(viewModel.Beats[2].IsAccent);

        viewModel.ToggleAccentCommand.Execute(viewModel.Beats[2]);
        viewModel.ToggleAccentCommand.Execute(viewModel.Beats[0]);
        await settings.FlushAsync();
        Assert.Null(settings.Value.Metronome.Current.Accents);
        Assert.Null(settings.Value.Metronome.Current.AccentFirst);
    }

    [Fact]
    public async Task ChoosesTheSubdivisionAndRestoresIt()
    {
        var settings = Settings();
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German, _picker, _scope);
        Assert.Equal(1, viewModel.Subdivisions);
        Assert.Equal("ohne", viewModel.SubdivisionName);

        viewModel.SubdivisionValue = 3;
        await settings.FlushAsync();

        Assert.Equal(3, viewModel.Subdivisions);
        Assert.Equal(3, _metronome.Subdivisions);
        Assert.Equal("Triolen", viewModel.SubdivisionName);
        Assert.Equal(3, settings.Value.Metronome.Current.Subdivisions);

        var restored = new MetronomeViewModel(new FakeMetronome(), Settings(), TimeProvider.System, German, _picker, _scope);
        Assert.Equal(3, restored.Subdivisions);

        viewModel.SubdivisionValue = 0.6; // auf den nächsten Schritt, höchstens bis 1
        await settings.FlushAsync();
        Assert.Null(settings.Value.Metronome.Current.Subdivisions);
    }

    [Fact]
    public async Task RaisesTheTempoEveryFewBarsWhileRunning()
    {
        var settings = Settings();
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German, _picker, _scope) { IsTrainerOn = true };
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

        var restored = new MetronomeViewModel(new FakeMetronome(), Settings(), TimeProvider.System, German, _picker, _scope);
        Assert.True(restored.IsTrainerOn);
        Assert.Equal((3, 5), (restored.TrainerBars, restored.TrainerStepBpm));
    }

    [Fact]
    public void LeavesTheTempoAloneWithoutTrainer()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German, _picker, _scope);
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
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German, _picker, _scope) { IsSwinging = true };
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
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German, _picker, _scope);
        Assert.Equal((ClickSet.Click, "Klick", 0), (viewModel.Sound, viewModel.SoundName, _metronome.Previews));

        viewModel.SoundValue = 2;
        await settings.FlushAsync();

        Assert.Equal((ClickSet.Woodblock, "Holzblock"), (viewModel.Sound, viewModel.SoundName));
        Assert.Equal((ClickSet.Woodblock, 1), (_metronome.Sound, _metronome.Previews));
        Assert.Equal("woodblock", settings.Value.Metronome.Sound);

        var other = new FakeMetronome();
        var restored = new MetronomeViewModel(other, Settings(), TimeProvider.System, German, _picker, _scope);
        Assert.Equal((ClickSet.Woodblock, ClickSet.Woodblock, 0), (restored.Sound, other.Sound, other.Previews));

        viewModel.SoundValue = 5;
        viewModel.SoundValue = 99;
        await settings.FlushAsync();
        Assert.Equal((ClickSet.Custom, "hiHat"), (viewModel.Sound, AppSettingsSoundAfter(ClickSet.HiHat))); // höchstens die eigenen
        viewModel.SoundValue = 1;
        await settings.FlushAsync();
        Assert.Null(settings.Value.Metronome.Sound);
    }

    private static string? AppSettingsSoundAfter(ClickSet set) => MetronomeSettings.Default.WithSound(set).Sound;

    [Fact]
    public async Task UsesOwnFilesAndMarksTheOnesThatCannotBeRead()
    {
        var settings = Settings();
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German, _picker, _scope);
        Assert.False(viewModel.IsCustomSound);

        viewModel.SoundValue = 8;
        await viewModel.SoundReady;
        Assert.True(viewModel.IsCustomSound);
        Assert.Equal("Eigene", viewModel.SoundName);
        Assert.Equal(CustomClickFiles.None, _metronome.CustomFiles);
        Assert.Equal(["Betonung", "Schlag", "Unterteilung"], viewModel.CustomRows.Select(row => row.Label));

        var beat = viewModel.CustomRows.Single(row => row.Level == ClickLevel.Beat);
        _picker.Next = "/musik/klaenge/rim.wav";
        await viewModel.ChooseCustomFileCommand.ExecuteAsync(beat);
        var accent = viewModel.CustomRows.Single(row => row.Level == ClickLevel.Accent);
        _metronome.Unreadable.Add("/weg/glocke.wav");
        _picker.Next = "/weg/glocke.wav";
        await viewModel.ChooseCustomFileCommand.ExecuteAsync(accent);
        await settings.FlushAsync();

        Assert.Equal(new CustomClickFiles("/weg/glocke.wav", "/musik/klaenge/rim.wav", null), _metronome.CustomFiles);
        Assert.Equal("rim.wav", beat.FileName);
        Assert.True(accent.IsUnreadable);
        Assert.False(beat.IsUnreadable);
        Assert.Equal("/musik/klaenge/rim.wav", settings.Value.Metronome.CustomBeatFile);
        Assert.Equal("custom", settings.Value.Metronome.Sound);

        _picker.Next = null; // abgebrochen
        await viewModel.ChooseCustomFileCommand.ExecuteAsync(beat);
        Assert.Equal("/musik/klaenge/rim.wav", beat.Path);

        await viewModel.ClearCustomFileCommand.ExecuteAsync(accent);
        await settings.FlushAsync();
        Assert.False(accent.HasFile);
        Assert.False(accent.IsUnreadable);

        var other = new FakeMetronome();
        var restored = new MetronomeViewModel(other, Settings(), TimeProvider.System, German, _picker, _scope);
        await restored.SoundReady;
        Assert.Equal(new CustomClickFiles(null, "/musik/klaenge/rim.wav", null), other.CustomFiles);
        Assert.Equal(0, other.Previews);
    }

    [Fact]
    public async Task RemembersWhetherTheAdvancedSettingsAreOpen()
    {
        var settings = Settings();
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German, _picker, _scope);
        Assert.False(viewModel.ShowAdvanced);

        viewModel.ToggleAdvancedCommand.Execute(null);
        await settings.FlushAsync();

        Assert.True(viewModel.ShowAdvanced);
        Assert.True(new MetronomeViewModel(new FakeMetronome(), Settings(), TimeProvider.System, German, _picker, _scope).ShowAdvanced);

        viewModel.ToggleAdvancedCommand.Execute(null);
        await settings.FlushAsync();
        Assert.True(settings.Value.Metronome.IsDefault);
    }

    [Fact]
    public void NamesTheTempoInItalian()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German, _picker, _scope);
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
        var viewModel = new MetronomeViewModel(_metronome, settings, time, German, _picker, _scope);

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
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German, _picker, _scope);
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
        var viewModel = new MetronomeViewModel(_metronome, Settings(Saved(92, Meter.ThreeFour, -4)), TimeProvider.System, German, _picker, _scope);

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
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German, _picker, _scope);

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
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German, _picker, _scope);

        viewModel.BpmInput = input;

        Assert.Equal(expected, viewModel.Bpm);
        Assert.Equal(expected, _metronome.Bpm);
    }

    [Fact]
    public void ChangesTheTempoInStepsWithinTheLimits()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German, _picker, _scope);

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
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German, _picker, _scope);

        viewModel.BpmInput = null;

        Assert.Equal(120, viewModel.Bpm);
        Assert.Equal(120m, viewModel.BpmInput);
    }

    [Fact]
    public void StartsStopsAndLightsTheCurrentBeat()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German, _picker, _scope);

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
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German, _picker, _scope);

        viewModel.FewerBeatsCommand.Execute(null);

        Assert.Equal(Meter.ThreeFour, viewModel.Meter);
        Assert.Equal([true, false, false], viewModel.Beats.Select(beat => beat.IsAccent));
    }

    [Fact]
    public async Task SetsTheBeatsPerBarAndRemembersThem()
    {
        var settings = Settings();
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German, _picker, _scope);

        for (var i = 0; i < 3; i++)
        {
            viewModel.MoreBeatsCommand.Execute(null);
        }

        Assert.Equal(7, viewModel.Meter.Beats);
        Assert.Equal(7, _metronome.Meter.Beats);
        Assert.Equal(7, viewModel.Beats.Count);
        Assert.Equal([true, false, false, false, false, false, false], viewModel.Beats.Select(beat => beat.IsAccent));
        await settings.FlushAsync();
        Assert.Equal(7, new MetronomeViewModel(new FakeMetronome(), Settings(), TimeProvider.System, German, _picker, _scope).Meter.Beats);
    }

    [Fact]
    public void TakesOnlyTheBeatsOfASavedMeter()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(Saved(120, new Meter(6, 8), 0)), TimeProvider.System, German, _picker, _scope);

        Assert.Equal(new Meter(6, 4), viewModel.Meter);
        Assert.Equal(6, viewModel.Beats.Count);
    }

    [Fact]
    public void KeepsTheBeatsPerBarWithinOneToSixteen()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(Saved(120, new Meter(2, 4), 0)), TimeProvider.System, German, _picker, _scope);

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
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German, _picker, _scope);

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
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German, _picker, _scope);

        viewModel.ResetVolumeCommand.Execute(null);
        await settings.FlushAsync();

        Assert.Equal(0, _metronome.VolumeDb);
        Assert.True(Store().Load().Value.Metronome.IsDefault);
    }

    [Fact]
    public async Task EveryInstrumentHasItsOwnMetronome()
    {
        var settings = Settings(Saved(92, Meter.ThreeFour, -4));
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German, _picker, _scope);

        _scope.Instrument = "klavier";
        Assert.Equal((120, 4, 0.0), (viewModel.Bpm, viewModel.Meter.Beats, viewModel.VolumeDb));
        Assert.Equal(120, _metronome.Bpm);
        Assert.Equal(4, viewModel.Beats.Count);

        viewModel.Bpm = 66;
        await settings.FlushAsync();
        Assert.Equal(92, settings.Value.Metronome.Current.EffectiveBpm);
        Assert.Equal(66, Settings().Value.MetronomeFor("klavier").Current.EffectiveBpm);

        _scope.Instrument = null;
        Assert.Equal((92, 3, -4.0), (viewModel.Bpm, viewModel.Meter.Beats, viewModel.VolumeDb));
    }

    [Fact]
    public async Task SkipsBeatsOnRequestAndRemembersHowMany()
    {
        var settings = Settings();
        var viewModel = new MetronomeViewModel(_metronome, settings, TimeProvider.System, German, _picker, _scope);
        Assert.False(viewModel.IsSkipping);
        Assert.Equal(0, _metronome.SkipChance);

        viewModel.IsSkipping = true;
        Assert.Equal(("20 %", 0.2), (viewModel.SkipText, _metronome.SkipChance));
        viewModel.SkipMoreCommand.Execute(null);
        Assert.Equal(0.25, _metronome.SkipChance);
        viewModel.UseSkipCommand.Execute(viewModel.SkipChoices[^1]);
        Assert.Equal(75, Assert.Single(viewModel.SkipChoices, choice => choice.IsSelected).Percent);

        await settings.FlushAsync();
        var restored = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German, _picker, _scope);
        Assert.True(restored.IsSkipping);
        Assert.Equal(0.75, _metronome.SkipChance);

        for (var i = 0; i < 10; i++)
        {
            restored.SkipMoreCommand.Execute(null);
        }

        Assert.Equal(90, restored.SkipPercent);
        restored.IsSkipping = false;
        Assert.Equal(0, _metronome.SkipChance);
    }

    [Fact]
    public void ASkippedBeatDoesNotLightUp()
    {
        var viewModel = new MetronomeViewModel(_metronome, Settings(), TimeProvider.System, German, _picker, _scope);
        viewModel.StartStop();
        _metronome.LastBeat = new BeatInfo(48000, 2);
        viewModel.Tick();
        Assert.True(viewModel.Beats[2].IsCurrent);

        _metronome.LastBeat = new BeatInfo(72000, 3, Skipped: true);
        viewModel.Tick();
        Assert.All(viewModel.Beats, beat => Assert.False(beat.IsCurrent));
    }
}
