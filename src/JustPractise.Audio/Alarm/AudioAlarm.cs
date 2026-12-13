using JustPractise.Audio.Metronome;
using JustPractise.Core.Timer;

namespace JustPractise.Audio.Alarm;

/// <summary>Bereitet den Klang des Übetimers im Hintergrund vor und schickt ihn an den Audio-Thread.</summary>
public sealed class AudioAlarm(AudioSession session) : IAlarm
{
    /// <summary>Längere eigene Dateien werden gekürzt: Es ist ein Signal, kein Stück.</summary>
    public const double MaxFileSeconds = 30;

    private int _call;

    /// <summary>Der zuletzt gespielte Klang; meist ist es beim nächsten Mal derselbe.</summary>
    private (TimerSound Sound, string? File, DateTime Written, float[] Samples)? _last;

    public async Task<AlarmStart?> PlayAsync(TimerSound sound, string? file)
    {
        var call = ++_call;
        var (samples, failed) = await PrepareAsync(sound, sound == TimerSound.Custom ? file : null);
        if (call != _call)
        {
            return null;
        }

        session.PlayAlarm(samples);
        return new AlarmStart(TimeSpan.FromSeconds((double)samples.Length / session.SampleRate), failed);
    }

    public void Silence()
    {
        _call++;
        session.PlayAlarm(null);
    }

    public void SetVolume(double volumeDb) => session.SetAlarmVolume(volumeDb);

    private async Task<(float[] Samples, bool Failed)> PrepareAsync(TimerSound sound, string? file)
    {
        // Wurde die Datei inzwischen ausgetauscht, wird sie neu gelesen.
        var written = file is null ? default : File.GetLastWriteTimeUtc(file);
        if (_last is { } last && last.Sound == sound && last.File == file && last.Written == written)
        {
            return (last.Samples, false);
        }

        var rate = session.SampleRate;
        if (sound == TimerSound.Custom)
        {
            var own = file is null ? null : await ClickFile.LoadAsync(session.Decoder, file, rate, MaxFileSeconds, CancellationToken.None);
            if (own is null)
            {
                return (await Task.Run(() => AlarmSound.Create(rate, TimerSound.Gong)), true);
            }

            AlarmSound.Finish(own, rate);
            _last = (sound, file, written, own);
            return (own, false);
        }

        var samples = await Task.Run(() => AlarmSound.Create(rate, sound));
        _last = (sound, file, written, samples);
        return (samples, false);
    }
}
