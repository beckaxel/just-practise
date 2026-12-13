using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.Core.Analysis;

namespace JustPractise.App.Player;

/// <summary>Eine Tonart zur Wahl im Player.</summary>
public sealed partial class PieceKeyChoice(PieceKey key) : ObservableObject
{
    public PieceKey Key { get; } = key;

    [ObservableProperty]
    public partial string Label { get; set; } = "";

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}
