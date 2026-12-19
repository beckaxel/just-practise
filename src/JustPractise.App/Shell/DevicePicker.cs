using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace JustPractise.App.Shell;

/// <summary>Ein Gerät zur Wahl; ohne Namen das Standardgerät, alle oder keins.</summary>
public sealed record DeviceChoice(string? Name, string Label, bool IsSelected);

/// <summary>
/// Ein Gerät in der Statusleiste: was gerade gilt, und beim Anklicken die Geräte zur Wahl. <paramref name="list"/> nennt
/// sie, <paramref name="choose"/> wechselt.
/// </summary>
public sealed partial class DevicePicker(Func<IReadOnlyList<DeviceChoice>> list, Func<string?, Task> choose) : ObservableObject
{
    /// <summary>Das Gerät oder der Zustand, kurz.</summary>
    [ObservableProperty]
    public partial string Text { get; private set; } = "";

    /// <summary>Dasselbe ungekürzt, beim Zeigen.</summary>
    [ObservableProperty]
    public partial string Tip { get; private set; } = "";

    /// <summary>Etwas fehlt, z. B. das gewählte Gerät.</summary>
    [ObservableProperty]
    public partial bool IsWarning { get; private set; }

    /// <summary>Hervorgehoben, z. B. solange das Mikrofon offen ist.</summary>
    [ObservableProperty]
    public partial bool IsActive { get; private set; }

    /// <summary>Die Geräte zur Wahl, Stand des letzten <see cref="Refresh"/>.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<DeviceChoice> Choices { get; private set; } = [];

    /// <summary>Beim Aufklappen: die Geräte neu auflisten, es könnte eines angesteckt worden sein.</summary>
    public void Refresh() => Choices = list();

    public void Show(string text, string tip, bool isWarning = false, bool isActive = false) =>
        (Text, Tip, IsWarning, IsActive) = (text, tip, isWarning, isActive);

    [RelayCommand]
    private Task ChooseAsync(DeviceChoice choice) => choose(choice.Name);
}
