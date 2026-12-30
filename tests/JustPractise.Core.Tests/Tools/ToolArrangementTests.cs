using JustPractise.Core.Tools;

namespace JustPractise.Core.Tests.Tools;

public sealed class ToolArrangementTests
{
    private const ToolKind Key = ToolKind.RootGenerator;

    [Fact]
    public void ShowsAllToolsInTheDefaultOrder()
    {
        Assert.Equal([Key, ToolKind.Tuner, ToolKind.Metronome, ToolKind.Timer], ToolArrangement.Default.Shown);
        Assert.True(ToolArrangement.Default.ToState().IsDefault);
    }

    [Fact]
    public void HidesToolsThatAreOffButKeepsTheirPlace()
    {
        var arrangement = ToolArrangement.Default.Switch(ToolKind.Metronome, on: false);

        Assert.Equal([Key, ToolKind.Tuner, ToolKind.Timer], arrangement.Shown);
        Assert.False(arrangement.IsOn(ToolKind.Metronome));
        Assert.Equal([Key, ToolKind.Tuner, ToolKind.Metronome, ToolKind.Timer], arrangement.Switch(ToolKind.Metronome, on: true).Shown);
    }

    [Fact]
    public void CanSwitchEveryToolOff()
    {
        var arrangement = ToolArrangement.Default;
        foreach (var tool in ToolArrangement.DefaultOrder)
        {
            arrangement = arrangement.Switch(tool, on: false);
        }

        Assert.Empty(arrangement.Shown);
    }

    [Theory]
    [InlineData(0, new[] { ToolKind.Timer, Key, ToolKind.Tuner, ToolKind.Metronome })]
    [InlineData(2, new[] { Key, ToolKind.Tuner, ToolKind.Timer, ToolKind.Metronome })]
    [InlineData(9, new[] { Key, ToolKind.Tuner, ToolKind.Metronome, ToolKind.Timer })]
    public void MovesAToolToAPosition(int index, ToolKind[] expected)
    {
        Assert.Equal(expected, ToolArrangement.Default.Move(ToolKind.Timer, index).Order);
    }

    [Fact]
    public void RoundTripsThroughTheDeviceMemory()
    {
        var arrangement = ToolArrangement.Default.Move(ToolKind.Timer, 0).Switch(ToolKind.Tuner, on: false);

        var state = arrangement.ToState();

        Assert.Equal(["timer", "keyOfTheWeek", "tuner", "metronome"], state.Order);
        Assert.Equal(["tuner"], state.Off);
        Assert.True(ToolArrangement.From(state).SameAs(arrangement));
    }

    [Fact]
    public void SavesOnlyTheSwitchWhenTheOrderIsTheDefault()
    {
        var state = ToolArrangement.Default.Switch(ToolKind.Timer, on: false).ToState();

        Assert.Empty(state.Order);
        Assert.Equal(["timer"], state.Off);
    }

    [Fact]
    public void PutsMissingToolsAtTheirDefaultPlaceAndIgnoresUnknownNames()
    {
        var arrangement = ToolArrangement.From(new ToolsState { Order = ["timer", "laser", "timer", "keyOfTheWeek", "tuner"], Off = ["laser"] });

        Assert.Equal([ToolKind.Timer, Key, ToolKind.Tuner, ToolKind.Metronome], arrangement.Order);
        Assert.Equal(arrangement.Order, arrangement.Shown);
    }

    [Fact]
    public void PutsAMissingFirstToolAtTheStart()
    {
        var arrangement = new ToolArrangement([ToolKind.Timer, ToolKind.Metronome], []);

        Assert.Equal([Key, ToolKind.Tuner, ToolKind.Timer, ToolKind.Metronome], arrangement.Order);
    }

    [Fact]
    public void AddsTheRootGeneratorInFrontOfAnOrderSavedBeforeItExisted()
    {
        var arrangement = ToolArrangement.From(new ToolsState { Order = ["timer", "tuner", "metronome"], Off = ["metronome"] });

        Assert.Equal([Key, ToolKind.Timer, ToolKind.Tuner, ToolKind.Metronome], arrangement.Order);
        Assert.True(arrangement.IsOn(Key));
    }

    /// <summary>Den Quintenzirkel gibt es nur in der neuen Oberfläche, auch wenn er in der Datei stünde.</summary>
    [Fact]
    public void LeavesOutToolsThatHaveNoCard() =>
        Assert.Equal(ToolArrangement.DefaultOrder, new ToolArrangement([ToolKind.CircleOfFifths], [ToolKind.CircleOfFifths]).Shown);
}
