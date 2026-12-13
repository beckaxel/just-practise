using JustPractise.App.Shell;
using JustPractise.Core.Tools;

namespace JustPractise.App.Tests.Shell;

internal sealed class FakeTool(ToolKind kind) : ITool
{
    public List<string> Calls { get; } = [];

    public ToolKind Kind => kind;

    public static IReadOnlyList<FakeTool> All() => [.. Enum.GetValues<ToolKind>().Select(kind => new FakeTool(kind))];

    public void Trigger() => Calls.Add("trigger");

    public void SwitchOff() => Calls.Add("off");

    public void PrepareSettings() => Calls.Add("settings");
}
