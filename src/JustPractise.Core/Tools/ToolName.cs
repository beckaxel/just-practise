using System.Text.Json;

namespace JustPractise.Core.Tools;

/// <summary>Die Namen der Werkzeuge in <c>settings.json</c> und <c>device.json</c>.</summary>
public static class ToolName
{
    /// <summary>So hieß der Grundton-Generator zuerst; in den Dateien bleibt es dabei, damit vorhandene weiter gelten.</summary>
    private const string RootGenerator = "keyOfTheWeek";

    public static string ToFile(ToolKind tool) =>
        tool == ToolKind.RootGenerator ? RootGenerator : JsonNamingPolicy.CamelCase.ConvertName(tool.ToString());

    /// <summary>Unbekannte Namen, z. B. von einer neueren Version, ergeben <c>null</c>.</summary>
    public static ToolKind? FromFile(string name)
    {
        foreach (var tool in Enum.GetValues<ToolKind>())
        {
            if (string.Equals(ToFile(tool), name, StringComparison.OrdinalIgnoreCase))
            {
                return tool;
            }
        }

        return null;
    }
}
