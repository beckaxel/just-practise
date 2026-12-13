using JustPractise.App.Instruments;
using JustPractise.App.Tests.Metronome;
using JustPractise.App.Timer;
using JustPractise.Core.DataFiles;
using JustPractise.Core.Settings;
using JustPractise.Core.Timer;
using JustPractise.Storage;

namespace JustPractise.App.Tests.Timer;

public sealed class TimerAlarmViewModelTests : IAsyncDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly ManualTime _time = new();
    private readonly FakeAlarm _player = new();
    private readonly FakeClickFilePicker _picker = new();
    private readonly InstrumentScope _scope = new();
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly TimerViewModel _timer;

    public TimerAlarmViewModelTests()
    {
        _settings = Settings();
        _timer = new TimerViewModel(_time, _settings);
    }

    public async ValueTask DisposeAsync()
    {
        await _settings.FlushAsync();
        _directory.Dispose();
    }

    private DataFileKeeper<AppSettings> Settings() =>
        new(new DataFileStore<AppSettings>(_directory.File("settings.json"), AppDataFiles.Settings));

    private TimerAlarmViewModel Create() => new(_timer, _player, _settings, _scope, _picker, _time);

    private void RunOut()
    {
        _timer.StartWith(1);
        _time.Advance(TimeSpan.FromSeconds(61));
        _timer.Tick();
        Assert.True(_timer.IsFinished);
    }

    [Fact]
    public void IsSilentUnlessSwitchedOn()
    {
        var alarm = Create();
        RunOut();
        Assert.False(alarm.IsEnabled);
        Assert.Empty(_player.Calls);
    }

    [Fact]
    public void RingsOnceWhenTheTimeIsUpAndStopsWhenTheTimerStartsAgain()
    {
        var alarm = Create();
        var lengths = new List<TimeSpan>();
        alarm.Sounding += lengths.Add;
        alarm.IsEnabled = true;
        RunOut();
        _timer.Tick();
        Assert.Equal(["play Gong"], _player.Calls);
        Assert.Equal([FakeAlarm.Length], lengths);
        Assert.True(alarm.IsPlaying);

        _timer.StartPause();
        Assert.Equal(["play Gong", "silence"], _player.Calls);
        Assert.False(alarm.IsPlaying);
    }

    [Fact]
    public async Task ChoosingASoundPlaysAndSavesIt()
    {
        var alarm = Create();
        alarm.IsEnabled = true;
        await alarm.UseBellCommand.ExecuteAsync(null);
        alarm.VolumeDb = -6;
        Assert.Equal(["play Bell"], _player.Calls);
        Assert.Equal(-6, _player.VolumeDb);

        await _settings.FlushAsync();
        var saved = Settings().Value.Timer.Sound;
        Assert.Equal((true, TimerSound.Bell, -6), (saved.IsEnabled, saved.EffectiveSound, saved.EffectiveVolumeDb));
    }

    [Fact]
    public void OwnFileIsAskedForOnceAndACancelledDialogKeepsTheSound()
    {
        var alarm = Create();
        alarm.UseCustomCommand.Execute(null);
        Assert.True(alarm.IsGong);

        _picker.Next = "/klang/hupe.wav";
        _player.FileFails = true;
        alarm.UseCustomCommand.Execute(null);
        Assert.True(alarm.IsCustom);
        Assert.True(alarm.IsUnreadable);
        Assert.Equal("hupe.wav", alarm.FileName);

        _picker.Next = null;
        _player.FileFails = false;
        alarm.UseBellCommand.Execute(null);
        alarm.UseCustomCommand.Execute(null);
        Assert.True(alarm.IsCustom);
        Assert.False(alarm.IsUnreadable);
    }

    [Fact]
    public async Task SharedAndOwnSettingsSurviveSwitchingBackAndForth()
    {
        var alarm = Create();
        alarm.IsEnabled = true;
        alarm.VolumeDb = -3;

        alarm.IsShared = false;
        Assert.Equal((true, -3), (alarm.IsEnabled, alarm.VolumeDb)); // erst einmal wie bisher
        alarm.VolumeDb = -10;
        _scope.Instrument = "floete";
        Assert.Equal(-3, alarm.VolumeDb);
        alarm.IsEnabled = false;
        alarm.VolumeDb = 0;

        alarm.IsShared = true;
        Assert.Equal((true, -3), (alarm.IsEnabled, alarm.VolumeDb));
        alarm.VolumeDb = -5;

        alarm.IsShared = false;
        Assert.Equal((false, 0), (alarm.IsEnabled, alarm.VolumeDb)); // ganz auf Standard und trotzdem eigen
        _scope.Instrument = null;
        Assert.Equal((true, -10), (alarm.IsEnabled, alarm.VolumeDb));

        await _settings.FlushAsync();
        var saved = Settings().Value.Timer;
        Assert.False(saved.SoundFor("floete").IsEnabled);
        Assert.Equal(-10, saved.SoundFor(null).EffectiveVolumeDb);
        Assert.Equal(-5, (saved with { SoundPerInstrument = null }).SoundFor("floete").EffectiveVolumeDb);
        Assert.Equal(-5, saved.WithoutInstrument("floete").SoundFor("floete").EffectiveVolumeDb);
    }

    [Fact]
    public void TryingTwiceStopsTheSound()
    {
        var alarm = Create();
        alarm.TryCommand.Execute(null);
        Assert.True(alarm.IsPlaying);
        _ = alarm.TryAsync();
        Assert.False(alarm.IsPlaying);
        Assert.Equal(["play Gong", "silence"], _player.Calls);
    }
}
