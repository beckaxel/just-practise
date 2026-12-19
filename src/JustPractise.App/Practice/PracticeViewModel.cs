using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Exercises;
using JustPractise.App.Localization;

namespace JustPractise.App.Practice;

/// <summary>
/// Der Modus „Üben“: links die Liste der Übungen, rechts die gewählte. Jede beginnt mit ihren Einstellungen; „Los“
/// startet einen Durchlauf, in dem jede Aufgabe einmal drankommt. Ist er zu Ende, sagt das ein Hinweis, und es geht zu
/// den Einstellungen zurück. Unterbrochene Durchläufe lassen sich fortsetzen. Diesen Ablauf haben alle Übungen gemeinsam.
/// </summary>
/// <remarks>Aufrufe kommen vom UI-Thread.</remarks>
public sealed partial class PracticeViewModel : ObservableObject
{
    /// <summary>Mehr Aufgaben zählt die Einstellungsseite nicht einzeln.</summary>
    private const int MaxShownCount = 100;

    private readonly Translator _translator;
    private readonly IReadOnlyList<IPracticeExercise> _exercises;

    public PracticeViewModel(Translator translator, ExerciseStore store, IReadOnlyList<IPracticeExercise> exercises)
    {
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(exercises);
        _translator = translator;
        _exercises = exercises;
        Items = [.. exercises.Select(exercise => new ExerciseItem(exercise.Kind))];
        Current = exercises[0];
        foreach (var exercise in exercises)
        {
            exercise.Setup.Changed += (_, _) => ShowState();
        }

        translator.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Translator.Language))
            {
                ShowTexts();
                ShowState();
            }
        };

        // Ein anderes Instrument hat eigene Einstellungen; die soll man sehen, bevor es weitergeht.
        store.Switched += (_, _) =>
        {
            foreach (var exercise in _exercises)
            {
                exercise.Setup.Load();
            }

            Stop();
        };
        ShowTexts();
        ShowState();
    }

    public IReadOnlyList<ExerciseItem> Items { get; }

    /// <summary>Die gewählte Übung.</summary>
    [ObservableProperty]
    public partial IPracticeExercise Current { get; private set; }

    /// <summary>Die Übung läuft; sonst stehen ihre Einstellungen da.</summary>
    [ObservableProperty]
    public partial bool IsRunning { get; private set; }

    /// <summary>Der Durchlauf ist zu Ende; der Hinweis darauf steht offen.</summary>
    [ObservableProperty]
    public partial bool IsFinished { get; private set; }

    /// <summary>Wie viele Aufgaben es waren, im Hinweis am Ende.</summary>
    [ObservableProperty]
    public partial string FinishedText { get; private set; } = "";

    /// <summary>Wie viele Aufgaben es mit dieser Wahl werden; oder was noch fehlt.</summary>
    [ObservableProperty]
    public partial string CountText { get; private set; } = "";

    /// <summary>Ein unterbrochener Durchlauf lässt sich fortsetzen.</summary>
    [ObservableProperty]
    public partial bool CanResume { get; private set; }

    /// <summary>Die wievielte Aufgabe gerade dran ist, z. B. „Aufgabe 5 von 48“.</summary>
    [ObservableProperty]
    public partial string ProgressText { get; private set; } = "";

    /// <summary>Was der große Knopf während der Übung tut: „Weiter“, bei der letzten Aufgabe „Fertig“.</summary>
    [ObservableProperty]
    public partial string NextText { get; private set; } = "";

    [ObservableProperty]
    public partial string Title { get; private set; } = "";

    /// <summary>Wählt eine Übung in der Liste; sie beginnt immer mit ihren Einstellungen.</summary>
    [RelayCommand]
    private void Select(ExerciseItem item)
    {
        Current = _exercises.Single(exercise => exercise.Kind == item.Kind);
        Stop();
        ShowTexts();
    }

    /// <summary>Ein neuer Durchlauf; ein unterbrochener ist damit verworfen.</summary>
    [RelayCommand(CanExecute = nameof(CanStart))]
    private void Start()
    {
        Current.Begin();
        IsRunning = true;
        ShowState();
    }

    [RelayCommand]
    private void Resume()
    {
        if (CanResume)
        {
            Current.GoOn();
            IsRunning = true;
            ShowState();
        }
    }

    private bool CanStart() => Current.Setup.IsComplete;

    /// <summary>Zurück zu den Einstellungen; der Durchlauf ist damit unterbrochen.</summary>
    [RelayCommand]
    private void ChangeSetup() => Stop();

    /// <summary>Die nächste Aufgabe (Taste N); nach der letzten ist der Durchlauf zu Ende.</summary>
    [RelayCommand(CanExecute = nameof(CanGoOn))]
    public void Next()
    {
        if (!CanGoOn())
        {
            return;
        }

        var count = Current.Run.Tasks.Count;
        if (!Current.MoveNext())
        {
            FinishedText = _translator.Format("practice.finished", new Dictionary<string, object?> { ["tasks"] = Tasks(count) });
            IsFinished = true;
        }

        ShowState();
    }

    private bool CanGoOn() => IsRunning && !IsFinished;

    /// <summary>Schließt den Hinweis am Ende: zurück zu den Einstellungen.</summary>
    [RelayCommand]
    private void Confirm() => Stop();

    private void Stop()
    {
        IsRunning = false;
        IsFinished = false;
        ShowState();
    }

    /// <summary>Die Stimmung hat sich geändert: Die Übungen schreiben darin.</summary>
    public void OnTranspositionChanged()
    {
        foreach (var exercise in _exercises)
        {
            exercise.OnTranspositionChanged();
        }
    }

    private string Tasks(int count) =>
        count == 1 ? _translator.Get("practice.oneTask")
        : _translator.Format("practice.tasks", new Dictionary<string, object?> { ["count"] = count });

    private void ShowState()
    {
        var setup = Current.Setup;
        CountText = !setup.IsComplete ? setup.MissingText
            : setup.TaskCount > MaxShownCount ? _translator.Format("practice.manyTasks", new Dictionary<string, object?> { ["count"] = MaxShownCount })
            : Tasks(setup.TaskCount);
        CanResume = Current.CanResume;
        var run = Current.Run;
        if (run.IsOpen)
        {
            // Am Ende bleibt stehen, was zuletzt da war; der Hinweis liegt darüber.
            ProgressText = _translator.Format("practice.progress", new Dictionary<string, object?> { ["position"] = run.Position + 1, ["count"] = run.Tasks.Count });
            NextText = _translator.Get(run.IsLast ? "practice.finish" : "practice.next");
        }

        StartCommand.NotifyCanExecuteChanged();
        NextCommand.NotifyCanExecuteChanged();
    }

    private void ShowTexts()
    {
        foreach (var item in Items)
        {
            var name = item.Kind.ToString().ToLowerInvariant();
            item.Title = _translator.Get($"practice.{name}.title");
            item.Description = _translator.Get($"practice.{name}.description");
            item.IsSelected = item.Kind == Current.Kind;
        }

        Title = Items.Single(item => item.IsSelected).Title;
    }
}
