using System.Globalization;

namespace JustPractise.App.Shell;

/// <summary>Die Suche im Einstellungsfenster: Jedes Wort der Eingabe muss vorkommen, auch mitten im Wort.</summary>
public static class SettingsSearch
{
    /// <summary>Groß- und Kleinschreibung und Akzente zählen nicht („ubetimer“ findet den Übetimer). Leer passt immer.</summary>
    public static bool Matches(string? query, params IEnumerable<string?> texts)
    {
        ArgumentNullException.ThrowIfNull(texts);
        var all = string.Join('\n', texts);
        return (query ?? "")
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .All(word => CultureInfo.InvariantCulture.CompareInfo.IndexOf(all, word, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0);
    }
}
