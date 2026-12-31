namespace JustPractise.Audio.Tones;

/// <summary>Die Töne der Übungen für die Oberfläche: berechnet sie und schickt sie an den Audio-Thread.</summary>
public sealed class AudioTones(AudioSession session) : ITonePlayer
{
    public void Play(params IReadOnlyList<double> frequencies) => session.PlayTones(frequencies);

    public void PlayAlone(double frequency) => session.PlayTones([frequency], alone: true);

    public void PressKey(int key, double frequency, int velocity) => session.PressKey(key, frequency, velocity);

    public void ReleaseKey(int key) => session.ReleaseKey(key);

    public void ReleaseKeys() => session.ReleaseKeys();

    public void SetVolume(double volumeDb) => session.SetToneVolume(volumeDb);
}
