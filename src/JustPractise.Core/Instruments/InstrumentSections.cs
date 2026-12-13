using JustPractise.Core.DataFiles;

namespace JustPractise.Core.Instruments;

/// <summary>Abschnitte je Instrument: lesen mit Standardwert, schreiben nur, was vom Standard abweicht.</summary>
internal static class InstrumentSections
{
    public static IReadOnlyDictionary<string, T> With<T>(this IReadOnlyDictionary<string, T> sections, string instrument, T section)
        where T : IDataSection
    {
        var changed = new Dictionary<string, T>(sections, StringComparer.Ordinal);
        if (section.IsDefault)
        {
            changed.Remove(instrument);
        }
        else
        {
            changed[instrument] = section;
        }

        return changed;
    }
}
