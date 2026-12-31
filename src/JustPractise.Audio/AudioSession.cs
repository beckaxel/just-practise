using System.Diagnostics;
using System.Globalization;
using JustPractise.Audio.Engine;
using JustPractise.Audio.Graph;
using JustPractise.Audio.Metronome;
using JustPractise.Audio.Player;
using JustPractise.Core.Metronome;

namespace JustPractise.Audio;

/// <summary>
/// Hält Ausgabegerät, Audio-Callback, Befehls- und Rückgabe-Ring sowie den Blockpool zusammen.
/// </summary>
/// <remarks>
/// Das Gerät läuft mit der Rate seines Mischers und bleibt offen, auch wenn Dateien mit anderer Rate geladen
/// werden; der Stretcher des Players rechnet um. So rechnet weder miniaudio (nur linear) noch das System um, und
/// die Callbacks kommen gleichmäßig. Vor dem Öffnen rechnet die Sitzung einige Blöcke ins Leere, damit JIT und
/// erste Berechnungen nicht im echten Callback anfallen.
/// Ersetzte Dateien werden regelmäßig freigegeben, aber erst, wenn ihr Decoder fertig ist.
/// </remarks>
public sealed class AudioSession : IAudioDevice, IDisposable
{
    public const int Channels = 2;

    private const int WarmUpBlocks = 50;
    private const int WarmUpBlockFrames = 480;
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromMilliseconds(200);

    private readonly IAudioOutput _output;
    private readonly Lock _lock = new();
    private readonly Lock _cleanupLock = new();
    private readonly CommandRing<AudioCommand> _commands = new(256);
    private readonly CommandRing<RetiredTrack> _retired = new(64);
    private readonly ITimer _cleanup;

    private PlayerVoice? _player;
    private AudioCallback? _callback;
    private LoadedTrack? _current;
    private int _bpm = 120;
    private Meter _meter = Meter.FourFour;
    private int _subdivisions = 1;
    private BeatAccents _accents = BeatAccents.First;
    private double _swing = BeatClock.StraightSwing;
    private double _skipChance;
    private ClickSet _clickSet = ClickSet.Click;
    private readonly double[] _metronomeVolumeDb =
        [ClickLevels.DefaultDb(ClickLevel.Beat), ClickLevels.DefaultDb(ClickLevel.Accent), ClickLevels.DefaultDb(ClickLevel.Subdivision)];
    private bool _metronomeRunning;
    private const int MaxTones = 64;
    private readonly Dictionary<(int SampleRate, string Frequencies), float[]> _tones = [];
    private double _toneVolumeDb;
    private double _alarmVolumeDb;
    private double _masterVolumeDb;
    private double _playerTempo = 1.0;
    private double _playerPitch;
    private double _playerVolumeDb;

    public AudioSession(IAudioOutput output, IAudioDecoder decoder, TimeProvider timeProvider)
    {
        _output = output;
        Decoder = decoder;
        Monitor = new CallbackMonitor(output.Period);
        var sampleRate = output.MixSampleRate;
        WarmUp(sampleRate);
        lock (_lock)
        {
            Rebuild(sampleRate);
        }

        _cleanup = timeProvider.CreateTimer(_ => ReleaseRetired(), null, CleanupInterval, CleanupInterval);
    }

    public IAudioDecoder Decoder { get; }

    public BlockPool Pool { get; } = new();

    public AudioStatus Status { get; } = new();

    public CallbackMonitor Monitor { get; }

    public int SampleRate { get; private set; }

    public string? DeviceName => _output.DeviceName;

    bool IAudioDevice.IsAvailable => _output.HasDevice;

    string? IAudioDevice.Name => _output.DeviceName;

    long IAudioDevice.LateCallbacks => Monitor.LateCallbacks;

    IReadOnlyList<string> IAudioDevice.DeviceNames() => _output.DeviceNames();

    /// <remarks>
    /// Mischung und Datei bleiben, wie sie sind, deshalb auch ihre Rate. Mischt das neue Gerät mit einer anderen, rechnet
    /// bis zum nächsten Start der App das System oder miniaudio um.
    /// </remarks>
    public bool UseDevice(string? name)
    {
        lock (_lock)
        {
            var previous = _output.SelectedDevice;
            Reopen(name);
            if (_output.HasDevice)
            {
                return true;
            }

            Reopen(previous);
            return false;
        }
    }

    private void Reopen(string? name)
    {
        _output.Close();
        Monitor.Restart();
        _output.SelectedDevice = name;
        _output.Open(SampleRate, Channels, _callback!);
    }

    internal bool MetronomeRunning => _metronomeRunning;

    internal int Bpm => _bpm;

    internal Meter Meter => _meter;

    internal int Subdivisions => _subdivisions;

    internal BeatAccents Accents => _accents;

    internal double Swing => _swing;

    internal double SkipChance => _skipChance;

    internal ClickSet ClickSet => _clickSet;

    /// <summary>Gibt Dateien frei, die der Audio-Thread zurückgegeben hat. Läuft regelmäßig von selbst.</summary>
    public void ReleaseRetired()
    {
        lock (_cleanupLock)
        {
            while (_retired.TryDequeue(out var retired))
            {
                Retire(retired.Track);
            }
        }
    }

    public void Dispose()
    {
        _cleanup.Dispose();
        lock (_lock)
        {
            _output.Close();
            DrainCommands();
            RetirePlayerTrack();
        }

        ReleaseRetired();
        Pool.Dispose();
    }

    internal void LoadTrack(LoadedTrack? track)
    {
        lock (_lock)
        {
            _current = track;
            Send(AudioCommand.PlayerLoad(track));
        }
    }

    internal void SetPlayerTempo(double tempo)
    {
        lock (_lock)
        {
            _playerTempo = tempo;
            Send(AudioCommand.PlayerTempo(tempo));
        }
    }

    internal void SetPlayerPitch(double semitones)
    {
        lock (_lock)
        {
            _playerPitch = semitones;
            Send(AudioCommand.PlayerPitch(semitones));
        }
    }

    internal void SetPlayerVolume(double volumeDb)
    {
        lock (_lock)
        {
            _playerVolumeDb = volumeDb;
            Send(AudioCommand.PlayerVolume(volumeDb));
        }
    }

    internal void SetMetronomeRunning(bool running)
    {
        lock (_lock)
        {
            _metronomeRunning = running;
            Send(running ? AudioCommand.MetronomeStart() : AudioCommand.MetronomeStop());
        }
    }

    internal void SetMetronomeTempo(int bpm)
    {
        lock (_lock)
        {
            _bpm = Math.Clamp(bpm, BeatClock.MinBpm, BeatClock.MaxBpm);
            Send(AudioCommand.MetronomeTempo(_bpm));
        }
    }

    /// <summary>Berechnet das Klangset hier, außerhalb des Audio-Threads, und reicht es fertig hinein.</summary>
    internal void SetMetronomeSound(ClickSet set)
    {
        lock (_lock)
        {
            _clickSet = set;
            Send(AudioCommand.MetronomeSound(ClickSound.Create(SampleRate, set)));
        }
    }

    /// <summary>
    /// Lädt eigene Klänge außerhalb des Audio-Threads und reicht sie fertig hinein. Liefert die Klänge, deren Datei
    /// angegeben war, sich aber nicht lesen ließ; dort klingt der Klick.
    /// </summary>
    internal async Task<IReadOnlyList<ClickLevel>> SetMetronomeCustomSoundAsync(CustomClickFiles files)
    {
        var sampleRate = SampleRate;
        async Task<float[]?> Load(string? path) =>
            path is null ? null : await Metronome.ClickFile.LoadAsync(Decoder, path, sampleRate);

        var accent = await Load(files.Accent);
        var beat = await Load(files.Beat);
        var subdivision = await Load(files.Subdivision);
        lock (_lock)
        {
            _clickSet = ClickSet.Custom;
            Send(AudioCommand.MetronomeSound(ClickSound.Custom(sampleRate, accent, beat, subdivision)));
        }

        List<ClickLevel> failed = [];
        if (files.Beat is not null && beat is null)
        {
            failed.Add(ClickLevel.Beat);
        }

        if (files.Accent is not null && accent is null)
        {
            failed.Add(ClickLevel.Accent);
        }

        if (files.Subdivision is not null && subdivision is null)
        {
            failed.Add(ClickLevel.Subdivision);
        }

        return failed;
    }

    internal void PreviewMetronome() => Send(AudioCommand.MetronomePreview());

    /// <summary>
    /// Spielt einen Ton oder einen Akkord der Übungen. Berechnet wird er auf dem aufrufenden Thread und dann behalten: Es gibt nur wenige
    /// verschiedene, und jeder ist groß genug für den Large Object Heap, der nicht bei jedem Anhören wachsen soll.
    /// Mit <paramref name="alone"/> verstummen die vorigen Töne dabei.
    /// </summary>
    internal void PlayTones(IReadOnlyList<double> frequencies, bool alone = false)
    {
        if (frequencies.Count == 0)
        {
            return;
        }

        lock (_lock)
        {
            var key = (SampleRate, string.Join(' ', frequencies.Select(frequency => frequency.ToString("F2", CultureInfo.InvariantCulture))));
            if (!_tones.TryGetValue(key, out var samples))
            {
                if (_tones.Count >= MaxTones)
                {
                    _tones.Clear();
                }

                samples = Tones.ToneSound.Create(SampleRate, frequencies);
                _tones[key] = samples;
            }

            Send(AudioCommand.TonePlay(samples, alone ? (int)(Tones.ToneVoice.Damping.TotalSeconds * SampleRate) : 0));
        }
    }

    /// <summary>
    /// Schlägt eine Taste an, die bis <see cref="ReleaseKey"/> klingt. Darf vom MIDI-Thread kommen: Es wirft nicht,
    /// wenn der Audio-Thread steht, denn dort würde eine Ausnahme die App beenden; die Taste bleibt dann stumm.
    /// </summary>
    internal void PressKey(int key, double frequency, int velocity)
    {
        lock (_lock)
        {
            var (samples, step) = Tones.ToneSound.Recording(SampleRate, frequency);
            _ = _commands.TryEnqueue(AudioCommand.KeyPress(key, velocity, samples, step));
        }
    }

    internal void ReleaseKey(int key)
    {
        lock (_lock)
        {
            _ = _commands.TryEnqueue(AudioCommand.KeyRelease(key));
        }
    }

    internal void ReleaseKeys()
    {
        lock (_lock)
        {
            _ = _commands.TryEnqueue(AudioCommand.KeyReleaseAll());
        }
    }

    internal void SetToneVolume(double volumeDb)
    {
        lock (_lock)
        {
            _toneVolumeDb = volumeDb;
            Send(AudioCommand.ToneVolume(volumeDb));
        }
    }

    /// <summary>Spielt den Klang des Übetimers; <c>null</c> blendet ihn aus.</summary>
    internal void PlayAlarm(float[]? samples) => Send(AudioCommand.AlarmPlay(samples));

    internal void SetAlarmVolume(double volumeDb)
    {
        lock (_lock)
        {
            _alarmVolumeDb = volumeDb;
            Send(AudioCommand.AlarmVolume(volumeDb));
        }
    }

    public void SetMasterVolume(double volumeDb)
    {
        lock (_lock)
        {
            _masterVolumeDb = volumeDb;
            Send(AudioCommand.MasterVolume(volumeDb));
        }
    }

    internal void SetMetronomeSwing(double swing)
    {
        lock (_lock)
        {
            _swing = Math.Clamp(swing, BeatClock.StraightSwing, BeatClock.MaxSwing);
            Send(AudioCommand.MetronomeSwing(_swing));
        }
    }

    internal void SetMetronomeSkipChance(double chance)
    {
        lock (_lock)
        {
            _skipChance = Math.Clamp(chance, 0, 1);
            Send(AudioCommand.MetronomeSkipChance(_skipChance));
        }
    }

    internal void SetMetronomeAccents(BeatAccents accents)
    {
        lock (_lock)
        {
            _accents = accents;
            Send(AudioCommand.MetronomeAccents(accents));
        }
    }

    internal void SetMetronomeSubdivisions(int subdivisions)
    {
        lock (_lock)
        {
            _subdivisions = Math.Clamp(subdivisions, 1, BeatClock.MaxSubdivisions);
            Send(AudioCommand.MetronomeSubdivisions(_subdivisions));
        }
    }

    internal void SetMetronomeMeter(Meter meter)
    {
        lock (_lock)
        {
            _meter = meter;
            Send(AudioCommand.MetronomeMeter(meter));
        }
    }

    internal void SetMetronomeVolume(ClickLevel level, double volumeDb)
    {
        lock (_lock)
        {
            _metronomeVolumeDb[(int)level] = volumeDb;
            Send(AudioCommand.MetronomeVolume(level, volumeDb));
        }
    }

    internal void Send(AudioCommand command)
    {
        lock (_lock)
        {
            if (!_commands.TryEnqueue(command))
            {
                throw new InvalidOperationException("The audio command ring is full; the audio thread does not seem to run.");
            }
        }
    }

    /// <summary>Gibt eine Datei frei, sobald ihr Decoder fertig ist, und verkleinert danach den Pool.</summary>
    private void Retire(LoadedTrack track) =>
        track.Decoding.ContinueWith(
            _ =>
            {
                track.Dispose();
                Pool.Trim(Volatile.Read(ref _current)?.Audio.BlockCount ?? 0);
            },
            CancellationToken.None,
            TaskContinuationOptions.None,
            TaskScheduler.Default);

    /// <summary>Öffnet das Gerät mit dieser Rate und baut den Callback auf. Nur unter <see cref="_lock"/>.</summary>
    private void Rebuild(int sampleRate)
    {
        _output.Close();
        Monitor.Restart();
        DrainCommands();
        RetirePlayerTrack();

        var player = new PlayerVoice();
        player.SetTempo(_playerTempo);
        player.SetPitch(_playerPitch);
        player.SetVolume(_playerVolumeDb);
        var clock = new BeatClock(sampleRate, _bpm, _meter);
        clock.SetSubdivisions(_subdivisions);
        clock.Accents = _accents;
        clock.Swing = _swing;
        clock.SkipChance = _skipChance;
        var click = new ClickVoice(clock, ClickSound.Create(sampleRate, _clickSet));
        foreach (var level in Enum.GetValues<ClickLevel>())
        {
            click.SetVolume(level, _metronomeVolumeDb[(int)level]);
        }

        var tone = new Tones.ToneVoice();
        tone.SetVolume(_toneVolumeDb);
        var keys = new Tones.KeyVoice(sampleRate);
        keys.SetVolume(_toneVolumeDb);
        var alarm = new Alarm.AlarmVoice(sampleRate);
        alarm.SetVolume(_alarmVolumeDb);
        var graph = new AudioGraph(Channels, player, click, _commands, _retired, Status, tone, keys, alarm);
        _commands.TryEnqueue(AudioCommand.MasterVolume(_masterVolumeDb));
        if (_metronomeRunning)
        {
            _commands.TryEnqueue(AudioCommand.MetronomeStart());
        }

        _player = player;
        SampleRate = sampleRate;
        _callback = buffer =>
        {
            Monitor.Tick(Stopwatch.GetTimestamp(), buffer.Length / Channels, sampleRate);
            graph.Render(buffer);
        };
        _output.Open(sampleRate, Channels, _callback);
    }

    /// <summary>Nimmt die Datei aus dem Player, während kein Callback läuft.</summary>
    private void RetirePlayerTrack()
    {
        LoadedTrack? previous = null;
        _player?.Load(null, out previous);
        if (previous is not null)
        {
            Retire(previous);
        }
    }

    /// <summary>Verwirft wartende Befehle, während kein Callback läuft. Darin steckende Dateien werden freigegeben.</summary>
    private void DrainCommands()
    {
        while (_commands.TryDequeue(out var command))
        {
            if (command.Payload is LoadedTrack track)
            {
                Retire(track);
            }
        }
    }

    /// <summary>Rechnet einige Blöcke mit Player und Metronom ins Leere, ohne Gerät.</summary>
    private static void WarmUp(int sampleRate)
    {
        var commands = new CommandRing<AudioCommand>(16);
        var player = new PlayerVoice();
        var graph = new AudioGraph(
            Channels,
            player,
            new ClickVoice(new BeatClock(sampleRate, 120, Meter.FourFour), ClickSound.Create(sampleRate)),
            commands,
            new CommandRing<RetiredTrack>(4),
            new AudioStatus(),
            keys: new Tones.KeyVoice(sampleRate),
            alarm: new Alarm.AlarmVoice(sampleRate));

        using var pool = new BlockPool(blockSamples: sampleRate * Channels);
        LoadedTrack? track = null;
        if (StretchVoice.IsAvailable(out _))
        {
            var audio = new DecodedAudio(pool, Channels, sampleRate);
            var tail = audio.WritableTail(sampleRate * Channels);
            tail.Clear();
            audio.Commit(tail.Length);
            audio.Complete();
            track = new LoadedTrack(0, audio, new StretchVoice(Channels, sampleRate, sampleRate));
            commands.TryEnqueue(AudioCommand.PlayerLoad(track));
            commands.TryEnqueue(AudioCommand.PlayerTempo(0.8));
            commands.TryEnqueue(AudioCommand.PlayerPitch(1));
            commands.TryEnqueue(AudioCommand.PlayerPlay());
        }

        commands.TryEnqueue(AudioCommand.MetronomeStart());
        commands.TryEnqueue(AudioCommand.KeyPress(60, 80, new float[sampleRate], 1));
        commands.TryEnqueue(AudioCommand.AlarmPlay(new float[sampleRate / 4]));
        commands.TryEnqueue(AudioCommand.MasterVolume(-6));
        var buffer = new float[WarmUpBlockFrames * Channels];
        for (var i = 0; i < WarmUpBlocks; i++)
        {
            if (i == WarmUpBlocks / 2)
            {
                commands.TryEnqueue(AudioCommand.PlayerSeek(sampleRate / 4));
            }

            graph.Render(buffer);
        }

        track?.Dispose();
    }
}
