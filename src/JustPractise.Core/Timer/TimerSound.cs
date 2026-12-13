namespace JustPractise.Core.Timer;

/// <summary>Womit sich der abgelaufene Übetimer bemerkbar macht.</summary>
public enum TimerSound
{
    /// <summary>Ein Wecker mit zwei Glocken und einem Hämmerchen.</summary>
    AlarmClock,

    /// <summary>Ein Türgong: „Bim, bam“ in fallender Quinte.</summary>
    Gong,

    /// <summary>Ein Schlag auf eine Glocke.</summary>
    Bell,

    /// <summary>Eine eigene Audiodatei.</summary>
    Custom,
}
