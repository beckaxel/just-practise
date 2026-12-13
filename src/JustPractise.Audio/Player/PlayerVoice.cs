using JustPractise.Core.Pieces;

namespace JustPractise.Audio.Player;

/// <summary>
/// Spielt eine Datei über den Stretcher ab: Starten, Anhalten, Springen, Tempo, Lautstärke, Halt am Ende der Datei
/// oder des gewählten Übeabschnitts, auf Wunsch nahtlos wiederholt.
/// </summary>
/// <remarks>
/// Läuft auf dem Audio-Thread: keine Allokation, keine Sperre. Starten und Springen nutzen <c>outputSeek</c>,
/// damit die Ausgabe genau an der Zielstelle beginnt. Starten, Anhalten und Springen blenden kurz ein bzw. aus,
/// Lautstärkeänderungen gleiten, damit nichts knackst.
/// Die Position zählt in Frames der Datei und ist die Stelle, die gerade zu hören ist. Hat die Datei eine andere
/// Rate als das Gerät, rechnet der Stretcher um: Pro Ausgabe-Frame rückt die Position um Tempo mal
/// <see cref="StretchVoice.RateRatio"/> vor.
/// Ein Bereich (<see cref="SetRange"/>) begrenzt die Wiedergabe auf einen Übeabschnitt: Abspielen und Springen
/// beim Abspielen beginnen an seinem Anfang, wenn die Stelle außerhalb liegt, an seinem Ende blendet sie aus und hält an.
/// Mit Loop (<see cref="SetLoop"/>) liest der Player die Eingabe stattdessen im Kreis: Nach dem letzten Frame des
/// Bereichs folgt sein erster. Der Stretcher bekommt also einen durchgehenden Strom und rechnet über die Nahtstelle
/// hinweg, ohne Pause und ohne neues Einschwingen. Position und Lesestelle laufen dabei über das Ende hinaus weiter und
/// werden um die Länge des Bereichs zurückgesetzt, sobald die hörbare Stelle das Ende erreicht.
/// </remarks>
public sealed class PlayerVoice
{
    /// <summary>So weit lässt sich die Tonhöhe verschieben: die Halbtöne und dazu die Feinstimmung, in Halbtönen.</summary>
    public const double MaxPitch = FileSettings.MaxTranspose + 1;

    private LoadedTrack? _track;
    private bool _playing;
    private bool _startPending;
    private bool _pauseRequested;
    private long _pendingSeek = -1;
    private double _position;
    private long _inputPosition;
    private double _inputFraction;
    private double _tempo = 1.0;
    private double _pitch;
    private float _gain = 1f;
    private float _targetGain = 1f;
    private int _fadeInRemaining;
    private long _rangeStart;
    private long _rangeEnd = long.MaxValue;
    private bool _loop;

    public bool IsPlaying => _playing;

    public long Position => (long)Math.Round(_position);

    public int TrackId => _track?.Id ?? 0;

    /// <summary>Setzt eine neue Datei ein, angehalten am Anfang. Die bisherige kommt über <paramref name="previous"/> zurück.</summary>
    public void Load(LoadedTrack? track, out LoadedTrack? previous)
    {
        previous = _track;
        _track = track;
        track?.Stretch.SetPitch(_pitch);
        _playing = false;
        _startPending = false;
        _pauseRequested = false;
        _pendingSeek = -1;
        _position = 0;
        _rangeStart = 0;
        _rangeEnd = long.MaxValue;
        _loop = false;
    }

    public void Play()
    {
        if (_track is not { } track)
        {
            return;
        }

        if ((track.Audio.IsComplete && _position >= track.Audio.Frames) || !InRange(_position))
        {
            _position = _rangeStart;
        }

        _playing = true;
        _startPending = true;
        _pauseRequested = false;
    }

    public void Pause()
    {
        if (_playing)
        {
            _pauseRequested = true;
        }
    }

    public void Seek(long frame) => _pendingSeek = Math.Max(0, frame);

    public void SetTempo(double tempo) => _tempo = Math.Clamp(tempo, FileSettings.MinTempo, FileSettings.MaxTempo);

    /// <summary>Verschiebt die Tonhöhe um Halbtöne, auch um Bruchteile davon; das Tempo bleibt. Gilt auch für später geladene Dateien.</summary>
    public void SetPitch(double semitones)
    {
        _pitch = Math.Clamp(semitones, -MaxPitch, MaxPitch);
        _track?.Stretch.SetPitch(_pitch);
    }

    public void SetVolume(double volumeDb) => _targetGain = Decibels.ToGain(volumeDb);

    /// <summary>Begrenzt die Wiedergabe auf die Frames ab <paramref name="start"/> bis vor <paramref name="end"/>; <see cref="long.MaxValue"/> heißt bis zum Ende der Datei.</summary>
    public void SetRange(long start, long end)
    {
        _rangeStart = Math.Max(0, start);
        _rangeEnd = Math.Max(_rangeStart + 1, end);
    }

    /// <summary>Wiederholt den Bereich bzw. die ganze Datei nahtlos, statt am Ende anzuhalten.</summary>
    public void SetLoop(bool loop) => _loop = loop;

    /// <summary>Das Ende, an dem der Loop zum Anfang zurückgeht; ohne Loop oder solange es noch nicht feststeht <c>-1</c>.</summary>
    private long LoopEnd(LoadedTrack track)
    {
        if (!_loop)
        {
            return -1;
        }

        if (_rangeEnd != long.MaxValue)
        {
            return track.Audio.IsComplete ? Math.Min(_rangeEnd, track.Audio.Frames) : _rangeEnd;
        }

        return track.Audio.IsComplete ? track.Audio.Frames : -1;
    }

    /// <summary>Mischt diesen Block in <paramref name="buffer"/> (interleaved, <paramref name="channels"/> Kanäle).</summary>
    public void Render(Span<float> buffer, int channels)
    {
        if (_track is not { } track)
        {
            return;
        }

        var frames = buffer.Length / channels;
        var done = 0;

        if (_pendingSeek >= 0)
        {
            var target = Math.Min(_pendingSeek, track.Audio.IsComplete ? track.Audio.Frames : long.MaxValue);
            _pendingSeek = -1;
            if (_playing && !InRange(target))
            {
                target = _rangeStart;
            }

            if (_playing && !_startPending)
            {
                done += RenderFadeOut(track, buffer, channels, done, frames - done);
            }

            _position = target;
            _startPending = _playing;
        }

        if (_pauseRequested)
        {
            _pauseRequested = false;
            if (_playing && !_startPending)
            {
                done += RenderFadeOut(track, buffer, channels, done, frames - done);
            }

            _playing = false;
            _startPending = false;
        }

        if (!_playing)
        {
            return;
        }

        if (_startPending)
        {
            OutputSeek(track);
            _startPending = false;
            _fadeInRemaining = track.FadeFrames;
        }

        var loopEnd = LoopEnd(track);
        if (loopEnd > _rangeStart)
        {
            Render(track, buffer, channels, done, frames - done, fadeOutFrames: 0);
            var length = loopEnd - _rangeStart;
            while (_position >= loopEnd)
            {
                _position -= length;
                _inputPosition -= length;
            }

            return;
        }

        if (_rangeEnd != long.MaxValue)
        {
            // Bis zum Ende des Bereichs in Ausgabe-Frames; die letzten davon blenden aus.
            var untilEnd = (long)Math.Ceiling((_rangeEnd - _position) / (_tempo * track.Stretch.RateRatio));
            if (untilEnd <= frames - done + track.FadeFrames)
            {
                var normal = (int)Math.Clamp(untilEnd - track.FadeFrames, 0, frames - done);
                Render(track, buffer, channels, done, normal, fadeOutFrames: 0);
                done += normal;
                _ = RenderFadeOut(track, buffer, channels, done, frames - done);
                _playing = false;
                _position = _rangeEnd;
                return;
            }
        }

        Render(track, buffer, channels, done, frames - done, fadeOutFrames: 0);

        if (track.Audio.IsComplete && _position >= track.Audio.Frames)
        {
            _playing = false;
            _position = track.Audio.Frames;
        }
    }

    private bool InRange(double frame) => frame >= _rangeStart && frame < _rangeEnd;

    private int RenderFadeOut(LoadedTrack track, Span<float> buffer, int channels, int offset, int available)
    {
        var frames = Math.Min(track.FadeFrames, available);
        Render(track, buffer, channels, offset, frames, fadeOutFrames: frames);
        return frames;
    }

    private void OutputSeek(LoadedTrack track)
    {
        var start = (long)_position;
        var frames = track.Stretch.OutputSeekLength(_tempo * track.Stretch.RateRatio);
        var input = track.Input.AsSpan(0, frames * track.Audio.Channels);
        ReadLooped(track, start, input);
        track.Stretch.OutputSeek(input, frames);
        _inputPosition = start + frames;
        _inputFraction = 0;
        _position = start;
    }

    /// <summary>Berechnet <paramref name="count"/> Frames und mischt sie ab <paramref name="offset"/> in den Puffer.</summary>
    private void Render(LoadedTrack track, Span<float> buffer, int channels, int offset, int count, int fadeOutFrames)
    {
        var fileChannels = track.Audio.Channels;
        var rate = _tempo * track.Stretch.RateRatio;
        var done = 0;
        while (done < count)
        {
            var frames = Math.Min(LoadedTrack.MaxChunkFrames, count - done);
            _inputFraction += frames * rate;
            var inputFrames = (int)_inputFraction;
            _inputFraction -= inputFrames;

            var input = track.Input.AsSpan(0, inputFrames * fileChannels);
            var output = track.Output.AsSpan(0, frames * fileChannels);
            ReadLooped(track, _inputPosition, input);
            track.Stretch.Process(input, inputFrames, output, frames);
            _inputPosition += inputFrames;
            _position += frames * rate;

            for (var i = 0; i < frames; i++)
            {
                _gain += (_targetGain - _gain) * track.Smoothing;
                var fade = 1f;
                if (fadeOutFrames > 0)
                {
                    fade = 1f - ((float)(done + i + 1) / fadeOutFrames);
                }
                else if (_fadeInRemaining > 0)
                {
                    fade = 1f - ((float)_fadeInRemaining / track.FadeFrames);
                    _fadeInRemaining--;
                }

                var gain = _gain * fade;
                var source = i * fileChannels;
                var target = (offset + done + i) * channels;
                for (var c = 0; c < channels; c++)
                {
                    buffer[target + c] += output[source + Math.Min(c, fileChannels - 1)] * gain;
                }
            }

            done += frames;
        }
    }

    /// <summary>Liest Eingabe ab <paramref name="frame"/>, mit Loop über das Ende des Bereichs hinweg wieder von seinem Anfang.</summary>
    private void ReadLooped(LoadedTrack track, long frame, Span<float> destination)
    {
        var loopEnd = LoopEnd(track);
        if (loopEnd <= _rangeStart || frame < _rangeStart)
        {
            ReadInput(track, frame, destination);
            return;
        }

        var channels = track.Audio.Channels;
        var length = loopEnd - _rangeStart;
        while (!destination.IsEmpty)
        {
            var wrapped = frame < loopEnd ? frame : _rangeStart + ((frame - _rangeStart) % length);
            var count = (int)Math.Min(destination.Length / channels, loopEnd - wrapped);
            ReadInput(track, wrapped, destination[..(count * channels)]);
            destination = destination[(count * channels)..];
            frame += count;
        }
    }

    /// <summary>Liest Eingabe ab <paramref name="frame"/>; was es noch nicht oder nicht mehr gibt, ist Stille.</summary>
    private static void ReadInput(LoadedTrack track, long frame, Span<float> destination)
    {
        var read = track.Audio.Read(frame, destination);
        destination[read..].Clear();
    }
}
