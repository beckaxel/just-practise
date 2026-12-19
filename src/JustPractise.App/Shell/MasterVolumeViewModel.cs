using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Localization;
using JustPractise.Audio;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Shell;

/// <summary>
/// Die Gesamtlautstärke in der Statusleiste: über Player, Metronom, Tönen und Übetimer, ohne ihr Verhältnis zu ändern. Ein
/// MIDI-Gerät klingt selbst und hat seine eigene. Ganz links ist stumm, ebenso nach einem Klick auf das Symbol; das gilt
/// nur bis zum Beenden, damit die App nicht unbemerkt stumm startet.
/// </summary>
public sealed partial class MasterVolumeViewModel : ObservableObject
{
    public const double MinDb = -40;
    public const double MaxDb = 0;

    private readonly IAudioDevice _device;
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly Translator _translator;
    private double _audibleDb = MaxDb;

    public MasterVolumeViewModel(IAudioDevice device, DataFileKeeper<DeviceMemory> memory, Translator translator)
    {
        ArgumentNullException.ThrowIfNull(device);
        ArgumentNullException.ThrowIfNull(memory);
        ArgumentNullException.ThrowIfNull(translator);
        _device = device;
        _memory = memory;
        _translator = translator;
        translator.PropertyChanged += (_, _) => OnPropertyChanged(nameof(Text));
        VolumeDb = Math.Clamp(memory.Value.MasterVolumeDb ?? MaxDb, MinDb, MaxDb);
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Text), nameof(IsSilent))]
    public partial double VolumeDb { get; set; }

    /// <summary>Mit dem Symbol stummgeschaltet; der Regler behält seine Stelle.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Text), nameof(IsSilent))]
    public partial bool IsMuted { get; private set; }

    /// <summary>Es kommt kein Ton, weil stummgeschaltet ist oder der Regler ganz links steht.</summary>
    public bool IsSilent => IsMuted || VolumeDb <= MinDb;

    /// <summary>Z. B. „−6 dB“ oder „stumm“.</summary>
    public string Text => IsSilent ? _translator.Get("status.silent") : VolumeDb.ToString("0;−0;0", CultureInfo.InvariantCulture) + " dB";

    [RelayCommand]
    private void Reset()
    {
        IsMuted = false;
        VolumeDb = MaxDb;
    }

    /// <summary>Schaltet stumm oder wieder laut; stand der Regler ganz links, geht er zurück auf die letzte hörbare Stelle.</summary>
    [RelayCommand]
    private void ToggleMute()
    {
        if (!IsSilent)
        {
            IsMuted = true;
            return;
        }

        IsMuted = false;
        if (IsSilent)
        {
            VolumeDb = _audibleDb;
        }
    }

    partial void OnIsMutedChanged(bool value) => Apply();

    private void Apply() => _device.SetMasterVolume(IsSilent ? double.NegativeInfinity : VolumeDb);

    partial void OnVolumeDbChanged(double value)
    {
        if (value > MinDb)
        {
            _audibleDb = value;
        }

        IsMuted = false; // wer am Regler zieht, will etwas hören
        Apply();
        double? saved = value >= MaxDb ? null : value;
        _memory.Update(memory => memory.MasterVolumeDb == saved ? memory : memory with { MasterVolumeDb = saved });
    }
}
