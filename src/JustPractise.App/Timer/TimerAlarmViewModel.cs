using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Instruments;
using JustPractise.App.Metronome;
using JustPractise.Audio;
using JustPractise.Core.Settings;
using JustPractise.Core.Timer;
using JustPractise.Storage;

namespace JustPractise.App.Timer;

/// <summary>
/// Der Klang des Übetimers: ob er beim Ablaufen klingt, womit und wie laut, und ob das für alle Instrumente gilt oder
/// jedes seinen eigenen hat. Beim Umschalten geht keine der beiden Einstellungen verloren.
/// </summary>
/// <remarks>Aufrufe kommen vom UI-Thread.</remarks>
public sealed partial class TimerAlarmViewModel : ObservableObject
{
    private readonly TimerViewModel _timer;
    private readonly IAlarm _alarm;
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly InstrumentScope _scope;
    private readonly IClickFilePicker _picker;
    private readonly TimeProvider _time;
    private bool _loading;
    private int _call;

    /// <summary>Der abgelaufene Timer klingt, nicht die Probe in den Einstellungen.</summary>
    private bool _ringing;

    public TimerAlarmViewModel(
        TimerViewModel timer, IAlarm alarm, DataFileKeeper<AppSettings> settings, InstrumentScope scope, IClickFilePicker picker, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(timer);
        ArgumentNullException.ThrowIfNull(scope);
        _timer = timer;
        _alarm = alarm;
        _settings = settings;
        _scope = scope;
        _picker = picker;
        _time = time;
        Load();
        scope.PropertyChanged += (_, _) => Load();
        timer.PropertyChanged += OnTimerChanged;
    }

    /// <summary>Es klingt gleich etwas, so lange wie angegeben; das Mikrofon der Übungen hört dann weg.</summary>
    public event Action<TimeSpan>? Sounding;

    public const double MinVolumeDb = TimerSoundSettings.MinVolumeDb;
    public const double MaxVolumeDb = TimerSoundSettings.MaxVolumeDb;

    /// <summary>Der Timer meldet sich beim Ablaufen; sonst bleibt er still.</summary>
    [ObservableProperty]
    public partial bool IsEnabled { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAlarmClock), nameof(IsGong), nameof(IsBell), nameof(IsCustom))]
    public partial TimerSound Sound { get; private set; }

    public bool IsAlarmClock => Sound == TimerSound.AlarmClock;

    public bool IsGong => Sound == TimerSound.Gong;

    public bool IsBell => Sound == TimerSound.Bell;

    public bool IsCustom => Sound == TimerSound.Custom;

    /// <summary>Die eigene Audiodatei.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FileName))]
    public partial string? File { get; private set; }

    public string FileName => Path.GetFileName(File) ?? "";

    /// <summary>Die eigene Datei ließ sich beim letzten Mal nicht lesen; es klingt der Gong.</summary>
    [ObservableProperty]
    public partial bool IsUnreadable { get; private set; }

    [ObservableProperty]
    public partial double VolumeDb { get; set; }

    /// <summary>Diese Einstellungen gelten für alle Instrumente; sonst hat jedes seine eigenen.</summary>
    [ObservableProperty]
    public partial bool IsShared { get; set; }

    /// <summary>Es klingt gerade; der Knopf hält es dann an.</summary>
    [ObservableProperty]
    public partial bool IsPlaying { get; private set; }

    private TimerSoundSettings Saved => _settings.Value.Timer.SoundFor(_scope.Instrument);

    [RelayCommand]
    private Task UseAlarmClockAsync() => UseAsync(TimerSound.AlarmClock);

    [RelayCommand]
    private Task UseGongAsync() => UseAsync(TimerSound.Gong);

    [RelayCommand]
    private Task UseBellAsync() => UseAsync(TimerSound.Bell);

    /// <summary>Nimmt die eigene Datei; gibt es noch keine, fragt der Dialog danach.</summary>
    [RelayCommand]
    private Task UseCustomAsync() => File is null ? ChooseFileAsync() : UseAsync(TimerSound.Custom);

    [RelayCommand]
    private async Task ChooseFileAsync()
    {
        if (await _picker.PickAsync() is { } path)
        {
            File = path;
            Change(sound => sound with { File = path });
            await UseAsync(TimerSound.Custom);
        }
    }

    /// <summary>Zum Anhören; noch ein Tipp hält den Klang an.</summary>
    [RelayCommand]
    public Task TryAsync()
    {
        if (IsPlaying)
        {
            Silence();
            return Task.CompletedTask;
        }

        return PlayAsync();
    }

    [RelayCommand]
    private void ResetVolume() => VolumeDb = 0;

    /// <summary>Hält den Klang an, z. B. wenn die Einstellungen schließen.</summary>
    public void Silence()
    {
        _call++;
        _ringing = false;
        if (IsPlaying)
        {
            _alarm.Silence();
            IsPlaying = false;
        }
    }

    /// <summary>Stellt ein und spielt den Klang gleich zur Probe.</summary>
    private Task UseAsync(TimerSound sound)
    {
        Sound = sound;
        IsUnreadable = false;
        Change(saved => saved.WithSound(sound));
        return PlayAsync();
    }

    private async Task PlayAsync()
    {
        var call = ++_call;
        IsPlaying = true;
        if (await _alarm.PlayAsync(Sound, File) is not { } start || call != _call)
        {
            return;
        }

        IsUnreadable = start.FileFailed;
        Sounding?.Invoke(start.Length);
        _ = WaitForEndAsync(call, start.Length); // Nicht abwarten: Solange ein Befehl läuft, wäre sein Knopf gesperrt.
    }

    private async Task WaitForEndAsync(int call, TimeSpan length)
    {
        await Task.Delay(length, _time);
        if (call == _call)
        {
            IsPlaying = false;
            _ringing = false;
        }
    }

    private void OnTimerChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(TimerViewModel.Phase))
        {
            return;
        }

        if (_timer.IsFinished && IsEnabled)
        {
            _ringing = true;
            _ = PlayAsync();
        }
        else if (_ringing)
        {
            Silence(); // Neu gestartet: Der Klang hat seinen Zweck erfüllt.
        }
    }

    /// <summary>Zeigt, was gerade gilt, ohne es wieder zu schreiben.</summary>
    private void Load()
    {
        Silence();
        _loading = true;
        var saved = Saved;
        IsShared = _settings.Value.Timer.SoundPerInstrument != true;
        IsEnabled = saved.IsEnabled;
        Sound = saved.EffectiveSound;
        File = saved.File;
        IsUnreadable = false;
        VolumeDb = saved.EffectiveVolumeDb;
        _alarm.SetVolume(VolumeDb);
        _loading = false;
    }

    partial void OnIsEnabledChanged(bool value) => Change(sound => sound.WithEnabled(value));

    partial void OnVolumeDbChanged(double value)
    {
        if (!_loading)
        {
            _alarm.SetVolume(value);
            Change(sound => sound.WithVolumeDb(value));
        }
    }

    partial void OnIsSharedChanged(bool value)
    {
        if (!_loading)
        {
            _settings.Update(settings => settings with { Timer = settings.Timer with { SoundPerInstrument = value ? null : true } });
            Load();
        }
    }

    private void Change(Func<TimerSoundSettings, TimerSoundSettings> change)
    {
        if (_loading)
        {
            return;
        }

        var instrument = _scope.Instrument;
        _settings.Update(settings =>
        {
            var before = settings.Timer.SoundFor(instrument);
            var after = change(before);
            return after == before ? settings : settings with { Timer = settings.Timer.WithSoundFor(instrument, after) };
        });
    }
}
