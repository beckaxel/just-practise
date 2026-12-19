using JustPractise.App.Exercises;
using JustPractise.App.Keys;
using JustPractise.App.Metronome;
using JustPractise.App.Player;
using JustPractise.App.Shell;
using JustPractise.App.Timer;
using JustPractise.App.Tuner;
using JustPractise.Core.Tools;

namespace JustPractise.App.Shortcuts;

/// <summary>
/// Führt die Tastenkürzel für Player, Werkzeuge und Übungen aus. Die für das Fenster (Einstellungen, Anleitung,
/// Vollbild) behandelt das Hauptfenster selbst.
/// </summary>
public sealed class ShortcutRunner(
    PlayerViewModel player,
    MetronomeViewModel metronome,
    TimerViewModel timer,
    TunerViewModel tuner,
    RootGeneratorViewModel rootGenerator,
    ToolArea tools,
    ExercisesViewModel exercises,
    LibraryPane libraryPane)
{
    /// <summary>Schrittweiten der Tastenkürzel.</summary>
    private const double TempoStepPercent = 5;
    private const double VolumeStepDb = 1;
    private const int BpmStep = 1;
    private const int BpmLargeStep = 10;

    /// <param name="isOn">ob ein Werkzeug zu sehen ist</param>
    public void Run(ShortcutAction action, Func<ToolKind, bool> isOn)
    {
        ArgumentNullException.ThrowIfNull(isOn);

        // Kürzel eines ausgeschalteten Werkzeugs wirken nicht: Es soll nichts unsichtbar laufen.
        if (ToolOf(action) is { } tool && !isOn(tool))
        {
            return;
        }

        if (action is >= ShortcutAction.ToolSettings1 and <= ShortcutAction.ToolSettings5)
        {
            if (tools.ShownAt(action - ShortcutAction.ToolSettings1) is { } slot)
            {
                tools.Open(slot.IsOpen ? null : slot);
            }

            return;
        }

        switch (action)
        {
            case ShortcutAction.PlayPause:
                player.PlayPause();
                break;
            case ShortcutAction.ToStart:
                player.ToStart();
                break;
            case ShortcutAction.SeekBack:
                player.SeekBy(-PlayerViewModel.SeekSeconds);
                break;
            case ShortcutAction.SeekForward:
                player.SeekBy(PlayerViewModel.SeekSeconds);
                break;
            case ShortcutAction.AddMarker:
                player.AddMarker();
                break;
            case ShortcutAction.DeleteMarker:
                player.DeleteMarker();
                break;
            case ShortcutAction.PreviousSection:
                player.PreviousSection();
                break;
            case ShortcutAction.NextSection:
                player.NextSection();
                break;
            case ShortcutAction.ToggleLoop:
                player.ToggleLoop();
                break;
            case ShortcutAction.TempoDown:
                player.ChangeTempo(-TempoStepPercent);
                break;
            case ShortcutAction.TempoUp:
                player.ChangeTempo(TempoStepPercent);
                break;
            case ShortcutAction.VolumeUp:
                player.ChangeVolume(VolumeStepDb);
                break;
            case ShortcutAction.VolumeDown:
                player.ChangeVolume(-VolumeStepDb);
                break;
            case ShortcutAction.MetronomeStartStop:
                metronome.StartStop();
                break;
            case ShortcutAction.MetronomeFaster:
                metronome.ChangeTempo(BpmStep);
                break;
            case ShortcutAction.MetronomeSlower:
                metronome.ChangeTempo(-BpmStep);
                break;
            case ShortcutAction.MetronomeMuchFaster:
                metronome.ChangeTempo(BpmLargeStep);
                break;
            case ShortcutAction.MetronomeMuchSlower:
                metronome.ChangeTempo(-BpmLargeStep);
                break;
            case ShortcutAction.MetronomeTap:
                metronome.Tap();
                break;
            case ShortcutAction.TimerStartPause:
                timer.StartPause();
                break;
            case ShortcutAction.TimerReset:
                timer.Reset();
                break;
            case ShortcutAction.TimerLonger:
                timer.ChangeMinutes(1);
                break;
            case ShortcutAction.TimerShorter:
                timer.ChangeMinutes(-1);
                break;
            case ShortcutAction.TunerToggle:
                tuner.Toggle();
                break;
            case ShortcutAction.RootGeneratorDraw:
                rootGenerator.Draw();
                break;
            // Die Übungen nur, wenn eine zu sehen ist: Es soll nichts unsichtbar weiterschalten.
            case ShortcutAction.ExerciseNext when libraryPane.IsExercises:
                exercises.Current.StartNext();
                break;
            case ShortcutAction.ExercisePlayRoot when libraryPane.IsExercises:
                exercises.Current.PlayRoot();
                break;
            case ShortcutAction.ExercisePlayTarget when libraryPane.IsExercises:
                exercises.Current.PlayTarget();
                break;
            case ShortcutAction.ExerciseShowSolution when libraryPane.IsExercises:
                exercises.Current.ShowSolution();
                break;
            case ShortcutAction.ExerciseNext or ShortcutAction.ExercisePlayRoot
                or ShortcutAction.ExercisePlayTarget or ShortcutAction.ExerciseShowSolution:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(action), action, null);
        }
    }

    private static ToolKind? ToolOf(ShortcutAction action) => action switch
    {
        ShortcutAction.MetronomeStartStop or ShortcutAction.MetronomeFaster or ShortcutAction.MetronomeSlower
            or ShortcutAction.MetronomeMuchFaster or ShortcutAction.MetronomeMuchSlower or ShortcutAction.MetronomeTap => ToolKind.Metronome,
        ShortcutAction.TimerStartPause or ShortcutAction.TimerReset or ShortcutAction.TimerLonger or ShortcutAction.TimerShorter => ToolKind.Timer,
        ShortcutAction.TunerToggle => ToolKind.Tuner,
        ShortcutAction.RootGeneratorDraw => ToolKind.RootGenerator,
        _ => null,
    };
}
