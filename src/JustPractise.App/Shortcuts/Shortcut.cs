using Avalonia.Input;

namespace JustPractise.App.Shortcuts;

/// <summary>Was ein Tastenkürzel auslöst.</summary>
public enum ShortcutAction
{
    PlayPause,
    ToStart,
    SeekBack,
    SeekForward,
    AddMarker,
    DeleteMarker,
    PreviousSection,
    NextSection,
    ToggleLoop,
    TempoDown,
    TempoUp,
    VolumeUp,
    VolumeDown,
    MetronomeStartStop,
    MetronomeFaster,
    MetronomeSlower,
    MetronomeMuchFaster,
    MetronomeMuchSlower,
    MetronomeTap,
    OpenSettings,
    ToggleFullScreen,

    /// <summary>F1: die Bedienungsanleitung im Browser.</summary>
    OpenGuide,

    TimerStartPause,
    TimerReset,
    TimerLonger,
    TimerShorter,
    TunerToggle,
    RootGeneratorDraw,

    /// <summary>N: die nächste Aufgabe in der gewählten Übung.</summary>
    ExerciseNext,

    /// <summary>R: in der Intervall- und Akkordübung den Grundton spielen.</summary>
    ExercisePlayRoot,

    /// <summary>Umschalt+R: in der Intervallübung den Zielton, in der Akkordübung den Akkord spielen.</summary>
    ExercisePlayTarget,

    /// <summary>Umschalt+N: in der Akkordübung die Lösung zeigen.</summary>
    ExerciseShowSolution,

    /// <summary>Strg+1 bis Strg+5: die Einstellungen des ersten bis fünften Werkzeugs im Werkzeugbereich.</summary>
    ToolSettings1,
    ToolSettings2,
    ToolSettings3,
    ToolSettings4,
    ToolSettings5,
}

/// <summary>
/// Die feste Standardbelegung der ersten Version (siehe funktionen.md, Abschnitt „Standardbelegung“).
/// </summary>
/// <remarks>
/// Benannte Tasten (Leertaste, Pfeile, Pos1, Einfg, Entf, Bild, L, M, T, S, K, N, Enter) gelten über die Taste. <c>[</c> und <c>]</c> gelten über das
/// erzeugte Zeichen, weil sie je nach Tastaturbelegung auf anderen Tasten liegen (deutsch mit AltGr). <c>+</c> und
/// <c>−</c> gelten über die Taste, damit Umschalt dazu die großen Schritte gibt (auf der deutschen Tastatur ergäbe
/// Umschalt++ sonst <c>*</c>); der Ziffernblock zählt mit.
/// </remarks>
public static class Shortcut
{
    public static ShortcutAction? Match(Key key, KeyModifiers modifiers, string? symbol)
    {
        switch (symbol)
        {
            case "[":
                return ShortcutAction.TempoDown;
            case "]":
                return ShortcutAction.TempoUp;
        }

        var shift = modifiers == KeyModifiers.Shift;
        if (modifiers == KeyModifiers.Control && key == Key.OemComma)
        {
            return ShortcutAction.OpenSettings;
        }

        if (modifiers == KeyModifiers.Control && ToolPosition(key) is { } position)
        {
            return ShortcutAction.ToolSettings1 + position;
        }

        if (modifiers == KeyModifiers.None && key == Key.F11)
        {
            return ShortcutAction.ToggleFullScreen;
        }

        if (modifiers == KeyModifiers.None && key == Key.F1)
        {
            return ShortcutAction.OpenGuide;
        }

        if (modifiers is not (KeyModifiers.None or KeyModifiers.Shift))
        {
            return null;
        }

        return key switch
        {
            Key.OemPlus or Key.Add => shift ? ShortcutAction.MetronomeMuchFaster : ShortcutAction.MetronomeFaster,
            Key.OemMinus or Key.Subtract => shift ? ShortcutAction.MetronomeMuchSlower : ShortcutAction.MetronomeSlower,
            Key.T when shift => ShortcutAction.TimerReset,
            Key.Up when shift => ShortcutAction.TimerLonger,
            Key.Down when shift => ShortcutAction.TimerShorter,
            Key.R when shift => ShortcutAction.ExercisePlayTarget,
            Key.N when shift => ShortcutAction.ExerciseShowSolution,
            _ when shift => null,
            Key.Space => ShortcutAction.PlayPause,
            Key.Home => ShortcutAction.ToStart,
            Key.Left => ShortcutAction.SeekBack,
            Key.Right => ShortcutAction.SeekForward,
            Key.Insert => ShortcutAction.AddMarker,
            Key.Delete => ShortcutAction.DeleteMarker,
            Key.PageUp => ShortcutAction.PreviousSection,
            Key.PageDown => ShortcutAction.NextSection,
            Key.Up => ShortcutAction.VolumeUp,
            Key.Down => ShortcutAction.VolumeDown,
            Key.L => ShortcutAction.ToggleLoop,
            Key.M => ShortcutAction.MetronomeStartStop,
            Key.Enter => ShortcutAction.MetronomeTap,
            Key.T => ShortcutAction.TimerStartPause,
            Key.S => ShortcutAction.TunerToggle,
            Key.K => ShortcutAction.RootGeneratorDraw,
            Key.N => ShortcutAction.ExerciseNext,
            Key.R => ShortcutAction.ExercisePlayRoot,
            _ => null,
        };
    }

    /// <summary>Ziffern 1 bis 5, oben auf der Tastatur oder auf dem Ziffernblock, als Stelle ab 0.</summary>
    private static int? ToolPosition(Key key) => key switch
    {
        >= Key.D1 and <= Key.D5 => key - Key.D1,
        >= Key.NumPad1 and <= Key.NumPad5 => key - Key.NumPad1,
        _ => null,
    };

    /// <summary>In einem Textfeld wirken nur Kürzel mit Strg; die anderen Tasten gehen in das Feld.</summary>
    public static bool WorksInTextInput(KeyModifiers modifiers) => modifiers.HasFlag(KeyModifiers.Control);
}
