using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.Core.Pieces;
using JustPractise.Core.Settings;

namespace JustPractise.App.Player;

/// <summary>
/// Die Tonhöhe des Stücks: transponiert in Halbtönen, dazu auf Wunsch die Feinstimmung, die eine neben dem Kammerton
/// liegende Aufnahme geraderückt. Beides gehört zur Datei und steht in der Sidecar-Datei.
/// </summary>
public sealed partial class TransposeViewModel : ObservableObject
{
    /// <summary>Ab so viel Cent neben dem Kammerton gibt es etwas zu stimmen.</summary>
    public const int MinCents = 10;

    private Action<Func<FileSettings, FileSettings>>? _save;

    /// <summary>Um so viele Halbtöne klingt das Stück höher (oder tiefer) als aufgenommen.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Text), nameof(IsTransposed), nameof(Pitch))]
    [NotifyCanExecuteChangedFor(nameof(UpCommand), nameof(DownCommand))]
    public partial int Semitones { get; private set; }

    /// <summary>Die Abweichung vom Kammerton wird ausgeglichen.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Pitch))]
    public partial bool IsFineTuned { get; private set; }

    /// <summary>So weit liegt die Aufnahme neben dem Kammerton des Stimmgeräts; 0, solange es unbekannt ist.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDeviation), nameof(Pitch))]
    public partial double DeviationCents { get; private set; }

    public bool HasDeviation => Math.Abs(DeviationCents) >= MinCents;

    public bool IsTransposed => Semitones != 0;

    /// <summary>Die Halbtöne mit Vorzeichen, z. B. „+3“.</summary>
    public string Text => Semitones switch
    {
        > 0 => $"+{Semitones}",
        < 0 => $"−{-Semitones}",
        _ => "0",
    };

    /// <summary>Was der Player einstellt, in Halbtönen mit der Feinstimmung.</summary>
    public double Pitch => Semitones - (IsFineTuned && HasDeviation ? DeviationCents / 100 : 0);

    /// <summary>Zeigt ein geladenes Stück.</summary>
    public void Show(FileSettings settings, Action<Func<FileSettings, FileSettings>> save)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _save = save;
        Semitones = settings.EffectiveTranspose;
        IsFineTuned = settings.FineTune == true;
    }

    /// <summary>Kein Stück, oder es lädt noch.</summary>
    public void Reset()
    {
        _save = null;
        Semitones = 0;
        IsFineTuned = false;
        DeviationCents = 0;
    }

    /// <summary>Die Stimmung der Aufnahme ist bekannt, oder der Kammerton ist ein anderer.</summary>
    /// <param name="cents">die Abweichung der Aufnahme von A = 440 Hz; <c>null</c>, solange sie nicht erkannt ist</param>
    public void ShowTuning(int? cents, double referenceHz)
    {
        if (cents is not { } value)
        {
            DeviationCents = 0;
            return;
        }

        // Auf den nächsten Halbton bezogen, wie die Erkennung selbst: −50 bis +50 Cent.
        var deviation = value - (1200 * Math.Log2(referenceHz / TunerSettings.DefaultReferenceHz));
        DeviationCents = deviation - (100 * Math.Round(deviation / 100));
    }

    /// <summary>Transponiert auf kürzestem Weg, sodass <paramref name="from"/> wie <paramref name="to"/> klingt (Tonklassen).</summary>
    public void TransposeTo(int from, int to)
    {
        var up = (((to - from) % 12) + 12) % 12;
        Set(up >= 6 ? up - 12 : up);
    }

    [RelayCommand(CanExecute = nameof(CanGoUp))]
    private void Up() => Set(Semitones + 1);

    [RelayCommand(CanExecute = nameof(CanGoDown))]
    private void Down() => Set(Semitones - 1);

    [RelayCommand]
    private void Original() => Set(0);

    [RelayCommand]
    private void ToggleFineTune()
    {
        if (_save is not null)
        {
            IsFineTuned = !IsFineTuned;
            _save(settings => settings.WithFineTune(IsFineTuned));
        }
    }

    private bool CanGoUp => Semitones < FileSettings.MaxTranspose;

    private bool CanGoDown => Semitones > -FileSettings.MaxTranspose;

    private void Set(int semitones)
    {
        if (_save is not null)
        {
            Semitones = Math.Clamp(semitones, -FileSettings.MaxTranspose, FileSettings.MaxTranspose);
            _save(settings => settings.WithTranspose(Semitones));
        }
    }
}
