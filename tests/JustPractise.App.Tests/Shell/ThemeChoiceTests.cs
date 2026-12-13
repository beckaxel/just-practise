using JustPractise.App.Shell;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Tests.Shell;

public sealed class ThemeChoiceTests : IDisposable
{
    private readonly TemporaryDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    private DataFileKeeper<AppSettings> Settings() =>
        new(new DataFileStore<AppSettings>(_directory.File("settings.json"), AppDataFiles.Settings));

    [Fact]
    public async Task FollowsTheSystemUntilChosenAndRemembersTheChoice()
    {
        var settings = Settings();
        var choice = new ThemeChoice(settings);
        Assert.True(choice.IsSystem);

        choice.IsDark = true;
        choice.IsSystem = false; // das Menü wählt den bisherigen Eintrag ab
        await settings.FlushAsync();

        Assert.Equal(Theme.Dark, choice.Theme);
        Assert.Equal(Theme.Dark, new ThemeChoice(Settings()).Theme);

        choice.IsSystem = true;
        await settings.FlushAsync();
        Assert.Equal(Theme.System, new ThemeChoice(Settings()).Theme);
    }
}
