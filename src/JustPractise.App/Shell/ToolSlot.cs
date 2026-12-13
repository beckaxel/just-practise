using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.Core.Tools;

namespace JustPractise.App.Shell;

/// <summary>Der Platz eines Werkzeugs im Werkzeugbereich: ob es an ist und ob seine Einstellungen aufgeklappt sind.</summary>
public sealed partial class ToolSlot(ITool tool, ToolArea area) : ObservableObject
{
    public ITool Tool { get; } = tool;

    public ToolKind Kind => Tool.Kind;

    /// <summary>Die Karte ist zu sehen.</summary>
    public bool IsOn
    {
        get => area.IsOn(Kind);
        set => area.Switch(Kind, value);
    }

    /// <summary>Die Einstellungen sind aufgeklappt; auf der Karte steht sonst nur das Nötigste.</summary>
    public bool IsOpen => area.Opened == this;

    /// <summary>Klappt die Einstellungen auf und die eines anderen Werkzeugs zu.</summary>
    [RelayCommand]
    public void Open() => area.Open(this);

    [RelayCommand]
    public void Close()
    {
        if (IsOpen)
        {
            area.Open(null);
        }
    }

    /// <summary>Der Werkzeugbereich hat sich geändert.</summary>
    internal void Refresh()
    {
        OnPropertyChanged(nameof(IsOn));
        OnPropertyChanged(nameof(IsOpen));
    }
}
