using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.Core.Analysis;
using JustPractise.Core.Keys;

namespace JustPractise.App.Player;

/// <summary>Ein Feld im Quintenzirkel: außen eine Dur-Tonart, innen ihre Paralleltonart in Moll.</summary>
public sealed partial class CircleKey(PieceKey key) : ObservableObject
{
    public PieceKey Key { get; } = key;

    /// <summary>Die Stelle im Uhrzeigersinn, 0 (C-Dur und a-Moll) steht oben.</summary>
    public int Position { get; } = KeyDeck.Circle.ToList().IndexOf(key.IsMinor ? (key.Root + 3) % 12 : key.Root);

    public bool IsMinor => Key.IsMinor;

    /// <summary>Die Vorzeichen, z. B. „3♯“; nur außen, denn innen sind es dieselben.</summary>
    public string Signature => IsMinor ? "" : Position switch
    {
        0 => "",
        <= 6 => $"{Position}♯",
        _ => $"{12 - Position}♭",
    };

    /// <summary>Kurz, wie es im Feld steht: „E♭“ oder „c“.</summary>
    [ObservableProperty]
    public partial string Label { get; set; } = "";

    /// <summary>Ausgeschrieben, z. B. „E♭-Dur“.</summary>
    [ObservableProperty]
    public partial string Name { get; set; } = "";

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>So klingt die Aufnahme, bevor sie transponiert wird.</summary>
    [ObservableProperty]
    public partial bool IsOriginal { get; set; }

    /// <summary>Beim Transponieren bleibt ein Stück in Dur oder Moll; die anderen Felder sind dann blass.</summary>
    [ObservableProperty]
    public partial bool IsAvailable { get; set; } = true;
}
