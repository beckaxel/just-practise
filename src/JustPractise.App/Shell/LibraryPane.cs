using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Shell;

/// <summary>
/// Die linke Seite neben dem Übungsbereich mit den Reitern Bibliothek und Trainings: per Trenner verstellbar und mit
/// einem Knopf auf eine schmale Leiste einklappbar; ausgeklappt hat sie wieder die letzte Breite. Breite, Zustand und
/// Reiter merkt sich das gerätespezifische Gedächtnis.
/// </summary>
public sealed partial class LibraryPane : ObservableObject
{
    public const double DefaultWidth = 400;
    public const double MinWidth = 260;
    public const double MaxWidth = 900;

    /// <summary>Breite der eingeklappten Leiste: Platz für einen Knopf in Fingergröße.</summary>
    public const double CollapsedWidth = 56;

    private readonly DataFileKeeper<DeviceMemory> _memory;

    public LibraryPane(DataFileKeeper<DeviceMemory> memory)
    {
        ArgumentNullException.ThrowIfNull(memory);
        _memory = memory;
        var layout = memory.Value.Layout;
        Width = Math.Clamp(layout.LibraryWidth ?? DefaultWidth, MinWidth, MaxWidth);
        IsCollapsed = layout.LibraryCollapsed;
        IsTrainings = layout.Sidebar == TrainingsTab;
    }

    private const string TrainingsTab = "trainings";

    /// <summary>Die Breite im ausgeklappten Zustand.</summary>
    public double Width { get; private set; }

    [ObservableProperty]
    public partial bool IsCollapsed { get; private set; }

    /// <summary>Der Reiter „Trainings“ ist gewählt; im Übungsbereich steht dann das Training statt des Players.</summary>
    [ObservableProperty]
    public partial bool IsTrainings { get; private set; }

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

    /// <summary>Klappt eine eingeklappte Bibliothek aus, z. B. nach einem Tipp in der Pfadzeile.</summary>
    public void Show()
    {
        if (IsCollapsed)
        {
            Toggle();
        }
    }

    /// <summary>Wechselt zum Reiter „Bibliothek“.</summary>
    [RelayCommand]
    public void ShowLibrary() => SetTab(trainings: false);

    /// <summary>Wechselt zum Reiter „Trainings“.</summary>
    [RelayCommand]
    public void ShowTrainings() => SetTab(trainings: true);

    private void SetTab(bool trainings)
    {
        if (IsTrainings == trainings)
        {
            return;
        }

        IsTrainings = trainings;
        Save();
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
            Sidebar = IsTrainings ? TrainingsTab : null,
        };
        return layout == value.Layout ? value : value with { Layout = layout };
    });
}
