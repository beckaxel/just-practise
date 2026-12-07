using System.Globalization;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.App.Trainings;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Settings;
using JustPractise.Core.Trainings;
using JustPractise.Storage;

namespace JustPractise.App.Tests.Trainings;

public sealed class ScaleTrainingViewModelTests : IAsyncDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly DataFileKeeper<AppSettings> _settings;

    public ScaleTrainingViewModelTests() =>
        _settings = new DataFileKeeper<AppSettings>(new DataFileStore<AppSettings>(_directory.File("settings.json"), AppDataFiles.Settings));

    public async ValueTask DisposeAsync()
    {
        await _settings.FlushAsync();
        _directory.Dispose();
    }

    private static Translator Translator(string language) =>
        new(TranslationCatalog.Load(null), language, CultureInfo.GetCultureInfo("en-US"));

    private (ScaleTrainingViewModel Scales, KeyOfTheWeekViewModel Keys) Create(string language = "de")
    {
        var translator = Translator(language);
        var keys = new KeyOfTheWeekViewModel(_settings, translator, new Random(1));
        return (new ScaleTrainingViewModel(_settings, translator, keys, new Random(2)), keys);
    }

    [Fact]
    public async Task StartsWithoutATaskAndWithoutWritingSettings()
    {
        var (scales, _) = Create();
        await _settings.FlushAsync();

        Assert.False(scales.HasTask);
        Assert.Null(scales.Line);
        Assert.False(File.Exists(_directory.File("settings.json")));
        Assert.Equal(4, scales.Scales.Count(choice => choice.IsSelected));
        Assert.All(scales.Rhythms, choice => Assert.True(choice.IsSelected));
        Assert.Equal([ScalePattern.UpDown], scales.Patterns.Where(choice => choice.IsSelected).Select(choice => (ScalePattern)choice.Value));
    }

    [Fact]
    public void ShowsATaskInWordsAndNotes()
    {
        var (scales, _) = Create();
        scales.Scales.Single(choice => (ScaleKind)choice.Value == ScaleKind.Dorian).IsSelected = true;
        foreach (var choice in scales.Scales.Where(choice => (ScaleKind)choice.Value != ScaleKind.Dorian))
        {
            choice.IsSelected = false;
        }

        scales.Next();

        Assert.True(scales.HasTask);
        Assert.EndsWith(" Dorisch", scales.TitleText, StringComparison.Ordinal);
        Assert.Contains(" · ", scales.RhythmText, StringComparison.Ordinal);
        Assert.Equal("auf und ab", scales.PatternText);
        Assert.NotNull(scales.Line);
        Assert.Equal([ScaleKind.Dorian], _settings.Value.Trainings.Scales.EffectiveScales);
    }

    [Fact]
    public void KeepsAtLeastOneChoiceInEveryList()
    {
        var (scales, _) = Create();
        foreach (var choice in scales.Patterns)
        {
            choice.IsSelected = false;
        }

        Assert.Single(scales.Patterns, choice => choice.IsSelected);
        Assert.False(scales.Patterns.Single(choice => choice.IsSelected).CanToggle);
    }

    [Fact]
    public void TakesTheRootFromTheKeyOfTheWeek()
    {
        var (scales, keys) = Create("en");
        keys.Draw();
        var card = keys.CardText;
        scales.UseKeyOfTheWeekRootCommand.Execute(null);

        for (var i = 0; i < 20; i++)
        {
            scales.Next();
            Assert.Equal(keys.Deck.Current, KeyNamePitch(scales.TitleText));
        }

        Assert.True(_settings.Value.Trainings.Scales.EffectiveUseKeyOfTheWeek);
        Assert.False(scales.ShowsKeys);
        Assert.False(scales.ShowsNoCardHint);
        Assert.NotEmpty(card);
    }

    [Fact]
    public void SaysWhenTheKeyOfTheWeekHasNoCardYet()
    {
        var (scales, keys) = Create();

        scales.UseKeyOfTheWeekRootCommand.Execute(null);
        Assert.True(scales.ShowsNoCardHint);

        keys.Draw();
        Assert.False(scales.ShowsNoCardHint);
    }

    /// <summary>Die Schlüssel dieser Texte setzt die App aus dem Namen zusammen; jeder muss in beiden Sprachen stehen.</summary>
    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    public void HasATextForEveryChoice(string language)
    {
        var (scales, _) = Create(language);

        var labels = scales.Scales.Concat(scales.Rhythms).Concat(scales.Phrasings).Concat(scales.Patterns).Select(choice => choice.Label);

        Assert.All(labels, label => Assert.DoesNotContain("trainings.", label, StringComparison.Ordinal));
    }

    [Fact]
    public void QuickPicksChooseTheRoots()
    {
        var (scales, _) = Create();

        scales.SelectUpToOneCommand.Execute(null);

        Assert.True(scales.IsUpToOne);
        Assert.Equal([0, 7, 5], scales.Keys.Where(key => key.IsSelected).Select(key => key.Key));
        Assert.Equal([0, 7, 5], _settings.Value.Trainings.Scales.EffectiveKeys);
    }

    /// <summary>Die Tonklasse des Grundtons am Anfang eines Titels wie „E♭ Major“.</summary>
    private static int KeyNamePitch(string title) => Core.Keys.KeyName.FromFile(title.Split(' ')[0].Replace('♭', 'b').Replace('♯', '#'))!.Value;
}
