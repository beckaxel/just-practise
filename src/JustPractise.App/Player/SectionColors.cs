using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace JustPractise.App.Player;

/// <summary>
/// Die Farben der Übeabschnitte, reihum: die Palette von Okabe und Ito, die auch bei Farbenblindheit gut zu
/// unterscheiden ist. Die Reihenfolge wechselt zwischen kühlen und warmen, hellen und dunklen Tönen, damit
/// benachbarte Abschnitte immer möglichst weit auseinanderliegen.
/// </summary>
public static class SectionColors
{
    private static readonly IImmutableSolidColorBrush[] Brushes =
    [
        new ImmutableSolidColorBrush(Color.FromRgb(0x00, 0x72, 0xB2)), // Blau
        new ImmutableSolidColorBrush(Color.FromRgb(0xE6, 0x9F, 0x00)), // Orange
        new ImmutableSolidColorBrush(Color.FromRgb(0x56, 0xB4, 0xE9)), // Himmelblau
        new ImmutableSolidColorBrush(Color.FromRgb(0xD5, 0x5E, 0x00)), // Zinnoberrot
        new ImmutableSolidColorBrush(Color.FromRgb(0x00, 0x9E, 0x73)), // Blaugrün
        new ImmutableSolidColorBrush(Color.FromRgb(0xCC, 0x79, 0xA7)), // Rötliches Lila
    ];

    public static IBrush For(int section) => Brushes[section % Brushes.Length];
}
