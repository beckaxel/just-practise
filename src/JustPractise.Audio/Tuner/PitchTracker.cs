namespace JustPractise.Audio.Tuner;

/// <summary>
/// Misst laufend die Tonhöhe am Eingang: Solange es läuft, ist das Eingabegerät offen, und alle 40 ms wird das jüngste
/// Fenster gemessen (Prüfpunkt 5: 4096 Samples bei 48 kHz). Die Oberfläche holt sich das letzte Ergebnis ab.
/// </summary>
/// <remarks>
/// Gemessen wird auf einem Thread des Pools, nicht auf dem Audio-Thread und nicht auf dem UI-Thread. Stimmgerät und
/// Übungen teilen sich den Tracker: Jedes <see cref="Start"/> braucht sein <see cref="Stop"/>, das Gerät schließt erst,
/// wenn keiner mehr misst.
/// </remarks>
public sealed class PitchTracker(IAudioInput input, TimeProvider time) : IDisposable
{
    public static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(40);
    private const int Window = 4096;

    private readonly Lock _lock = new();
    private ITimer? _timer;
    private InputRing? _ring;
    private PitchDetector? _detector;
    private float[]? _buffer;
    private PitchReading _latest;
    private long _measured;
    private int _users;
    private string? _device;

    public bool IsRunning
    {
        get
        {
            lock (_lock)
            {
                return _timer is not null;
            }
        }
    }

    /// <summary>Der Name des offenen Eingabegeräts; <c>null</c>, wenn keins offen oder der Name unbekannt ist.</summary>
    public string? DeviceName => IsRunning ? input.DeviceName : null;

    /// <summary>Jemand will messen; das Gerät ist dann offen, außer es ist stumm oder ließ sich nicht öffnen.</summary>
    public bool IsWanted
    {
        get
        {
            lock (_lock)
            {
                return _users > 0;
            }
        }
    }

    /// <summary>Stummgeschaltet: Das Gerät bleibt zu, auch wenn jemand messen will.</summary>
    public bool IsMuted { get; private set; }

    /// <summary>Das jüngste Ergebnis; ohne Messung kein Ton.</summary>
    public PitchReading Latest
    {
        get
        {
            lock (_lock)
            {
                return _latest;
            }
        }
    }

    /// <summary>Wie viele Messungen es bisher gab; ändert sich die Zahl, gibt es ein neues Ergebnis.</summary>
    public long Measured => Interlocked.Read(ref _measured);

    public IReadOnlyList<string> DeviceNames() => input.DeviceNames();

    /// <summary>
    /// Öffnet das Eingabegerät und beginnt zu messen; false, wenn es sich nicht öffnen ließ. Misst schon jemand auf
    /// demselben Gerät, läuft es einfach weiter; ein anderes Gerät gilt dann für alle.
    /// </summary>
    public bool Start(string? deviceName)
    {
        lock (_lock)
        {
            if ((_timer is not null || IsMuted) && deviceName == _device)
            {
                _users++;
                return true;
            }

            if (!OpenLocked(deviceName))
            {
                return false;
            }

            _users++;
            return true;
        }
    }

    /// <summary>
    /// Schließt das Gerät sofort und hält es zu oder öffnet es wieder, falls noch jemand messen will. Gibt false zurück,
    /// wenn es sich dabei nicht öffnen ließ.
    /// </summary>
    public bool SetMuted(bool muted)
    {
        lock (_lock)
        {
            if (muted == IsMuted)
            {
                return true;
            }

            IsMuted = muted;
            if (muted)
            {
                StopLocked();
                return true;
            }

            return _users == 0 || OpenLocked(_device);
        }
    }

    /// <summary>Wechselt das Gerät für alle, die gerade messen. Gibt false zurück, wenn es sich nicht öffnen ließ.</summary>
    public bool UseDevice(string? deviceName)
    {
        lock (_lock)
        {
            return _users == 0 || OpenLocked(deviceName);
        }
    }

    /// <summary>Öffnet das Gerät neu; stumm merkt es sich nur, welches.</summary>
    private bool OpenLocked(string? deviceName)
    {
        StopLocked();
        _device = deviceName;
        if (IsMuted)
        {
            return true;
        }

        _ring = new InputRing(input.SampleRate * 2);
        _detector = new PitchDetector(input.SampleRate, Window);
        _buffer = new float[Window];
        if (!input.Open(deviceName, _ring))
        {
            _ring = null;
            return false;
        }

        _timer = time.CreateTimer(_ => Measure(), null, Interval, Interval);
        return true;
    }

    /// <summary>Einer hört auf zu messen; der letzte schließt das Gerät.</summary>
    public void Stop()
    {
        lock (_lock)
        {
            if (_users > 0 && --_users > 0)
            {
                return;
            }

            StopLocked();
        }
    }

    public void Dispose()
    {
        lock (_lock)
        {
            _users = 0;
            StopLocked();
        }
    }

    /// <summary>Misst das jüngste Fenster; der Takt ruft das alle 40 ms auf.</summary>
    public void Measure()
    {
        lock (_lock)
        {
            if (_ring is null || _detector is null || _buffer is null || !_ring.CopyLatest(_buffer))
            {
                return;
            }

            _latest = _detector.Detect(_buffer);
            _measured++;
        }
    }

    private void StopLocked()
    {
        _timer?.Dispose();
        _timer = null;
        if (_ring is not null)
        {
            input.Close();
        }

        _ring = null;
        _latest = default;
    }
}
