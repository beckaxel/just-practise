namespace JustPractise.Audio.Midi;

/// <summary>Wählt den MIDI-Weg des Systems: ALSA unter Linux, WinMM unter Windows, sonst keinen.</summary>
public static class MidiSystem
{
    public static IMidi Create()
    {
        if (OperatingSystem.IsWindows())
        {
            return new WinMmMidi();
        }

        if (OperatingSystem.IsLinux())
        {
            return new AlsaMidi();
        }

        return new NoMidi();
    }
}
