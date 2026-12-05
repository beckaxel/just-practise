using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Shell;

/// <summary>Die Tabs der Seitenleiste.</summary>
public enum SidebarTab
{
    Library,
    Tools,
}

/// <summary>
/// Die Seitenleiste neben dem Arbeitsbereich mit den Tabs „Bibliothek“ und „Werkzeuge“: per Trenner verstellbar und
/// mit einem Knopf auf eine schmale Leiste einklappbar; ausgeklappt hat sie wieder die letzte Breite. Breite, Zustand
/// und Tab merkt sich das gerätespezifische Gedächtnis.
/// </summary>
public sealed partial class Sidebar : ObservableObject
{
    public const double DefaultWidth = 400;
    public const double MinWidth = 260;
    public const double MaxWidth = 900;

    /// <summary>Breite der eingeklappten Leiste: Platz für einen Knopf in Fingergröße.</summary>
    public const double CollapsedWidth = 56;

    private const string ToolsTabName = "tools";

    private readonly DataFileKeeper<DeviceMemory> _memory;

    public Sidebar(DataFileKeeper<DeviceMemory> memory)
    {
        ArgumentNullException.ThrowIfNull(memory);
        _memory = memory;
        var layout = memory.Value.Layout;
        Width = Math.Clamp(layout.LibraryWidth ?? DefaultWidth, MinWidth, MaxWidth);
        IsCollapsed = layout.LibraryCollapsed;
        Tab = layout.SidebarTab == ToolsTabName ? SidebarTab.Tools : SidebarTab.Library;
    }

    /// <summary>Die Breite im ausgeklappten Zustand.</summary>
    public double Width { get; private set; }

    [ObservableProperty]
    public partial bool IsCollapsed { get; private set; }

    /// <summary>Der gewählte Tab.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLibrary), nameof(IsTools))]
    public partial SidebarTab Tab { get; private set; }

    public bool IsLibrary => Tab == SidebarTab.Library;

    public bool IsTools => Tab == SidebarTab.Tools;

    /// <summary>Nach dem Ziehen am Trenner: die neue Breite merken.</summary>
    public void Resized(double width)
    {
        if (IsCollapsed)
        {
            return;
        }

        Width = Math.Clamp(Math.Round(width), MinWidth, MaxWidth);
        Save();
    }

    /// <summary>Zeigt die Bibliothek, z. B. nach einem Tipp in der Pfadzeile: wechselt zum Tab und klappt aus.</summary>
    public void ShowLibrary() => Show(SidebarTab.Library);

    [RelayCommand]
    private void ShowLibraryTab() => Select(SidebarTab.Library);

    [RelayCommand]
    private void ShowToolsTab() => Select(SidebarTab.Tools);

    private void Show(SidebarTab tab)
    {
        Select(tab);
        if (IsCollapsed)
        {
            Toggle();
        }
    }

    private void Select(SidebarTab tab)
    {
        if (Tab != tab)
        {
            Tab = tab;
            Save();
        }
    }

    [RelayCommand]
    private void Toggle()
    {
        IsCollapsed = !IsCollapsed;
        Save();
    }

    private void Save() => _memory.Update(value =>
    {
        var layout = value.Layout with
        {
            LibraryWidth = Width == DefaultWidth ? null : Width,
            LibraryCollapsed = IsCollapsed,
            SidebarTab = Tab == SidebarTab.Tools ? ToolsTabName : null,
        };
        return layout == value.Layout ? value : value with { Layout = layout };
    });
}
