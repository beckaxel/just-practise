using JustPractise.App.Instruments;
using System.Globalization;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.App.Exercises;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Settings;
using JustPractise.Core.Exercises;
using JustPractise.Storage;

namespace JustPractise.App.Tests.Exercises;

public sealed class ScaleExerciseViewModelTests : IAsyncDisposable
{
    private readonly InstrumentScope _scope = new();
    private readonly TemporaryDirectory _directory = new();
    private readonly DataFileKeeper<AppSettings> _settings;

    public ScaleExerciseViewModelTests() =>
        _settings = new DataFileKeeper<AppSettings>(new DataFileStore<AppSettings>(_directory.File("settings.json"), AppDataFiles.Settings));

    public async ValueTask DisposeAsync()
    {
        await _settings.FlushAsync();
        _directory.Dispose();
    }

    private static Translator Translator(string language) =>
        new(TranslationCatalog.Load(null), language, CultureInfo.GetCultureInfo("en-US"));

    private (ScaleExerciseViewModel Scales, RootGeneratorViewModel Keys) Create(string language = "de")
    {
        var translator = Translator(language);
        var keys = new RootGeneratorViewModel(_settings, translator, new Random(1));
        return (new ScaleExerciseViewModel(_settings, new ExerciseStore(_settings, _scope), translator, keys, new Random(2)), keys);
    }

    private static void Only(IEnumerable<Choice> choices, Enum value)
    {
        choices.Single(choice => choice.Value.Equals(value)).IsSelected = true;
        foreach (var choice in choices.Where(choice => !choice.Value.Equals(value)))
        {
            choice.IsSelected = false;
        }
    }

    [Fact]
    public async Task ShowsAScaleRightAwayWithoutWritingSettings()
    {
        var (scales, _) = Create();
        await _settings.FlushAsync();

        Assert.NotNull(scales.Score);
        Assert.NotEmpty(scales.TitleText);
        Assert.False(scales.HasTranspositionText);
        Assert.False(File.Exists(_directory.File("settings.json")));
        Assert.True(scales.IsRandomRoot);
        Assert.True(scales.IsRandomScale);
        Assert.True(scales.IsOneOctave);
        Assert.True(scales.IsKeySignature);
        Assert.Equal(4, scales.Scales.Count(choice => choice.IsSelected));
        Assert.All(scales.Elements, choice => Assert.True(choice.IsSelected));
        Assert.Equal([2], scales.Levels.Where(level => level.IsSelected).Select(level => level.Level));
    }

    [Fact]
    public void DrawsTheChosenScaleAndANewRhythmEachTime()
    {
        var (scales, _) = Create();
        Only(scales.Scales, ScaleKind.Dorian);

        var before = scales.Score;
        scales.Next();

        Assert.EndsWith(" Dorisch", scales.TitleText, StringComparison.Ordinal);
        Assert.NotSame(before, scales.Score);
        Assert.Equal([ScaleKind.Dorian], _settings.Value.Exercises.Scales.EffectiveScales);
    }

    [Fact]
    public void FixesRootAndScaleToWhatIsShown()
    {
        var (scales, _) = Create("en");
        var title = scales.TitleText;

        scales.UseFixedRootCommand.Execute(null);
        scales.UseFixedScaleCommand.Execute(null);
        for (var i = 0; i < 10; i++)
        {
            scales.Next();
            Assert.Equal(title, scales.TitleText);
        }

        Assert.True(scales.IsFixedRoot);
        Assert.True(scales.IsFixedScale);
        Assert.Single(scales.FixedRoots, root => root.IsSelected);
        Assert.Single(scales.FixedScales, kind => kind.IsSelected);
    }

    [Fact]
    public void ChoosesAnotherFixedRootAndScale()
    {
        var (scales, _) = Create("en");
        scales.UseFixedRootCommand.Execute(null);
        scales.UseFixedScaleCommand.Execute(null);

        scales.FixedRoots.Single(root => root.Key == 2).IsSelected = true;
        scales.FixedScales.Single(choice => (ScaleKind)choice.Value == ScaleKind.Mixolydian).IsSelected = true;

        Assert.Equal("D Mixolydian", scales.TitleText);
        Assert.Equal([2], scales.FixedRoots.Where(root => root.IsSelected).Select(root => root.Key));
        Assert.Equal(ScaleKind.Mixolydian, _settings.Value.Exercises.Scales.FixedScale);
    }

    [Fact]
    public void KeepsAtLeastOneNoteValue()
    {
        var (scales, _) = Create();
        foreach (var choice in scales.Elements)
        {
            choice.IsSelected = false;
        }

        var left = scales.Elements.Where(choice => choice.IsSelected).ToList();
        Assert.Single(left);
        Assert.False(left[0].CanToggle);
        Assert.True(ScaleExerciseSettings.IsNoteValue((RhythmElement)left[0].Value));
    }

    [Fact]
    public void KeepsTheRhythmWhenOnlyTheAccidentalsMove()
    {
        var (scales, _) = Create();
        var bars = scales.Score!.Bars.Select(bar => bar.Events.Select(item => (item.Start, item.Length)).ToList()).ToList();

        scales.UseAccidentalsAtNotesCommand.Execute(null);

        Assert.Equal(0, scales.Score!.Fifths);
        Assert.Equal(bars, scales.Score.Bars.Select(bar => bar.Events.Select(item => (item.Start, item.Length)).ToList()).ToList());
        Assert.True(scales.IsAccidentalsAtNotes);
        Assert.True(_settings.Value.Exercises.Scales.EffectiveAccidentalsAtNotes);
    }

    [Fact]
    public void LetsTheMelodicMinorGoDownAsUp()
    {
        var (scales, _) = Create("en");
        Assert.True(scales.ShowsMelodicMinorDown);
        Only(scales.Scales, ScaleKind.Dorian);
        Assert.False(scales.ShowsMelodicMinorDown);
        Only(scales.Scales, ScaleKind.MelodicMinor);
        var rhythm = scales.Score!.Bars.Select(bar => bar.Events.Count).ToList();

        scales.UseMelodicMinorDownAsUpCommand.Execute(null);

        Assert.True(scales.IsMelodicMinorDownAsUp);
        Assert.Equal(MelodicMinorDown.AsUp, _settings.Value.Exercises.Scales.EffectiveMelodicMinorDown);
        Assert.Equal(rhythm, scales.Score!.Bars.Select(bar => bar.Events.Count).ToList());
    }

    [Fact]
    public void ChangesLevelAndRange()
    {
        var (scales, _) = Create();

        scales.SelectLevelCommand.Execute(scales.Levels[4]);
        scales.UseTwoOctavesCommand.Execute(null);

        Assert.Equal(5, _settings.Value.Exercises.Scales.EffectiveLevel);
        Assert.Equal(2, _settings.Value.Exercises.Scales.EffectiveOctaves);
        Assert.True(scales.Levels[4].IsSelected);
        Assert.True(scales.IsTwoOctaves);
        Assert.Equal(30, scales.Score!.Bars.Sum(bar => bar.Events.Count(item => !item.IsRest)));
        Assert.StartsWith("Synkopen", scales.LevelText, StringComparison.Ordinal);
    }

    [Fact]
    public void TakesTheRootFromTheRootGenerator()
    {
        var (scales, keys) = Create("en");
        keys.Draw();
        scales.UseRootGeneratorRootCommand.Execute(null);

        for (var i = 0; i < 20; i++)
        {
            scales.Next();
            Assert.Equal(keys.Deck.Current, KeyNamePitch(scales.TitleText));
        }

        Assert.True(_settings.Value.Exercises.Scales.UsesRootGenerator);
        Assert.True(scales.IsRootGeneratorRoot);
        Assert.False(scales.IsRandomRoot);
        Assert.False(scales.ShowsNoCardHint);
    }

    [Fact]
    public void FollowsANewCardOfTheRootGenerator()
    {
        var (scales, keys) = Create("en");
        keys.Draw();
        scales.UseRootGeneratorRootCommand.Execute(null);

        keys.Draw();

        Assert.Equal(keys.Deck.Current, KeyNamePitch(scales.TitleText));
    }

    [Fact]
    public void SaysWhenTheRootGeneratorHasNoCardYet()
    {
        var (scales, keys) = Create();

        scales.UseRootGeneratorRootCommand.Execute(null);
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

        var labels = scales.Scales.Concat(scales.FixedScales).Concat(scales.Elements).Select(choice => choice.Label).Append(scales.LevelText);
        foreach (var level in scales.Levels)
        {
            scales.SelectLevelCommand.Execute(level);
            labels = labels.Append(scales.LevelText);
        }

        Assert.All(labels.ToList(), label => Assert.DoesNotContain("exercises.", label, StringComparison.Ordinal));
    }

    [Fact]
    public void QuickPicksChooseTheRoots()
    {
        var (scales, _) = Create();

        scales.SelectUpToOneCommand.Execute(null);

        Assert.True(scales.IsUpToOne);
        Assert.Equal([0, 7, 5], scales.Keys.Where(key => key.IsSelected).Select(key => key.Key));
        Assert.Equal([0, 7, 5], _settings.Value.Exercises.Scales.EffectiveKeys);
    }

    /// <summary>Die Tonklasse des Grundtons am Anfang eines Titels wie „E♭ Major“.</summary>
    private static int KeyNamePitch(string title) => Core.Keys.KeyName.FromFile(title.Split(' ')[0].Replace('♭', 'b').Replace('♯', '#'))!.Value;
}
