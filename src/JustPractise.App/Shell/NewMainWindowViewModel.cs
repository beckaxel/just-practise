using JustPractise.App.Instruments;
using JustPractise.App.Practice;
using JustPractise.App.Shortcuts;
using JustPractise.App.Tuner;

namespace JustPractise.App.Shell;

/// <summary>
/// Was die neue Oberfläche zeigt: die vorhandene App und dazu die Instrumente. Geht im Hauptfenster auf, sobald die
/// neue Oberfläche die alte ersetzt.
/// </summary>
public sealed class NewMainWindowViewModel
{
    public NewMainWindowViewModel(
        MainWindowViewModel shell,
        InstrumentsViewModel instruments,
        ThemeChoice theme,
        ToolStrips strips,
        ConnectionsViewModel connections,
        MasterVolumeViewModel master,
        PracticeViewModel practice)
    {
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(connections);
        ArgumentNullException.ThrowIfNull(practice);
        Shell = shell;
        Instruments = instruments;
        Theme = theme;
        Strips = strips;
        Connections = connections;
        Master = master;
        Practice = practice;
        shell.Ticked += (_, _) =>
        {
            connections.Tick();
            practice.Tick();
        };
        shell.LibraryPane.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(LibraryPane.IsExercises))
            {
                ShowMode();
            }
        };
        ShowMode();
        shell.Tuner.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TunerViewModel.Transposition))
            {
                practice.OnTranspositionChanged();
            }
        };
    }

    /// <summary>Erst gehen die Werkzeuge aus, dann hört die Übung zu: Sie braucht vielleicht selbst das Mikrofon.</summary>
    private void ShowMode()
    {
        Strips.SetPlayingAlong(!Shell.LibraryPane.IsExercises);
        Practice.SetShown(Shell.LibraryPane.IsExercises);
    }

    public MainWindowViewModel Shell { get; }

    public InstrumentsViewModel Instruments { get; }

    public ThemeChoice Theme { get; }

    /// <summary>Stimmgerät, Metronom und Übetimer zum Ein- und Ausblenden.</summary>
    public ToolStrips Strips { get; }

    /// <summary>Mikrofon und MIDI in der Statusleiste.</summary>
    public ConnectionsViewModel Connections { get; }

    /// <summary>Die Gesamtlautstärke in der Statusleiste.</summary>
    public MasterVolumeViewModel Master { get; }

    /// <summary>Der Modus „Üben“.</summary>
    public PracticeViewModel Practice { get; }

    /// <summary>Führt ein Tastenkürzel aus; was zu den Übungen gehört, geht an die der neuen Oberfläche.</summary>
    public void Execute(ShortcutAction action)
    {
        switch (action)
        {
            case ShortcutAction.ExerciseNext:
                Practice.Next();
                break;
            case ShortcutAction.ExercisePlayRoot:
                Practice.PlayRoot();
                break;
            case ShortcutAction.ExercisePlayTarget:
                Practice.PlayTarget();
                break;
            default:
                Shell.Execute(action);
                break;
        }
    }
}
