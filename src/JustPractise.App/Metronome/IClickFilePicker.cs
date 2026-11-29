namespace JustPractise.App.Metronome;

/// <summary>Der Dialog des Systems zur Auswahl einer Audiodatei als Klang des Metronoms.</summary>
public interface IClickFilePicker
{
    /// <summary>Die gewählte Datei als absoluter Pfad oder <c>null</c>, wenn abgebrochen wurde.</summary>
    Task<string?> PickAsync();
}
