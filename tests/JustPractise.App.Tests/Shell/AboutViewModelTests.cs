using System.Globalization;
using System.Text.RegularExpressions;
using JustPractise.App.Localization;
using JustPractise.App.Shell;

namespace JustPractise.App.Tests.Shell;

public sealed partial class AboutViewModelTests
{
    private static readonly string Root = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..");

    private readonly AboutViewModel _about = About("de");

    private static AboutViewModel About(string language)
    {
        var translator = new Translator(TranslationCatalog.Load(null), language, CultureInfo.GetCultureInfo("en-US"));
        return new AboutViewModel(translator, new HelpLinks(translator));
    }

    /// <summary>Die Seiten, auf die die App verweist, gibt es auch auf der Website.</summary>
    [Theory]
    [InlineData("de", "https://beckaxel.github.io/just-practise/de/")]
    [InlineData("en", "https://beckaxel.github.io/just-practise/")]
    public void LinksToTheWebsiteInTheLanguageOfTheApp(string language, string root)
    {
        var help = About(language).Help;

        Assert.Equal(root, help.Website.AbsoluteUri);
        Assert.Equal(root + "guide.html", help.Guide.AbsoluteUri);
        Assert.Equal(root + "shortcuts.html", help.Shortcuts.AbsoluteUri);
        Assert.All(
            [help.Guide, help.Shortcuts],
            page => Assert.True(File.Exists(Path.Combine(Root, "site", page.AbsolutePath["/just-practise/".Length..])), page.AbsoluteUri));
    }

    [Fact]
    public void ShipsTheOwnLicenseAndTheThirdPartyNotices()
    {
        var text = _about.LicenseText;

        Assert.Contains("MIT License", text, StringComparison.Ordinal);
        Assert.Contains("just practise – third-party notices", text, StringComparison.Ordinal);
        Assert.Contains("SIL OPEN FONT LICENSE", text, StringComparison.Ordinal);
    }

    [Fact]
    public void NamesThePurposeOfEveryComponentInBothLanguages()
    {
        var english = About("en");

        Assert.All(_about.Rows, row => Assert.DoesNotContain("about.purpose", row.Purpose, StringComparison.Ordinal));
        Assert.All(english.Rows, row => Assert.DoesNotContain("about.purpose", row.Purpose, StringComparison.Ordinal));
        Assert.Equal("Oberfläche", _about.Rows[0].Purpose);
        Assert.Equal("User interface", english.Rows[0].Purpose);
    }

    [Fact]
    public void ShowsADevelopmentVersionWhenBuiltFromSource()
    {
        Assert.Equal("Entwicklungsversion", _about.VersionText);
    }

    /// <summary>
    /// Jedes Paket, das die App einbindet, braucht seinen Lizenztext in THIRD-PARTY-NOTICES.txt; sonst fehlt er im
    /// Paket, obwohl die meisten Lizenzen verlangen, dass er mitgeliefert wird.
    /// </summary>
    [Fact]
    public void ListsEveryPackageOfTheAppInTheNotices()
    {
        var notices = File.ReadAllText(Path.Combine(Root, "THIRD-PARTY-NOTICES.txt"));
        var packages = File.ReadAllText(Path.Combine(Root, "Directory.Packages.props"));
        var shipped = PackageVersion().Matches(packages)
            .Select(match => (Name: match.Groups[1].Value, Version: match.Groups[2].Value))
            .Where(package => !package.Name.StartsWith("xunit", StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(shipped);
        foreach (var (name, version) in shipped)
        {
            // Pakete von Avalonia sind unter „Avalonia“ zusammengefasst.
            var listed = name.StartsWith("Avalonia", StringComparison.Ordinal)
                ? notices.Contains($"Avalonia {version}", StringComparison.Ordinal)
                : notices.Contains($"{name} {version}", StringComparison.Ordinal);
            Assert.True(listed, $"{name} {version} fehlt in THIRD-PARTY-NOTICES.txt");
        }
    }

    /// <summary>FFmpeg kommt nicht über NuGet, sondern aus native/aac; seine Version muss trotzdem in den Hinweisen stehen.</summary>
    [Fact]
    public void ListsTheFfmpegVersionThatNativeAacBuilds()
    {
        var notices = File.ReadAllText(Path.Combine(Root, "THIRD-PARTY-NOTICES.txt"));
        var cmake = File.ReadAllText(Path.Combine(Root, "native", "aac", "CMakeLists.txt"));
        var version = FfmpegVersion().Match(cmake).Groups[1].Value;
        var hash = FfmpegHash().Match(cmake).Groups[1].Value;

        Assert.NotEmpty(version);
        Assert.Contains($"FFmpeg {version}", notices, StringComparison.Ordinal);
        Assert.Contains($"ffmpeg-{version}.tar.xz", notices, StringComparison.Ordinal);
        Assert.Contains(hash, notices, StringComparison.Ordinal);
    }

    [GeneratedRegex(@"set\(JP_FFMPEG_VERSION ([0-9.]+)\)")]
    private static partial Regex FfmpegVersion();

    [GeneratedRegex(@"set\(JP_FFMPEG_SHA256 ([0-9a-f]+)\)")]
    private static partial Regex FfmpegHash();

    [GeneratedRegex("""<PackageVersion Include="([^"]+)" Version="([^"]+)" />""")]
    private static partial Regex PackageVersion();
}
