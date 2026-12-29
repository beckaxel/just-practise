using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace JustPractise.App.Shell;

/// <summary>
/// Ob der Player der neuen Oberfläche aufgeklappt ist oder reduziert, also ohne Wellenform. Er ist es immer dann, wenn
/// es kein Werkzeug ist (<see cref="ToolStrips"/>); deshalb muss sich das niemand merken.
/// </summary>
public sealed partial class PlayerStrip : ObservableObject, IExpandable
{
    [ObservableProperty]
    public partial bool IsExpanded { get; private set; } = true;

    /// <summary>Ein Werkzeug ist zu sehen, das statt des Players aufklappen kann.</summary>
    [ObservableProperty]
    public partial bool CanCollapse { get; internal set; }

    public void Expand() => IsExpanded = true;

    public void Collapse() => IsExpanded = false;

    [RelayCommand]
    private void ToggleExpanded() => IsExpanded = !IsExpanded;
}
