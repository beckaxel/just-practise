using System.Globalization;
using JustPractise.App.Keys;
using JustPractise.App.Localization;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Tests.Keys;

public sealed class RootGeneratorViewModelTests : IAsyncDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly List<DataFileKeeper<AppSettings>> _keepers = [];

    public async ValueTask DisposeAsync()
    {
        foreach (var keeper in _keepers)
        {
            await keeper.FlushAsync();
        }

        _directory.Dispose();
    }

    private DataFileKeeper<AppSettings> Settings()
    {
        var keeper = new DataFileKeeper<AppSettings>(new DataFileStore<AppSettings>(_directory.File("settings.json"), AppDataFiles.Settings));
        _keepers.Add(keeper);
        return keeper;
    }

    private static Translator Translator(string language) =>
        new(TranslationCatalog.Load(null), language, CultureInfo.GetCultureInfo("en-US"));

    [Fact]
    public async Task StartsWithoutACardAndWithoutWritingSettings()
    {
        var settings = Settings();
        var keys = new RootGeneratorViewModel(settings, Translator("de"), new Random(1));
        await settings.FlushAsync();

        Assert.False(keys.HasCard);
        Assert.Equal(0, keys.Layers);
        Assert.All(keys.Keys, key => Assert.True(key.IsSelected));
        Assert.True(keys.IsAll);
        Assert.False(File.Exists(_directory.File("settings.json")));
    }

    [Fact]
    public async Task TheDeckSurvivesARestart()
    {
        var settings = Settings();
        var keys = new RootGeneratorViewModel(settings, Translator("de"), new Random(1));
        keys.Draw();
        keys.Draw();
        keys.Draw();
        var card = keys.CardText;
        var rest = keys.Deck.Deck;
        await settings.FlushAsync();

        var again = new RootGeneratorViewModel(Settings(), Translator("de"), new Random(99));

        Assert.Equal(card, again.CardText);
        Assert.Equal(rest, again.Deck.Deck);
        Assert.Equal("3 / 12", again.ProgressText);
        Assert.Equal(0.25, again.Progress);
    }

    [Fact]
    public void QuickSelectionChangesTheKeysAndKeepsTheOpenCard()
    {
        var keys = new RootGeneratorViewModel(Settings(), Translator("de"), new Random(1));
        keys.Draw();
        var card = keys.CardText;

        keys.SelectUpToOneCommand.Execute(null);

        Assert.True(keys.IsUpToOne);
        Assert.False(keys.IsAll);
        Assert.Equal(["C", "G", "F"], keys.Keys.Where(key => key.IsSelected).Select(key => key.Label));
        Assert.Equal(card, keys.CardText);
        Assert.Equal(3, keys.Deck.Total);
    }

    [Fact]
    public void TheLastSelectedKeyCannotBeDeselected()
    {
        var keys = new RootGeneratorViewModel(Settings(), Translator("de"), new Random(1));
        keys.SelectUpToOneCommand.Execute(null);

        keys.Keys.Single(key => key.Label == "G").IsSelected = false;
        keys.Keys.Single(key => key.Label == "F").IsSelected = false;

        var c = keys.Keys.Single(key => key.Label == "C");
        Assert.True(c.IsSelected);
        Assert.False(c.CanToggle);
        Assert.Equal([0], keys.Deck.Selected);

        keys.Keys.Single(key => key.Label == "D").IsSelected = true;
        Assert.True(c.CanToggle);
    }

    [Fact]
    public async Task SpellsTheSixthAsChosenAndFollowsTheLanguage()
    {
        var settings = Settings();
        var keys = new RootGeneratorViewModel(settings, Translator("de"), new Random(1));
        Assert.Equal(["C", "G", "D", "A", "E", "H", "F♯", "D♭", "A♭", "E♭", "B", "F"], keys.Keys.Select(key => key.Label));

        keys.UseFlatSixthCommand.Execute(null);
        await settings.FlushAsync();

        Assert.Equal("G♭", keys.Keys[6].Label);
        Assert.True(new RootGeneratorViewModel(Settings(), Translator("en"), new Random(1)).FlatSixth);
        Assert.Equal("B♭", new RootGeneratorViewModel(Settings(), Translator("en"), new Random(1)).Keys[10].Label);
    }

    [Fact]
    public void TheRestOfTheDeckGetsThinner()
    {
        var keys = new RootGeneratorViewModel(Settings(), Translator("de"), new Random(1));
        keys.Draw();
        Assert.Equal(3, keys.Layers);

        for (var i = 0; i < 10; i++)
        {
            keys.Draw();
        }

        Assert.Equal(1, keys.Layers);
        keys.Draw();
        Assert.Equal(0, keys.Layers);
        Assert.Equal("12 / 12", keys.ProgressText);

        keys.Draw();
        Assert.Equal((3, "0 / 12"), (keys.Layers, keys.ProgressText));
        keys.Draw();
        Assert.Equal("1 / 12", keys.ProgressText);
    }

    [Fact]
    public async Task GoesBackEvenAfterARestart()
    {
        var settings = Settings();
        var keys = new RootGeneratorViewModel(settings, Translator("de"), new Random(1));
        Assert.Equal("Noch keine von 12 Karten gezogen", keys.PositionText);
        keys.Draw();
        Assert.False(keys.BackCommand.CanExecute(null));
        var first = keys.CardText;
        keys.Draw();
        var second = keys.CardText;
        await settings.FlushAsync();

        var again = new RootGeneratorViewModel(Settings(), Translator("de"), new Random(99));
        Assert.Equal("Karte 2 von 12", again.PositionText);
        again.BackCommand.Execute(null);
        Assert.Equal((first, "Karte 1 von 12"), (again.CardText, again.PositionText));
        Assert.False(again.BackCommand.CanExecute(null));
        again.Draw();
        Assert.Equal(second, again.CardText);
    }

    [Fact]
    public async Task ANewDeckLiesFaceDownAndGoesBackToThePreviousOneAcrossRestarts()
    {
        var settings = Settings();
        var keys = new RootGeneratorViewModel(settings, Translator("de"), new Random(1));
        keys.SelectUpToOneCommand.Execute(null);
        Assert.Equal((false, "Noch keine von 3 Karten gezogen"), (keys.HasCard, keys.PositionText));
        List<string> cards = [];
        for (var i = 0; i < 3; i++)
        {
            keys.Draw();
            cards.Add(keys.CardText);
        }

        keys.Draw();
        Assert.Equal((false, "Neu gemischt, noch keine von 3 Karten gezogen"), (keys.HasCard, keys.PositionText));
        var next = keys.Deck.Deck;
        await settings.FlushAsync();

        var again = new RootGeneratorViewModel(Settings(), Translator("de"), new Random(99));
        Assert.Equal((false, "Neu gemischt, noch keine von 3 Karten gezogen"), (again.HasCard, again.PositionText));
        Assert.Equal(next, again.Deck.Deck);
        again.BackCommand.Execute(null);
        Assert.Equal((cards[2], "Vorherige Runde: Karte 3 von 3"), (again.CardText, again.PositionText));
        again.BackCommand.Execute(null);
        Assert.Equal(cards[1], again.CardText);

        again.Draw();
        again.Draw();
        Assert.False(again.HasCard);
        again.Draw();
        Assert.Equal((next[0], "Karte 1 von 3"), (again.Deck.Current, again.PositionText));
    }

    [Fact]
    public void TheCircleMarksTheOpenCardAndKeepsTheLastKeySelected()
    {
        var keys = new RootGeneratorViewModel(Settings(), Translator("de"), new Random(1));
        keys.Draw();
        Assert.Equal(keys.CardText, keys.Keys.Single(key => key.IsCurrent).Label);
        Assert.Equal(["", "1♯", "2♯", "3♯", "4♯", "5♯", "6♯", "5♭", "4♭", "3♭", "2♭", "1♭"], keys.Keys.Select(key => key.Signature));

        foreach (var key in keys.Keys)
        {
            key.ToggleCommand.Execute(null);
        }

        Assert.Equal("F", keys.Keys.Single(key => key.IsSelected).Label);
    }
}
