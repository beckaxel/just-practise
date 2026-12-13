namespace JustPractise.Audio.Tones;

/// <summary>Die Töne der Übungen für die Oberfläche: berechnet sie und schickt sie an den Audio-Thread.</summary>
public sealed class AudioTones(AudioSession session) : ITonePlayer
{
    public void Play(double frequency) => session.PlayTone(frequency);

    public void SetVolume(double volumeDb) => session.SetToneVolume(volumeDb);
}
