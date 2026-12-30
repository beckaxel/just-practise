using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustPractise.App.Exercises;
using JustPractise.App.Localization;
using JustPractise.Core.Exercises;
using JustPractise.Core.Settings;
using JustPractise.Storage;

namespace JustPractise.App.Practice;

/// <summary>
/// Der Modus „Üben“: links die Liste der Übungen, rechts die gewählte. Jede beginnt mit ihren Einstellungen; „Los“
/// startet einen Durchlauf, in dem jede Aufgabe einmal drankommt, und nicht Gelöstes noch einmal. Ist er zu Ende, sagt das ein Hinweis, und es geht zu
/// den Einstellungen zurück. Unterbrochene Durchläufe lassen sich fortsetzen. Diesen Ablauf haben alle Übungen gemeinsam.
/// </summary>
/// <remarks>Aufrufe kommen vom UI-Thread.</remarks>
public sealed partial class PracticeViewModel : ObservableObject
{
    private readonly Translator _translator;
    private readonly DataFileKeeper<DeviceMemory> _memory;
    private readonly ExerciseInput _input;
    private readonly IReadOnlyList<IPracticeExercise> _exercises;
    private readonly TimeProvider _time;
    private bool _isShown;
    private long? _advanceAt;
    private long _advanceTicks;

    /// <param name="memory">merkt sich die gewählte Übung</param>
    /// <param name="answerTime">sagt, ob es nach der Antwort von selbst weitergeht und wann</param>
    /// <param name="input">Mikrofon und MIDI; offen nur, solange eine Übung läuft, die zuhört</param>
    public PracticeViewModel(
        Translator translator,
        ExerciseStore store,
        DataFileKeeper<DeviceMemory> memory,
        ExerciseInput input,
        IReadOnlyList<IPracticeExercise> exercises,
        AnswerTimeChoice answerTime,
        TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(memory);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(exercises);
        ArgumentNullException.ThrowIfNull(answerTime);
        ArgumentNullException.ThrowIfNull(time);
        AnswerTime = answerTime;
        answerTime.Changed += (_, _) =>
        {
            if (_advanceAt is not null)
            {
                PlanAdvance(); // von jetzt an die neue Zeit, auch wenn die alte schon um ist
            }
        };
        _time = time;
        _translator = translator;
        _memory = memory;
        _input = input;
        _exercises = exercises;
        Items = [.. exercises.Select(exercise => new ExerciseItem(exercise.Kind))];
        Current = exercises.FirstOrDefault(exercise => Name(exercise.Kind) == memory.Value.Layout.Exercise) ?? exercises[0];
        foreach (var exercise in exercises)
        {
            exercise.Setup.Changed += (_, _) =>
            {
                // Mitten in der Übung lässt sich die Eingabe umschalten, auch auf das Mikrofon.
                if (IsRunning)
                {
                    Listen();
                }

                ShowState();
            };
            exercise.Answered += (_, _) =>
            {
                PlanAdvance();
                ShowState();
            };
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
            Stop(); // zuerst, damit die neuen Einstellungen kein Mikrofon öffnen
            foreach (var exercise in _exercises)
            {
                exercise.Setup.StepIndex = 0;
                exercise.Setup.Load();
            }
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

    /// <summary>Eine Runde ist um, und es kommt noch einmal etwas dran; der Hinweis darauf steht offen.</summary>
    [ObservableProperty]
    public partial bool IsRoundOver { get; private set; }

    /// <summary>Wie viele Aufgaben noch einmal drankommen, im Hinweis am Ende einer Runde.</summary>
    [ObservableProperty]
    public partial string AgainText { get; private set; } = "";

    /// <summary>Die Übung prüft und läuft: Es steht da, wie die Aufgaben dieser Runde ausgegangen sind.</summary>
    [ObservableProperty]
    public partial bool ShowsTally { get; private set; }

    [ObservableProperty]
    public partial string RightText { get; private set; } = "";

    [ObservableProperty]
    public partial int RightCount { get; private set; }

    [ObservableProperty]
    public partial string WrongText { get; private set; } = "";

    [ObservableProperty]
    public partial int WrongCount { get; private set; }

    [ObservableProperty]
    public partial string SkippedText { get; private set; } = "";

    [ObservableProperty]
    public partial int SkippedCount { get; private set; }

    /// <summary>Wie viele Aufgaben es waren, im Hinweis am Ende.</summary>
    [ObservableProperty]
    public partial string FinishedText { get; private set; } = "";

    /// <summary>Wie viele Aufgaben es mit dieser Wahl werden; oder was noch fehlt.</summary>
    [ObservableProperty]
    public partial string CountText { get; private set; } = "";

    /// <summary>Die Seiten der Einstellungen; man wechselt jederzeit zwischen ihnen.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<SetupTab> Tabs { get; private set; } = [];

    /// <summary>Ein unterbrochener Durchlauf lässt sich fortsetzen, auch wenn inzwischen etwas anderes gewählt ist.</summary>
    [ObservableProperty]
    public partial bool CanResume { get; private set; }

    /// <summary>Zu sehen ist eine frühere Aufgabe, nicht die, die dran ist.</summary>
    [ObservableProperty]
    public partial bool IsLookingBack { get; private set; }

    /// <summary>„Automatisch weiter“: ob und wann es nach der Antwort von selbst weitergeht.</summary>
    public AnswerTimeChoice AnswerTime { get; }

    /// <summary>Wie viel der Zeit bis zur nächsten Aufgabe noch übrig ist, von 1 bis 0; 0 auch, wenn es nicht von selbst weitergeht.</summary>
    [ObservableProperty]
    public partial double Countdown { get; private set; }

    /// <summary>Wo man in der Runde steht.</summary>
    [ObservableProperty]
    public partial PracticeProgress? Progress { get; private set; }

    /// <summary>Die wievielte Aufgabe zu sehen ist, z. B. „Aufgabe 5 von 48“.</summary>
    [ObservableProperty]
    public partial string ProgressText { get; private set; } = "";

    /// <summary>Wo es mit „Fortsetzen“ weitergeht, auch in einer Wiederholung kurz „Aufgabe 5 von 48“: Es steht im Knopf.</summary>
    [ObservableProperty]
    public partial string ResumeText { get; private set; } = "";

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
        Current.Setup.StepIndex = 0;
        _memory.Update(memory =>
        {
            var layout = memory.Layout with { Exercise = Current == _exercises[0] ? null : Name(Current.Kind) };
            return layout == memory.Layout ? memory : memory with { Layout = layout };
        });
        Stop();
        ShowTexts();
    }

    [RelayCommand]
    private void SelectTab(SetupTab tab) => ShowStep(tab.Index);

    /// <summary>Zur nächsten Seite der Einstellungen.</summary>
    [RelayCommand(CanExecute = nameof(CanGoToNextStep))]
    private void NextStep() => ShowStep(Current.Setup.StepIndex + 1);

    private bool CanGoToNextStep() => Current.Setup.StepIndex < Tabs.Count - 1;

    /// <summary>Zur vorigen Seite der Einstellungen.</summary>
    [RelayCommand(CanExecute = nameof(CanGoToPreviousStep))]
    private void PreviousStep() => ShowStep(Current.Setup.StepIndex - 1);

    private bool CanGoToPreviousStep() => Current.Setup.StepIndex > 0;

    private void ShowStep(int index)
    {
        Current.Setup.StepIndex = index;
        ShowState();
    }

    /// <summary>Ein neuer Durchlauf, auch gleich nach dem Ende des letzten; ein unterbrochener ist damit verworfen.</summary>
    [RelayCommand(CanExecute = nameof(CanStart))]
    private void Start()
    {
        Current.Begin();
        IsRunning = true;
        IsFinished = false;
        IsRoundOver = false;
        Listen();
        ShowState();
    }

    /// <summary>Setzt den unterbrochenen Durchlauf fort. Ist inzwischen etwas anderes gewählt, gilt wieder, was zu ihm gehört.</summary>
    [RelayCommand]
    private void Resume()
    {
        if (CanResume)
        {
            if (IsSetupChanged)
            {
                Current.Setup.Restore(Current.Run.Tasks);
            }

            Current.GoOn();
            IsRunning = true;
            Listen();
            ShowState();
        }
    }

    /// <summary>Gewählt sind andere Aufgaben als die des unterbrochenen Durchlaufs.</summary>
    private bool IsSetupChanged => Current.Run.CanResume && !Current.Run.HasTasks(Current.Setup.Tasks);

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

        if (Current.IsLookingBack)
        {
            Look(Current.ShownPosition + 1);
            return;
        }

        var run = Current.Run;
        if (Current.IsChecked && run.IsLast && !IsRoundOver && (run.Missed.Count > 0 || !Current.IsSolved))
        {
            // Erst zeigen, wie die Runde ausging; der nächste Schritt beginnt die Wiederholung.
            IsRoundOver = true;
            Current.Pause();
            PlanAdvance();
            ShowState();
            return;
        }

        IsRoundOver = false;
        if (!Current.MoveNext())
        {
            var text = !Current.IsChecked ? "practice.finished" : run.OnceCount == run.TaskCount ? "practice.allSolved" : "practice.solved";
            FinishedText = _translator.Format(text, new Dictionary<string, object?> { ["tasks"] = Tasks(run.TaskCount), ["once"] = run.OnceCount });
            IsFinished = true;
        }

        PlanAdvance(); // erst jetzt: Am Ende bleibt die letzte Antwort stehen, aber es geht nicht mehr weiter
        ShowState();
    }

    /// <summary>Überspringt die Aufgabe, die dran ist; sie kommt am Ende der Runde noch einmal. Nach der Antwort gibt es nichts mehr zu überspringen.</summary>
    [RelayCommand(CanExecute = nameof(CanSkip))]
    private void Skip() => Next();

    private bool CanSkip() => CanLook() && !Current.IsLookingBack && !Current.IsAnswered;

    /// <summary>Zurück zur vorigen Aufgabe der Runde; dann geht nichts von selbst weiter.</summary>
    [RelayCommand(CanExecute = nameof(CanLookBack))]
    private void LookBack() => Look(Current.ShownPosition - 1);

    private bool CanLookBack() => CanLook() && Current.ShownPosition > 0;

    /// <summary>Gleich wieder zu der Aufgabe, die dran ist.</summary>
    [RelayCommand(CanExecute = nameof(CanReturn))]
    private void Return() => Look(Current.Run.RoundPosition);

    private bool CanReturn() => CanLook() && Current.IsLookingBack;

    /// <summary>Zeigt eine Aufgabe der Runde, bis zu der, die dran ist.</summary>
    /// <param name="position">die wievielte, ab 0</param>
    [RelayCommand(CanExecute = nameof(CanLook))]
    private void Look(int position)
    {
        Current.Look(position);
        PlanAdvance();
        ShowState();
    }

    private bool CanLook() => CanGoOn() && !IsRoundOver && Current.IsChecked;

    /// <summary>Steht die Antwort da, läuft ab jetzt die Zeit bis zur nächsten Aufgabe. Ob es dann wirklich von selbst weitergeht, sagt „Automatisch weiter“ (<see cref="AnswerTime"/>).</summary>
    private void PlanAdvance()
    {
        _advanceTicks = (long)(AnswerTime.Time.TotalSeconds * _time.TimestampFrequency);
        _advanceAt = IsListening && !IsFinished && !IsRoundOver && Current.IsAnswered && !Current.IsLookingBack
            ? _time.GetTimestamp() + _advanceTicks
            : null;
        ShowCountdown();
    }

    private void ShowCountdown() =>
        Countdown = _advanceAt is { } at && AnswerTime.IsAutoAdvance
            ? Math.Clamp((at - _time.GetTimestamp()) / (double)_advanceTicks, 0, 1)
            : 0;

    private bool CanGoOn() => IsRunning && !IsFinished;

    /// <summary>Schließt den Hinweis am Ende: zurück zu den Einstellungen.</summary>
    [RelayCommand]
    private void Confirm() => Stop();

    private void Stop()
    {
        IsRunning = false;
        IsFinished = false;
        IsRoundOver = false;
        Listen();
        ShowState();
    }

    /// <summary>Ob der Modus „Üben“ zu sehen ist; nur dann hört eine Übung zu.</summary>
    public void SetShown(bool shown)
    {
        _isShown = shown;
        Listen();
    }

    /// <summary>Wertet aus, was gespielt wurde; die Oberfläche ruft das etwa 30-mal pro Sekunde auf.</summary>
    public void Tick()
    {
        if (IsListening && IsRoundOver)
        {
            _input.Read(_ => { }); // Unter dem Hinweis zählt nichts, was man spielt.
        }
        else if (IsListening)
        {
            Current.Tick();
            if (_advanceAt is { } at && _time.GetTimestamp() >= at && !Current.IsSounding && AnswerTime.IsAutoAdvance)
            {
                Next();
            }

            ShowCountdown();
        }
    }

    /// <summary>Spielt den Grundton der Aufgabe (Taste R).</summary>
    public void PlayRoot()
    {
        if (CanGoOn())
        {
            Current.PlayRoot();
        }
    }

    /// <summary>Spielt, was gesucht ist (Umschalt+R).</summary>
    public void PlayTarget()
    {
        if (CanGoOn())
        {
            Current.PlayTarget();
        }
    }

    private bool IsListening => _isShown && IsRunning && Current.IsChecked;

    /// <summary>
    /// MIDI hört zu, solange eine solche Übung läuft, das Mikrofon, wenn es als Eingabe gewählt ist. Am Ende eines Durchlaufs bleibt
    /// es offen, falls man gleich noch einmal von vorne beginnt.
    /// </summary>
    private void Listen()
    {
        if (IsListening && Current.UsesMicrophone)
        {
            _input.StartListening();
        }
        else
        {
            _input.StopListening();
        }

        if (!IsListening)
        {
            foreach (var exercise in _exercises)
            {
                exercise.Pause();
            }
        }

        _input.SetShown(IsListening);
        PlanAdvance();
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
        foreach (var tab in Tabs)
        {
            tab.IsSelected = tab.Index == setup.StepIndex;
        }

        CanResume = Current.Run.CanResume;
        CountText = !setup.IsComplete ? setup.MissingText
            : IsSetupChanged ? _translator.Format("practice.changed", new Dictionary<string, object?> { ["tasks"] = Tasks(setup.Tasks.Count) })
            : Tasks(setup.Tasks.Count);
        var run = Current.Run;
        if (run.IsOpen)
        {
            // Am Ende bleibt stehen, was zuletzt da war; der Hinweis liegt darüber.
            IsLookingBack = IsRunning && Current.IsLookingBack;
            ProgressText = _translator.Format(
                IsLookingBack ? "practice.lookingBack" : run.IsRepeat ? "practice.repeat" : "practice.progress",
                new Dictionary<string, object?> { ["position"] = (IsLookingBack ? Current.ShownPosition : run.RoundPosition) + 1, ["count"] = run.RoundCount });
            ResumeText = _translator.Format(
                "practice.progress", new Dictionary<string, object?> { ["position"] = run.RoundPosition + 1, ["count"] = run.RoundCount });
            NextText = _translator.Get(!Current.IsLookingBack && run.IsLast && run.Missed.Count == 0 && Current.IsSolved ? "practice.finish" : "practice.next");
            ShowTally(run);
            Progress = ShowProgress(run);
        }

        ShowsTally = IsRunning && Current.IsChecked;
        StartCommand.NotifyCanExecuteChanged();
        NextStepCommand.NotifyCanExecuteChanged();
        PreviousStepCommand.NotifyCanExecuteChanged();
        NextCommand.NotifyCanExecuteChanged();
        SkipCommand.NotifyCanExecuteChanged();
        LookBackCommand.NotifyCanExecuteChanged();
        LookCommand.NotifyCanExecuteChanged();
        ReturnCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Die Zahlen der Runde; die Aufgabe, die dran ist, zählt mit, sobald sie beantwortet oder die Runde um ist.</summary>
    private void ShowTally(PracticeRun run)
    {
        var tally = run.Tally;
        if (Current.IsAnswered || IsRoundOver)
        {
            tally = Current.IsSolved ? tally with { Right = tally.Right + 1 }
                : Current.IsSkipped ? tally with { Skipped = tally.Skipped + 1 }
                : tally with { Wrong = tally.Wrong + 1 };
        }

        RightCount = tally.Right;
        RightText = Count("practice.right", tally.Right);
        WrongCount = tally.Wrong;
        WrongText = Count("practice.wrong", tally.Wrong);
        SkippedCount = tally.Skipped;
        SkippedText = Count("practice.skipped", tally.Skipped);
        AgainText = tally.Again == 1 ? _translator.Get("practice.oneAgain") : Count("practice.tasksAgain", tally.Again);
    }

    /// <summary>Alle Aufgaben der Runde; die, die dran ist, zeigt ihr Ergebnis, sobald es feststeht.</summary>
    private PracticeProgress ShowProgress(PracticeRun run)
    {
        var outcomes = Enumerable.Range(0, run.RoundCount).Select(run.OutcomeAt).ToArray();
        if (Current.IsAnswered || IsRoundOver)
        {
            outcomes[run.RoundPosition] = Current.IsSolved ? TaskOutcome.Right : Current.IsSkipped ? TaskOutcome.Skipped : TaskOutcome.Wrong;
        }

        return new PracticeProgress(outcomes, IsLookingBack ? Current.ShownPosition : run.RoundPosition, run.RoundPosition);
    }

    private string Count(string text, int count) =>
        _translator.Format(text, new Dictionary<string, object?> { ["count"] = count });

    private static string Name(ExerciseKind kind) => kind.ToString().ToLowerInvariant();

    private void ShowTexts()
    {
        foreach (var item in Items)
        {
            var name = Name(item.Kind);
            item.Title = _translator.Get($"practice.{name}.title");
            item.Description = _translator.Get($"practice.{name}.description");
            item.IsSelected = item.Kind == Current.Kind;
        }

        Title = Items.Single(item => item.IsSelected).Title;
        Tabs = [.. Current.Setup.StepTitles.Select((title, index) => new SetupTab(title, index) { IsSelected = index == Current.Setup.StepIndex })];
        NextStepCommand.NotifyCanExecuteChanged();
    }
}
