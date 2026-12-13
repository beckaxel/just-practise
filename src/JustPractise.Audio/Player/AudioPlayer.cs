using JustPractise.Audio.Analysis;
using JustPractise.Audio.Graph;
using JustPractise.Core.Analysis;
using JustPractise.Core.Waveform;

namespace JustPractise.Audio.Player;

/// <summary>
/// Der Player für die Oberfläche: lädt Dateien im Hintergrund und schickt Befehle an den Audio-Thread.
/// </summary>
public sealed class AudioPlayer(AudioSession session) : IPlayer
{
    private const int TrackIdMask = 0xFFFF;

    private CancellationTokenSource? _loading;
    private CancellationTokenSource? _analyzing;
    private LoadedTrack? _current;
    private string? _path;
    private int _nextId;

    public PlayerState State
    {
        get
        {
            if (_current is not { } track)
            {
                return default;
            }

            var info = session.Status.Player;
            var mine = info.TrackId == (track.Id & TrackIdMask);
            var rate = track.Audio.SampleRate;
            return new PlayerState(
                _path,
                mine && info.IsPlaying,
                TimeSpan.FromSeconds((double)(mine ? info.Position : 0) / rate),
                track.Audio.Duration,
                track.Audio.IsComplete,
                track.Waveform.IsCompletedSuccessfully ? track.Waveform.Result : null,
                track.Analysis.IsCompletedSuccessfully ? track.Analysis.Result : null);
        }
    }

    public async Task LoadAsync(string path, bool analyze = false, CancellationToken cancellationToken = default)
    {
        StopAnalyzing();
        if (_loading is not null)
        {
            await _loading.CancelAsync();
        }

        using var loading = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _loading = loading;
        try
        {
            var analyzing = analyze ? _analyzing = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken) : null;
            var track = await OpenAsync(path, analyzing, loading);
            _current = track;
            _path = path;
            session.LoadTrack(track);
        }
        finally
        {
            if (_loading == loading)
            {
                _loading = null;
            }
        }
    }

    /// <summary>Startet das Decodieren und liefert die Datei, sobald sie abspielbar ist.</summary>
    private async Task<LoadedTrack> OpenAsync(string path, CancellationTokenSource? analyzing, CancellationTokenSource loading)
    {
        var token = loading.Token;
        var opened = new TaskCompletionSource<DecodedAudio>(TaskCreationOptions.RunContinuationsAsynchronously);
        DecodedAudio? audio = null;
        var waveform = new TaskCompletionSource<WaveformPeaks?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var analysis = new TaskCompletionSource<PieceAnalysis?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var decoding = Task.Run(
            () =>
            {
                try
                {
                    session.Decoder.Decode(
                        path,
                        session.Pool,
                        decoded =>
                        {
                            audio = decoded;
                            opened.TrySetResult(decoded);
                        },
                        token);

                    // Im selben Task, damit die Blöcke erst danach freigegeben werden (siehe AudioSession.Retire).
                    if (audio is not null)
                    {
                        waveform.TrySetResult(WaveformReader.Read(audio, token));
                        if (analyzing is not null)
                        {
                            analysis.TrySetResult(Analyze(audio, analyzing.Token));
                        }
                    }
                }
                finally
                {
                    // Auch bei Abbruch oder Fehler mitten in der Datei: Was da ist, gilt als fertig.
                    audio?.Complete();
                    waveform.TrySetResult(null);
                    analysis.TrySetResult(null);
                }
            },
            CancellationToken.None);
        _ = decoding.ContinueWith(task => task.Exception, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);

        if (await Task.WhenAny(opened.Task, decoding) == decoding && !opened.Task.IsCompleted)
        {
            await decoding; // wirft den Grund, z. B. FileNotFoundException oder InvalidDataException
        }

        var decoded = await opened.Task;
        try
        {
            var track = await Task.Run(
                () =>
                {
                    token.ThrowIfCancellationRequested();
                    var id = Interlocked.Increment(ref _nextId);
                    var stretch = new StretchVoice(decoded.Channels, decoded.SampleRate, session.SampleRate);
                    return new LoadedTrack(id, decoded, stretch) { Decoding = decoding, Waveform = waveform.Task, Analysis = analysis.Task };
                },
                token);
            token.ThrowIfCancellationRequested();
            return track;
        }
        catch
        {
            await loading.CancelAsync();
            _ = decoding.ContinueWith(_ => decoded.Release(), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
            throw;
        }
    }

    /// <summary>Die Analyse ist nur eine Zugabe: Wird sie abgebrochen, fehlt sie einfach.</summary>
    private static PieceAnalysis? Analyze(DecodedAudio audio, CancellationToken cancellationToken)
    {
        try
        {
            return PieceAnalyzer.Analyze(audio, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return null;
        }
    }

    /// <summary>Ein anderes Stück wird gewählt: Was vom vorigen noch fehlt, braucht niemand mehr.</summary>
    private void StopAnalyzing()
    {
        _analyzing?.Cancel();
        _analyzing = null;
    }

    public void Unload()
    {
        StopAnalyzing();
        _loading?.Cancel();
        _current = null;
        _path = null;
        session.LoadTrack(null);
    }

    public void Play() => SendIfLoaded(AudioCommand.PlayerPlay());

    public void Pause() => SendIfLoaded(AudioCommand.PlayerPause());

    public void Seek(TimeSpan position)
    {
        if (_current is { } track)
        {
            session.Send(AudioCommand.PlayerSeek((long)Math.Max(0, position.TotalSeconds * track.Audio.SampleRate)));
        }
    }

    public void ToStart() => Seek(TimeSpan.Zero);

    public void SetRange(TimeSpan start, TimeSpan? until)
    {
        if (_current is { } track)
        {
            var rate = track.Audio.SampleRate;
            session.Send(AudioCommand.PlayerRange(
                (long)Math.Max(0, start.TotalSeconds * rate),
                until is { } end ? (long)Math.Max(0, end.TotalSeconds * rate) : long.MaxValue));
        }
    }

    public void SetLoop(bool repeat) => SendIfLoaded(AudioCommand.PlayerLoop(repeat));

    public void SetTempo(double tempo) => session.SetPlayerTempo(tempo);

    public void SetPitch(double semitones) => session.SetPlayerPitch(semitones);

    public void SetVolume(double volumeDb) => session.SetPlayerVolume(volumeDb);

    private void SendIfLoaded(AudioCommand command)
    {
        if (_current is not null)
        {
            session.Send(command);
        }
    }
}
