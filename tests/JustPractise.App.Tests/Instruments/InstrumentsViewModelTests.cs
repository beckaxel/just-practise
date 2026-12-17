using System.Globalization;
using JustPractise.App.Instruments;
using JustPractise.App.Localization;
using JustPractise.App.Tests.Tuner;
using JustPractise.App.Tuner;
using JustPractise.Audio.Tuner;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Instruments;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Tests.Instruments;

public sealed class InstrumentsViewModelTests : IAsyncDisposable
{
    private readonly InstrumentScope _scope = new();
    private readonly TemporaryDirectory _directory = new();
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly Translator _translator = new(TranslationCatalog.Load(null), "de", CultureInfo.GetCultureInfo("de-DE"));
    private readonly TunerViewModel _tuner;

    public InstrumentsViewModelTests()
    {
        _settings = Settings();
        _memory = new DataFileKeeper<DeviceMemory>(new DataFileStore<DeviceMemory>(_directory.File("device.json"), AppDataFiles.Device));
        _tuner = new TunerViewModel(new PitchTracker(new ToneInput(), TimeProvider.System), _settings, _memory, _translator, TimeProvider.System);
    }

    public async ValueTask DisposeAsync()
    {
        _tuner.Dispose();
        await _settings.FlushAsync();
        await _memory.FlushAsync();
        _directory.Dispose();
    }

    private DataFileKeeper<AppSettings> Settings() =>
        new(new DataFileStore<AppSettings>(_directory.File("settings.json"), AppDataFiles.Settings));

    private InstrumentsViewModel Create() => new(_settings, _translator, _tuner, _memory, _scope);

    private static void Add(InstrumentsViewModel instruments, string template) =>
        instruments.AddCommand.Execute(instruments.Groups.SelectMany(group => group.Templates).Single(item => item.Template.Id == template));

    [Fact]
    public void StartsWithoutAnInstrumentAndLeavesTheTunerAlone()
    {
        _tuner.Transposition = 2;
        var instruments = Create();

        Assert.False(instruments.HasItems);
        Assert.False(instruments.HasSelected);
        Assert.Equal(2, _tuner.Transposition);
    }

    [Fact]
    public void FirstInstrumentIsSelectedAndSetsTheTuning()
    {
        var instruments = Create();
        Add(instruments, "altoSax");
        Add(instruments, "piano");

        Assert.Equal("Altsaxofon", instruments.Selected?.Label);
        Assert.Equal("in E♭", instruments.Selected?.TuningText);
        Assert.Equal(9, _tuner.Transposition);

        instruments.SelectCommand.Execute(instruments.Items[1]);
        Assert.Equal(0, _tuner.Transposition);
        Assert.Equal([false, true], instruments.Items.Select(item => item.IsSelected));
    }

    [Fact]
    public void RemembersPerInstrumentWhetherTheTunerShowsTheSoundingNote()
    {
        var instruments = Create();
        Add(instruments, "altoSax");
        Add(instruments, "clarinet");
        _tuner.ShowSoundingCommand.Execute(null);

        instruments.SelectCommand.Execute(instruments.Items[1]);
        Assert.False(_tuner.ShowsSounding);

        instruments.SelectCommand.Execute(instruments.Items[0]);
        Assert.True(_tuner.ShowsSounding);
        Assert.Equal([true, null], _settings.Value.Instruments.Own.Select(instrument => instrument.TunerShowsSounding));
    }

    [Fact]
    public void ChangingTheSelectedInstrumentAppliesAtOnce()
    {
        var instruments = Create();
        Add(instruments, "clarinet");
        var clarinet = instruments.Items[0];

        clarinet.UseTuningCommand.Execute(clarinet.Tunings.Single(tuning => tuning.Semitones == 3));
        clarinet.Name = "A-Klarinette";
        clarinet.LowestDownCommand.Execute(null);

        Assert.Equal(3, _tuner.Transposition);
        Assert.Equal("A-Klarinette", clarinet.Label);
        Assert.Equal("E♭3", clarinet.LowestText);
    }

    [Fact]
    public async Task IsThereAgainAfterARestart()
    {
        var instruments = Create();
        Add(instruments, "altoSax");
        instruments.AddOwnCommand.Execute(null);
        instruments.SelectCommand.Execute(instruments.Items[1]);
        instruments.Items[1].Name = "Drehleier";
        await _settings.FlushAsync();

        var again = new InstrumentsViewModel(Settings(), _translator, _tuner, _memory, _scope);
        Assert.Equal(["Altsaxofon", "Drehleier"], again.Items.Select(item => item.Label));
        Assert.Equal("Drehleier", again.Selected?.Label);
    }

    [Fact]
    public void RemovingTheSelectedOneSelectsAnother()
    {
        var instruments = Create();
        Add(instruments, "altoSax");
        Add(instruments, "flute");

        instruments.RemoveCommand.Execute(instruments.Items[0]);
        Assert.Equal("Querflöte", instruments.Selected?.Label);
        Assert.Equal(0, _tuner.Transposition);

        instruments.RemoveCommand.Execute(instruments.Items[0]);
        Assert.False(instruments.HasSelected);
        Assert.False(instruments.HasEdited);
    }

    [Fact]
    public void EveryTemplateAndFamilyHasANameInBothLanguages()
    {
        foreach (var language in new[] { "de", "en" })
        {
            _translator.SetLanguage(language);
            var instruments = Create();
            Assert.All(instruments.Groups, group => Assert.DoesNotContain("instruments.", group.Title, StringComparison.Ordinal));
            Assert.All(instruments.Groups.SelectMany(group => group.Sections), section => Assert.DoesNotContain("instruments.", section.Title, StringComparison.Ordinal));
            Assert.All(instruments.Groups.SelectMany(group => group.Templates), item => Assert.DoesNotContain("instruments.", item.Label, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void TemplatesStandInGroupsAndFamilies()
    {
        var instruments = Create();

        Assert.Equal(
            ["Holzblasinstrumente", "Blechblasinstrumente", "Streichinstrumente", "Zupfinstrumente", "Tasteninstrumente", "Schlaginstrumente", "Gesang"],
            instruments.Groups.Select(group => group.Title));
        Assert.Equal(
            ["Blockflöten", "Fagotte", "Klarinetten", "Oboen", "Querflöten", "Saxofone", "Weitere"],
            instruments.Groups[0].Sections.Select(section => section.Title));
        Assert.False(instruments.Groups[4].Sections.Single().HasTitle);

        instruments.Groups[0].IsOpen = true;
        instruments.Groups[1].IsOpen = true;
        Assert.Equal([instruments.Groups[1]], instruments.Groups.Where(group => group.IsOpen));
    }

    [Fact]
    public void RareTuningAndAnInstrumentWithoutPitch()
    {
        var instruments = Create();
        Add(instruments, "marchingFlute");
        Add(instruments, "drums");

        Assert.Equal("in C♭", instruments.Items[0].TuningText);
        Assert.Equal("in C♭", _tuner.Hint);
        Assert.False(instruments.Items[1].IsPitched);
        Assert.Equal("", instruments.Items[1].TuningText);
    }

    [Fact]
    public async Task FirstInstrumentKeepsTheExistingDataAndOthersGetTheirOwn()
    {
        var instruments = Create();
        Add(instruments, "altoSax");
        Add(instruments, "piano");
        Assert.Null(_scope.Instrument);

        instruments.SelectCommand.Execute(instruments.Items[1]);
        var piano = instruments.Items[1].Value.Id;
        Assert.Equal(piano, _scope.Instrument);
        await _settings.FlushAsync();
        Assert.Equal(piano, Settings().Value.Instruments.Scope);

        _memory.Update(memory => memory.WithLibrary(piano, new InstrumentLibrary { MusicFolders = ["/noten"] }));
        instruments.RemoveCommand.Execute(instruments.Items[1]);
        Assert.Null(_scope.Instrument);
        Assert.Empty(_memory.Value.InstrumentLibraries);
    }

    [Fact]
    public void InstrumentsFromBeforeTheSplitGiveTheDataToTheSelectedOne()
    {
        var own = new[] { Instrument.Create("a", null), Instrument.Create("b", null) };
        _settings.Update(settings => settings with { Instruments = new InstrumentSettings { Own = own, Selected = "b" } });
        Assert.Null(_settings.Value.Instruments.Scope);

        var instruments = Create();
        Assert.Null(_scope.Instrument);
        instruments.SelectCommand.Execute(instruments.Items[0]);

        Assert.Equal("a", _scope.Instrument);
        Assert.Equal("b", _settings.Value.Instruments.Main);
    }
}
