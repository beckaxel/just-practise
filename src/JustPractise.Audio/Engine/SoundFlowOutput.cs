using SoundFlow.Abstracts;
using SoundFlow.Abstracts.Devices;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Backends.MiniAudio.Devices;
using SoundFlow.Backends.MiniAudio.Enums;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace JustPractise.Audio.Engine;

/// <summary>
/// Ausgabe über SoundFlow (miniaudio): Standardgerät oder ein gewähltes, geteilter Modus, 20 ms Puffer (Prüfpunkt 1 und 2; mit 10 ms meldete die App beim Laden verspätete Callbacks).
/// Geöffnet wird mit der Rate des Mischers (siehe <see cref="MixSampleRate"/>).
/// Der einzige Ort, an dem SoundFlow-Geräte angefasst werden.
/// </summary>
public sealed class SoundFlowOutput : IAudioOutput
{
    private const uint BufferMilliseconds = 20;

    /// <summary>Wenn das Gerät seine Rate nicht meldet.</summary>
    private const int FallbackSampleRate = 48000;

    /// <summary>miniaudio: <c>MA_DATA_FORMAT_FLAG_EXCLUSIVE_MODE</c>, ein Format nur für den exklusiven Modus.</summary>
    private const uint ExclusiveModeFlag = 2;

    private readonly Lock _lock = new();
    private AudioPlaybackDevice? _device;
    private CallbackComponent? _component;

    /// <summary>Die Engine; der Decoder nutzt dieselbe.</summary>
    public MiniAudioEngine Engine { get; } = new();

    public string? DeviceName => _device?.Info?.Name;

    public bool HasDevice => _device is not null;

    public string? SelectedDevice { get; set; }

    public IReadOnlyList<string> DeviceNames()
    {
        // Die Engine ersetzt ihre Liste beim Auffrischen; wer Geräte liest oder öffnet, hält sie deshalb so lange fest.
        lock (Engine)
        {
            Engine.UpdateAudioDevicesInfo();
            return [.. Engine.PlaybackDevices.Select(device => device.Name)];
        }
    }

    /// <summary>Das gewünschte Gerät, sonst <c>null</c> für das Standardgerät. Nur unter der Sperre der Engine.</summary>
    private DeviceInfo? FindSelected() =>
        Engine.PlaybackDevices.Where(device => device.Name == SelectedDevice).Select(device => (DeviceInfo?)device).FirstOrDefault();

    public TimeSpan Period => TimeSpan.FromMilliseconds(BufferMilliseconds);

    /// <summary>
    /// Fragt das gewünschte Gerät nach seinem Format im geteilten Modus: unter WASAPI das Format des Mischers, unter
    /// PulseAudio und PipeWire das des Ausgangs. Ohne Angabe gelten 48 kHz.
    /// </summary>
    public int MixSampleRate
    {
        get
        {
            lock (Engine)
            {
                Engine.UpdateAudioDevicesInfo();
                var selected = FindSelected()
                    ?? Engine.PlaybackDevices.Where(device => device.IsDefault).Select(device => (DeviceInfo?)device).FirstOrDefault();
                foreach (var format in selected?.SupportedDataFormats ?? [])
                {
                    if (format.SampleRate > 0 && (format.Flags & ExclusiveModeFlag) == 0)
                    {
                        return (int)format.SampleRate;
                    }
                }
            }

            return FallbackSampleRate;
        }
    }

    public void Open(int sampleRate, int channels, AudioCallback callback)
    {
        lock (_lock)
        {
            Close();
            var format = new AudioFormat
            {
                Format = SampleFormat.F32,
                SampleRate = sampleRate,
                Channels = channels,
                Layout = AudioFormat.GetLayoutFromChannels(channels),
            };
            var config = new MiniAudioDeviceConfig
            {
                PeriodSizeInMilliseconds = BufferMilliseconds,
                Periods = 2,
                Playback = new DeviceSubConfig { ShareMode = ShareMode.Shared },
            };

            lock (Engine)
            {
                Engine.UpdateAudioDevicesInfo();
                _device = Engine.InitializePlaybackDevice(FindSelected(), format, config);
            }

            _component = new CallbackComponent(Engine, format, callback);
            _device.MasterMixer.AddComponent(_component);
            _device.Start();
        }
    }

    public void Close()
    {
        lock (_lock)
        {
            if (_device is null)
            {
                return;
            }

            _device.Stop();
            _device.MasterMixer.RemoveComponent(_component!);
            _device.Dispose();
            _device = null;
            _component = null;
        }
    }

    public void Dispose()
    {
        Close();
        Engine.Dispose();
    }

    /// <summary>Reicht den Callback von SoundFlow an <see cref="AudioCallback"/> weiter.</summary>
    private sealed class CallbackComponent(AudioEngine engine, AudioFormat format, AudioCallback callback)
        : SoundComponent(engine, format)
    {
        public override string Name { get; set; } = "just practise";

        protected override void GenerateAudio(Span<float> buffer, int channels) => callback(buffer);
    }
}
