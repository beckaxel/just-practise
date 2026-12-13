namespace JustPractise.App.Tests.Exercises;

/// <summary>Merkt sich die Frequenzen, statt sie zu spielen.</summary>
internal sealed class FakeTones : Audio.ITonePlayer
{
    public List<double> Played { get; } = [];

    public double VolumeDb { get; private set; }

    public void Play(params IReadOnlyList<double> frequencies) => Played.AddRange(frequencies);

    public void SetVolume(double volumeDb) => VolumeDb = volumeDb;
}
