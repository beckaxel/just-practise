using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Shell;

/// <summary>
/// Die linke Seite neben dem Übungsbereich mit den Reitern Bibliothek und Übungen, in der neuen Oberfläche mit der Liste
/// des gewählten Modus: per Trenner verstellbar und mit einem Knopf auf eine schmale Leiste einklappbar; ausgeklappt hat
/// sie wieder die letzte Breite. Breite, Zustand und Reiter oder Modus merkt sich das gerätespezifische Gedächtnis.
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
        Mode = layout.Sidebar switch
        {
            TechniqueTab => AppMode.Technique,
            ExercisesTab => AppMode.Theory,
            _ => AppMode.PlayAlong,
        };
    }

    private const string TechniqueTab = "technique";
    private const string ExercisesTab = "exercises"; // hieß früher so; die Dateien behalten den Namen

    /// <summary>Die Breite im ausgeklappten Zustand.</summary>
    public double Width { get; private set; }

    [ObservableProperty]
    public partial bool IsCollapsed { get; private set; }

    /// <summary>Der Modus der neuen Oberfläche. Die bisherige kennt „Technik“ nicht und zeigt dann die Bibliothek.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPlayAlong), nameof(IsTechnique), nameof(IsExercises))]
    public partial AppMode Mode { get; private set; }

    public bool IsPlayAlong => Mode == AppMode.PlayAlong;

    public bool IsTechnique => Mode == AppMode.Technique;

    /// <summary>Der Reiter „Übungen“ oder der Modus „Theorie“ ist gewählt; im Übungsbereich steht dann die Übung statt des Players.</summary>
    public bool IsExercises => Mode == AppMode.Theory;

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

    /// <summary>Wechselt zum Reiter „Bibliothek“ oder in den Modus „Mitspielen“.</summary>
    [RelayCommand]
    public void ShowLibrary() => SetMode(AppMode.PlayAlong);

    /// <summary>Wechselt in den Modus „Technik“.</summary>
    [RelayCommand]
    public void ShowTechnique() => SetMode(AppMode.Technique);

    /// <summary>Wechselt zum Reiter „Übungen“ oder in den Modus „Theorie“.</summary>
    [RelayCommand]
    public void ShowExercises() => SetMode(AppMode.Theory);

    private void SetMode(AppMode mode)
    {
        if (Mode == mode)
        {
            return;
        }

        Mode = mode;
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
            Sidebar = Mode switch
            {
                AppMode.Technique => TechniqueTab,
                AppMode.Theory => ExercisesTab,
                _ => null,
            },
        };
        return layout == value.Layout ? value : value with { Layout = layout };
    });
}
