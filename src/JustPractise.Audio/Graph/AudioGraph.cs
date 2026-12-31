using JustPractise.Audio.Alarm;
using JustPractise.Audio.Metronome;
using JustPractise.Audio.Player;
using JustPractise.Audio.Tones;
using JustPractise.Core.Metronome;

namespace JustPractise.Audio.Graph;

/// <summary>
/// Der Audio-Callback: wendet die Befehle an, mischt Player, Metronom, die Töne der Übungen und den Klang des Übetimers und meldet den Status.
/// </summary>
/// <remarks>
/// Läuft auf dem Audio-Thread: keine Allokation, keine Sperre, kein I/O. Unabhängig von der Audio-Engine,
/// damit sich alles ohne Gerät testen lässt und der Callback bei Bedarf in nativen Code wandern kann.
/// Ersetzte Dateien gehen über <paramref name="retired"/> zurück und werden außerhalb freigegeben.
/// </remarks>
public sealed class AudioGraph(
    int channels,
    PlayerVoice player,
    ClickVoice click,
    CommandRing<AudioCommand> commands,
    CommandRing<RetiredTrack> retired,
    AudioStatus status,
    ToneVoice? tone = null,
    KeyVoice? keys = null,
    AlarmVoice? alarm = null)
{
    private readonly ToneVoice _tone = tone ?? new ToneVoice();

    private long _frame;
    private float _masterGain = 1f;
    private float _masterTarget = 1f;

    public int Channels { get; } = channels;

    /// <summary>Berechnet einen Block. <paramref name="buffer"/> ist interleaved mit <see cref="Channels"/> Kanälen.</summary>
    public void Render(Span<float> buffer)
    {
        while (commands.TryDequeue(out var command))
        {
            Apply(command);
        }

        buffer.Clear();
        player.Render(buffer, Channels);
        status.PublishPlayer(player.TrackId, player.Position, player.IsPlaying);
        _tone.Render(buffer, Channels);
        keys?.Render(buffer, Channels);
        alarm?.Render(buffer, Channels);

        if (click.Render(buffer, Channels, _frame) is { } beat)
        {
            status.PublishBeat(beat.Frame, beat.IndexInBar, beat.Skipped);
        }

        ApplyMaster(buffer);
        _frame += buffer.Length / Channels;
        status.PublishFrames(_frame);
    }

    /// <summary>Die Gesamtlautstärke, ganz am Ende der Mischung. Sie wechselt über einen Block hinweg, damit nichts knackt.</summary>
    private void ApplyMaster(Span<float> buffer)
    {
        var frames = buffer.Length / Channels;
        if (frames == 0 || (_masterGain == 1f && _masterTarget == 1f))
        {
            return;
        }

        var gain = _masterGain;
        var step = (_masterTarget - gain) / frames;
        _masterGain = _masterTarget;
        for (var frame = 0; frame < frames; frame++)
        {
            gain += step;
            for (var channel = 0; channel < Channels; channel++)
            {
                buffer[(frame * Channels) + channel] *= gain;
            }
        }
    }

    private void Apply(in AudioCommand command)
    {
        switch (command.Kind)
        {
            case AudioCommandKind.MetronomeStart:
                click.Clock.Start(_frame);
                status.PublishMetronome(true);
                break;
            case AudioCommandKind.MetronomeStop:
                click.Stop();
                status.PublishMetronome(false);
                break;
            case AudioCommandKind.MetronomeTempo:
                click.Clock.SetTempo((int)command.Number, _frame);
                break;
            case AudioCommandKind.MetronomeSound:
                if (command.Payload is ClickSound sound)
                {
                    click.SetSound(sound);
                }

                break;
            case AudioCommandKind.MetronomePreview:
                click.Preview(_frame);
                break;
            case AudioCommandKind.MetronomeSwing:
                click.Clock.Swing = command.Value;
                break;
            case AudioCommandKind.MetronomeSkipChance:
                click.Clock.SkipChance = command.Value;
                break;
            case AudioCommandKind.MetronomeAccents:
                click.Clock.Accents = new BeatAccents((uint)command.Number);
                break;
            case AudioCommandKind.MetronomeSubdivisions:
                click.Clock.SetSubdivisions((int)command.Number);
                break;
            case AudioCommandKind.MetronomeMeter:
                click.Clock.SetMeter(new Meter((int)command.Number, command.Second));
                break;
            case AudioCommandKind.MetronomeVolume:
                click.SetVolume((ClickLevel)command.Number, command.Value);
                break;
            case AudioCommandKind.PlayerLoad:
                player.Load(command.Payload as LoadedTrack, out var previous);
                if (previous is not null)
                {
                    // Ist die Rückgabe voll, räumt der Finalizer des Stretchers auf; die Blöcke holt sich der GC.
                    retired.TryEnqueue(new RetiredTrack(previous));
                }

                break;
            case AudioCommandKind.PlayerPlay:
                player.Play();
                break;
            case AudioCommandKind.PlayerPause:
                player.Pause();
                break;
            case AudioCommandKind.PlayerSeek:
                player.Seek(command.Number);
                break;
            case AudioCommandKind.PlayerTempo:
                player.SetTempo(command.Value);
                break;
            case AudioCommandKind.PlayerPitch:
                player.SetPitch(command.Value);
                break;
            case AudioCommandKind.PlayerVolume:
                player.SetVolume(command.Value);
                break;
            case AudioCommandKind.PlayerRange:
                player.SetRange(command.Number, command.Until);
                break;
            case AudioCommandKind.PlayerLoop:
                player.SetLoop(command.Number != 0);
                break;
            case AudioCommandKind.TonePlay:
                if (command.Payload is float[] samples)
                {
                    _tone.Play(samples, command.Second);
                }

                break;
            case AudioCommandKind.ToneVolume:
                _tone.SetVolume(command.Value);
                keys?.SetVolume(command.Value);
                break;
            case AudioCommandKind.KeyPress:
                if (command.Payload is float[] recording)
                {
                    keys?.Press((int)command.Number, command.Second, recording, command.Value);
                }

                break;
            case AudioCommandKind.KeyRelease:
                keys?.ReleaseKey((int)command.Number);
                break;
            case AudioCommandKind.KeyReleaseAll:
                keys?.ReleaseAll();
                break;
            case AudioCommandKind.AlarmPlay:
                alarm?.Play(command.Payload as float[]);
                break;
            case AudioCommandKind.AlarmVolume:
                alarm?.SetVolume(command.Value);
                break;
            case AudioCommandKind.MasterVolume:
                _masterTarget = Decibels.ToGain(command.Value);
                break;
            case AudioCommandKind.None:
            default:
                break;
        }
    }
}
