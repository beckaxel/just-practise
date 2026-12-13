using JustPractise.App.Instruments;
using JustPractise.Core.Exercises;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Exercises;

/// <summary>Die Einstellungen aller Übungen für das gewählte Instrument.</summary>
public sealed class ExerciseStore
{
    private readonly DataFileKeeper<AppSettings> _settings;
    private readonly InstrumentScope _scope;

    public ExerciseStore(DataFileKeeper<AppSettings> settings, InstrumentScope scope)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(scope);
        _settings = settings;
        _scope = scope;
        scope.PropertyChanged += (_, _) => Switched?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Ein anderes Instrument ist gewählt: <see cref="Value"/> ist jetzt seines.</summary>
    public event EventHandler? Switched;

    public ExerciseSettings Value => _settings.Value.ExercisesFor(_scope.Instrument);

    /// <summary>Ändert die Einstellungen; gibt <paramref name="change"/> dasselbe Objekt zurück, wird nichts geschrieben.</summary>
    public void Update(Func<ExerciseSettings, ExerciseSettings> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        var instrument = _scope.Instrument;
        _settings.Update(settings =>
        {
            var before = settings.ExercisesFor(instrument);
            var after = change(before);
            return ReferenceEquals(after, before) ? settings : settings.WithExercises(instrument, after);
        });
    }
}
