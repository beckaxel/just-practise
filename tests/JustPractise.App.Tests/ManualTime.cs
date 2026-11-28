namespace JustPractise.App.Tests;

/// <summary>Eine Uhr, die nur weitergeht, wenn der Test es sagt.</summary>
internal sealed class ManualTime : TimeProvider
{
    private long _ticks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => _ticks;

    public void Advance(TimeSpan by) => _ticks += by.Ticks;
}
