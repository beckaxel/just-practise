using JustPractise.Core.Exercises;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Exercises;

/// <summary>Liest und ändert den Abschnitt einer Übung in <c>settings.json</c>.</summary>
/// <param name="read">holt den Abschnitt der Übung</param>
/// <param name="write">setzt ihn ein</param>
public sealed class TaskStore<TSettings, TKind>(
    DataFileKeeper<AppSettings> settings,
    Func<ExerciseSettings, TSettings> read,
    Func<ExerciseSettings, TSettings, ExerciseSettings> write) : ITaskStore
    where TSettings : class, ITaskSettings<TSettings, TKind>
    where TKind : struct, Enum
{
    public TSettings Value => read(settings.Value.Exercises);

    public RootSelection Roots => Value.Roots;

    public IReadOnlyList<Enum> Kinds => [.. Value.Kinds.Select(kind => (Enum)kind)];

    public int? Level => Value.Level;

    public bool ShowsKeyboard => Value.ShowsKeyboard;

    public bool PlaysRoot => Value.PlaysRoot;

    public bool ChangeRoots(Func<RootSelection, RootSelection> change) => Change(value => value.WithRoots(change));

    public bool ChangeKinds(IEnumerable<Enum> kinds) => Change(value => value.WithKinds(kinds.Cast<TKind>()));

    public bool ChangeLevel(int level) => Change(value => value.WithLevel(level));

    public bool ChangeKeyboard(bool shown) => Change(value => value.WithKeyboard(shown));

    public bool ChangePlayRoot(bool play) => Change(value => value.WithPlayRoot(play));

    private bool Change(Func<TSettings, TSettings> change)
    {
        var before = Value;
        settings.Update(all =>
        {
            var value = change(read(all.Exercises));
            return value.Equals(read(all.Exercises)) ? all : all with { Exercises = write(all.Exercises, value) };
        });
        return !Value.Equals(before);
    }
}
