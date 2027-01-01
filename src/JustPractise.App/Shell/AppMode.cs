namespace JustPractise.App.Shell;

/// <summary>Die Modi der neuen Oberfläche; jeder zeigt rechts neben seiner Liste genau einen Inhalt.</summary>
public enum AppMode
{
    /// <summary>„Mitspielen“: Bibliothek und Player.</summary>
    PlayAlong,

    /// <summary>„Technik“: was man mit dem Instrument übt, z. B. Tonleitern; die App stellt keine Aufgaben.</summary>
    Technique,

    /// <summary>„Theorie“: Karteikarten zu dem, was man weiß oder hört.</summary>
    Theory,
}
