namespace JustPractise.App.Tests.Exercises;

/// <summary>Merkt sich die Frequenzen, statt sie zu spielen.</summary>
internal sealed class FakeTones : Audio.ITonePlayer
{
    public List<double> Played { get; } = [];

    public double VolumeDb { get; private set; }

    public void Play(params IReadOnlyList<double> frequencies) => Played.AddRange(frequencies);

    /// <summary>Die Töne aus <see cref="Played"/>, die gedämpft haben, was noch klang.</summary>
    public List<double> Alone { get; } = [];

    public void PlayAlone(double frequency)
    {
        Played.Add(frequency);
        Alone.Add(frequency);
    }

    /// <summary>Angeschlagene und losgelassene Tasten, z. B. „+60 261,6 90“ und „-60“.</summary>
    public List<string> Keys { get; } = [];

    public void PressKey(int key, double frequency, int velocity) =>
        Keys.Add(System.FormattableString.Invariant($"+{key} {frequency:F1} {velocity}"));

    public void ReleaseKey(int key) => Keys.Add($"-{key}");

    public void ReleaseKeys() => Keys.Add("-");

    public void SetVolume(double volumeDb) => VolumeDb = volumeDb;
}
