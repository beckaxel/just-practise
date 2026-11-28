using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace JustPractise.App.Player;

/// <summary>
/// Die Farben der Übeabschnitte, reihum: ruhige Mitteltöne, die sich auf hellem wie dunklem Grund gut unterscheiden.
/// </summary>
public static class SectionColors
{
    private static readonly IImmutableSolidColorBrush[] Brushes =
    [
        new ImmutableSolidColorBrush(Color.FromRgb(0x4A, 0x90, 0xD9)), // Blau
        new ImmutableSolidColorBrush(Color.FromRgb(0xE0, 0xA0, 0x30)), // Bernstein
        new ImmutableSolidColorBrush(Color.FromRgb(0x4D, 0xB3, 0x7A)), // Grün
        new ImmutableSolidColorBrush(Color.FromRgb(0xB5, 0x7B, 0xD6)), // Violett
        new ImmutableSolidColorBrush(Color.FromRgb(0xE0, 0x6A, 0x6A)), // Koralle
        new ImmutableSolidColorBrush(Color.FromRgb(0x3A, 0xAF, 0xA9)), // Türkis
    ];

    public static IBrush For(int section) => Brushes[section % Brushes.Length];
}
