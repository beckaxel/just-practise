using JustPractise.App.Shell;

namespace JustPractise.App.Tests.Shell;

public sealed class SettingsSearchTests
{
    [Theory]
    [InlineData("", true)]
    [InlineData("timer", true)]
    [InlineData("ubetimer", true)]
    [InlineData("LAUT", true)]
    [InlineData("gong übetimer", true)]
    [InlineData("gong metronom", false)]
    public void EveryWordMustOccurSomewhere(string query, bool expected) =>
        Assert.Equal(expected, SettingsSearch.Matches(query, "Übetimer", "Lautstärke", "Wecker Gong", null));
}
