namespace JustPractise.Audio.Midi;

/// <summary>Ein Tastenanschlag (<see cref="On"/>) oder das Loslassen einer Taste, als MIDI-Notennummer (60 = C4).</summary>
public readonly record struct MidiNote(int Note, int Velocity, bool On);
