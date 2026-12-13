using JustPractise.Core.Analysis;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Pieces;
using JustPractise.Core.Settings;

namespace JustPractise.Storage;

/// <summary>
/// Wo die Datendateien liegen: Einstellungen und Gedächtnis im Anwendungsdatenordner,
/// Sidecar-Dateien neben den Stücken.
/// </summary>
public sealed class AppDataLocation(string directory, string? cacheDirectory = null)
{
    public const string AppFolderName = "just-practise";

    /// <summary>
    /// Der Anwendungsdatenordner des Systems: Linux <c>~/.config/just-practise</c> (bzw. <c>$XDG_CONFIG_HOME</c>),
    /// Windows <c>%APPDATA%\just-practise</c>, macOS <c>~/Library/Application Support/just-practise</c>.
    /// </summary>
    public static AppDataLocation System { get; } = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify),
        AppFolderName), SystemCache());

    public string Directory { get; } = directory;

    /// <summary>Was sich jederzeit neu berechnen lässt und gelöscht werden darf.</summary>
    public string CacheDirectory { get; } = cacheDirectory ?? Path.Combine(directory, "cache");

    /// <summary>Eigene Sprachdateien, die ohne Neubau der App geladen werden.</summary>
    public string TranslationsDirectory => Path.Combine(Directory, "translations");

    public DataFileStore<AppSettings> Settings() => new(Path.Combine(Directory, "settings.json"), AppDataFiles.Settings);

    public DataFileStore<DeviceMemory> Device() => new(Path.Combine(Directory, "device.json"), AppDataFiles.Device);

    public DataFileStore<AnalysisFile> Analysis() => new(Path.Combine(CacheDirectory, "analysis.json"), AppDataFiles.Analysis);

    /// <summary>
    /// Der Cache-Ordner des Systems: Linux <c>~/.cache/just-practise</c> (bzw. <c>$XDG_CACHE_HOME</c>), Windows
    /// <c>%LOCALAPPDATA%\just-practise\cache</c> (neben der installierten App, die daneben in <c>current</c> liegt), macOS
    /// <c>~/Library/Caches/just-practise</c>.
    /// </summary>
    private static string SystemCache()
    {
        if (OperatingSystem.IsWindows())
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppFolderName, "cache");
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (OperatingSystem.IsMacOS())
        {
            return Path.Combine(home, "Library", "Caches", AppFolderName);
        }

        var cache = Environment.GetEnvironmentVariable("XDG_CACHE_HOME");
        return Path.Combine(Path.IsPathRooted(cache) ? cache : Path.Combine(home, ".cache"), AppFolderName);
    }

    public static DataFileStore<SidecarFile> Sidecar(string folder, string pieceTitle) =>
        new(Path.Combine(folder, SidecarFile.FileNameFor(pieceTitle)), AppDataFiles.Sidecar);
}
