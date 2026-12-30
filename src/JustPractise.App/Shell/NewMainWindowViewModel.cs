using JustPractise.App.Instruments;
using JustPractise.App.Keys;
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
        PracticeViewModel practice,
        CircleOfFifthsViewModel circle)
    {
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(connections);
        ArgumentNullException.ThrowIfNull(practice);
        ArgumentNullException.ThrowIfNull(circle);
        Shell = shell;
        Instruments = instruments;
        Theme = theme;
        Strips = strips;
        Connections = connections;
        Master = master;
        Practice = practice;
        Circle = circle;
        shell.Ticked += (_, _) =>
        {
            connections.Tick();
            practice.Tick();
            if (strips.Circle.IsVisible)
            {
                circle.Tick();
            }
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
                circle.OnTranspositionChanged();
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

    /// <summary>Stimmgerät, Quintenzirkel, Metronom und Übetimer zum Ein- und Ausblenden.</summary>
    public ToolStrips Strips { get; }

    /// <summary>Mikrofon und MIDI in der Statusleiste.</summary>
    public ConnectionsViewModel Connections { get; }

    /// <summary>Die Gesamtlautstärke in der Statusleiste.</summary>
    public MasterVolumeViewModel Master { get; }

    /// <summary>Der Modus „Üben“.</summary>
    public PracticeViewModel Practice { get; }

    public CircleOfFifthsViewModel Circle { get; }

    /// <summary>Führt ein Tastenkürzel aus; was es in der neuen Oberfläche anders gibt, geht an sie: die Übungen und das Ziehen einer Tonart.</summary>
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
            case ShortcutAction.RootGeneratorDraw:
                Circle.Draw();
                break;
            default:
                Shell.Execute(action);
                break;
        }
    }
}
