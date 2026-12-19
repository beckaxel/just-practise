using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Practice;

/// <summary>
/// Die Überschrift einer Gruppe, die sich auf- und zuklappen lässt. Zugeklappt sagt sie, was darin gewählt ist. Ob sie
/// offen ist, bleibt pro Rechner gemerkt.
/// </summary>
public sealed partial class Foldout : ObservableObject
{
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly bool _isOpenByDefault;

    /// <param name="name">unter diesem Namen gemerkt, z. B. <c>scales.modes</c></param>
    public Foldout(DataFileKeeper<DeviceMemory> memory, string name, bool isOpenByDefault)
    {
        ArgumentNullException.ThrowIfNull(memory);
        _memory = memory;
        _isOpenByDefault = isOpenByDefault;
        Name = name;
        IsOpen = memory.Value.Layout.IsGroupOpen(name, isOpenByDefault);
    }

    public string Name { get; }

    [ObservableProperty]
    public partial string Title { get; set; } = "";

    /// <summary>Was in der Gruppe gewählt ist; leer, wenn nichts.</summary>
    [ObservableProperty]
    public partial string Selection { get; set; } = "";

    [ObservableProperty]
    public partial bool IsOpen { get; private set; }

    [RelayCommand]
    private void Toggle()
    {
        IsOpen = !IsOpen;
        _memory.Update(memory => memory with { Layout = memory.Layout.WithGroup(Name, IsOpen, _isOpenByDefault) });
    }
}
