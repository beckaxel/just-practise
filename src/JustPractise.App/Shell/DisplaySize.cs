using CommunityToolkit.Mvvm.ComponentModel;
using JustPractise.App.Practice;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Shell;

/// <summary>
/// Wie groß die App alles zeigt, in Prozent und zusätzlich zur Skalierung des Systems. Gehört zum Bildschirm und steht
/// deshalb im gerätespezifischen Gedächtnis. Eine Änderung gilt sofort (<see cref="Controls.DisplayScaler"/>).
/// </summary>
public sealed class DisplaySize : ObservableObject
{
    private readonly DataFileKeeper<DeviceMemory> _memory;

    public DisplaySize(DataFileKeeper<DeviceMemory> memory)
    {
        ArgumentNullException.ThrowIfNull(memory);
        _memory = memory;
        Options = new OptionList(DeviceMemory.DisplayPercents, Change);
        Options.Describe(percent => $"{percent} %");
        Options.Load(memory.Value.EffectiveDisplayPercent);
    }

    /// <summary>Die festen Werte zur Wahl, in Prozent.</summary>
    public OptionList Options { get; }

    /// <summary>Der Faktor für die Oberfläche; 1 heißt so groß, wie das System es vorgibt.</summary>
    public double Scale => _memory.Value.EffectiveDisplayPercent / 100.0;

    private void Change(int percent)
    {
        _memory.Update(memory => memory.WithDisplayPercent(percent));
        OnPropertyChanged(nameof(Scale));
    }
}
