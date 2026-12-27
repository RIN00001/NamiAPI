using System;
using System.Collections;
using UnityEngine;

public enum GamePhase { MainMenu, VisualNovel, Briefing, Playing, ShiftSummary, Ending }

/// <summary>Coordinates the entire seven-day run. Uses one Gameplay Scene for simplicity.</summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Scene references; auto-found if left empty")]
    [SerializeField] public ResourceManager resources;
    [SerializeField] public DayManager days;
    [SerializeField] public CustomerSpawner spawner;
    [SerializeField] public PromptManager prompts;
    [SerializeField] public EndingManager endings;
    [SerializeField] public SaveManager saves;
    [SerializeField] public EnvironmentManager environment;
    [SerializeField] public UIManager ui;
    [Min(1f)] [SerializeField] public float shiftDurationSeconds = 240f;

    public GamePhase Phase { get; private set; } = GamePhase.MainMenu;
    public EndingType CurrentEnding { get; private set; }
    public bool IsPaused { get; private set; }
    public bool IsGameplayActive => Phase == GamePhase.Playing && !IsPaused;
    public bool IsTutorialRun { get; private set; }
    public int PromptsAccepted { get; private set; }
    public int PromptsRejected { get; private set; }
    public int PromptsCompleted { get; private set; }
    public int CustomersTimedOut { get; private set; }
    public int CurrentDay => days != null ? days.CurrentDay : 1;
    public bool HasSave => saves != null && saves.HasSave;
    public ResourceManager Resources => resources;
    public NamiAudio Sound { get; internal set; }
    public float ShiftElapsedSeconds => shiftElapsedSeconds;
    public float ShiftDurationSeconds => Mathf.Max(1f, shiftDurationSeconds);
    public string ShiftClock
    {
        get
        {
            int elapsedMinutes = Mathf.FloorToInt(Mathf.Clamp01(shiftElapsedSeconds / Mathf.Max(1f, shiftDurationSeconds)) * 8f * 60f);
            int totalMinutes = 9 * 60 + elapsedMinutes;
            return (totalMinutes / 60).ToString("00") + ":" + (totalMinutes % 60).ToString("00");
        }
    }
    public event Action<GamePhase> PhaseChanged;

    private ResourceSnapshot shiftStartStats;
    private int shiftStartAccepted, shiftStartRejected, shiftStartCompleted, shiftStartTimedOut;
    private float shiftElapsedSeconds;
    private bool finishingShift;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (resources == null) resources = FindAnyObjectByType<ResourceManager>();
        if (days == null) days = FindAnyObjectByType<DayManager>();
        if (spawner == null) spawner = FindAnyObjectByType<CustomerSpawner>();
        if (prompts == null) prompts = FindAnyObjectByType<PromptManager>();
        if (endings == null) endings = FindAnyObjectByType<EndingManager>();
        if (saves == null) saves = FindAnyObjectByType<SaveManager>();
        if (environment == null) environment = FindAnyObjectByType<EnvironmentManager>();
        if (ui == null) ui = FindAnyObjectByType<UIManager>();
    }

    private void Update()
    {
        if (Phase == GamePhase.Playing && !IsPaused)
            shiftElapsedSeconds = Mathf.Min(Mathf.Max(1f, shiftDurationSeconds), shiftElapsedSeconds + Time.deltaTime);
    }

    private void Start()
    {
        if (resources == null || days == null || spawner == null || prompts == null || endings == null || saves == null)
            Debug.LogError("NAMI setup incomplete: add all managers to the Scene.");
        if (resources != null) resources.StatsChanged += HandleStatsChanged;
        SetPhase(GamePhase.MainMenu);
    }

    private void OnDestroy()
    {
        if (resources != null) resources.StatsChanged -= HandleStatsChanged;
        Time.timeScale = 1f;
        if (Instance == this) Instance = null;
    }

    public void NewRun()
    {
        if (!ManagersReady()) return;
        StopAllCoroutines();
        IsPaused = false; Time.timeScale = 1f; finishingShift = false; IsTutorialRun = false;
        prompts.ResetJob(); spawner.StopAndClear();
        resources.ResetResources();
        PromptsAccepted = PromptsRejected = PromptsCompleted = CustomersTimedOut = 0;
        shiftElapsedSeconds = 0f;
        days.SetDay(1);
        saves.DeleteSave();
        SetPhase(GamePhase.VisualNovel);
        environment?.Refresh();
    }

    public void ContinueRun()
    {
        if (!ManagersReady()) return;
        if (!saves.TryLoad(out SaveManager.SaveData data))
        {
            ShowStatus("No valid save found.");
            return;
        }
        StopAllCoroutines();
        IsPaused = false; Time.timeScale = 1f; finishingShift = false; IsTutorialRun = false;
        prompts.ResetJob(); spawner.StopAndClear();
        resources.Restore(data.resources);
        days.SetDay(data.nextDay);
        PromptsAccepted = data.promptsAccepted;
        PromptsRejected = data.promptsRejected;
        PromptsCompleted = data.promptsCompleted;
        CustomersTimedOut = data.customersTimedOut;
        SetPhase(GamePhase.VisualNovel);
        environment?.Refresh();
    }

    public void OpenBriefing()
    {
        if (Phase != GamePhase.VisualNovel || !ManagersReady()) return;
        days.ApplyDayStart(resources);
        SetPhase(GamePhase.Briefing);
    }

    public bool StartTutorialRun()
    {
        if (!ManagersReady()) return false;
        StopAllCoroutines();
        IsPaused = false; Time.timeScale = 1f; finishingShift = false; IsTutorialRun = true;
        prompts.ResetJob(); spawner.StopAndClear();
        resources.ResetResources();
        PromptsAccepted = PromptsRejected = PromptsCompleted = CustomersTimedOut = 0;
        days.SetDay(1);
        days.ApplyDayStart(resources);
        shiftElapsedSeconds = 0f;
        environment?.Refresh();
        SetPhase(GamePhase.Playing);
        SnapshotShiftStart();
        PromptData[] dayPrompts = days.PromptsForCurrentDay();
        spawner.BeginDay(dayPrompts != null && dayPrompts.Length > 0
            ? new[] { dayPrompts[0] } : Array.Empty<PromptData>(), days.PatienceMultiplier);
        return true;
    }

    public void EndTutorialRun()
    {
        if (!IsTutorialRun) return;
        StopAllCoroutines();
        IsPaused = false; Time.timeScale = 1f; finishingShift = false; IsTutorialRun = false;
        prompts?.ResetJob(); spawner?.StopAndClear();
        environment?.Refresh();
        SetPhase(GamePhase.MainMenu);
    }

    public void StartShift()
    {
        if (Phase != GamePhase.Briefing || !ManagersReady()) return;
        shiftElapsedSeconds = 0f;
        SetPhase(GamePhase.Playing);
        SnapshotShiftStart();
        spawner.BeginDay(days.PromptsForCurrentDay(), days.PatienceMultiplier);
        ui?.ShowBanner(ui.UseIndonesian ? "HARI " + CurrentDay.ToString("00") + " · SHIFT DIMULAI" : "DAY " + CurrentDay.ToString("00") + " · SHIFT START",
            PromptCraft.TipForDay(CurrentDay, ui.UseIndonesian));
    }

    public void RestartShift()
    {
        if (Phase != GamePhase.Playing && Phase != GamePhase.ShiftSummary) return;
        StopAllCoroutines();
        IsPaused = false; Time.timeScale = 1f; finishingShift = false;
        prompts.ResetJob(); spawner.StopAndClear();
        // A normal mid-shift restart must keep this morning's valid checkpoint.
        // Replaying from a summary is the only case that invalidates a later save.
        if (!IsTutorialRun && Phase == GamePhase.ShiftSummary && saves != null &&
            saves.TryLoad(out var checkpoint) && checkpoint.nextDay > CurrentDay) saves.DeleteSave();
        resources.Restore(shiftStartStats);
        shiftElapsedSeconds = 0f;
        PromptsAccepted = shiftStartAccepted;
        PromptsRejected = shiftStartRejected;
        PromptsCompleted = shiftStartCompleted;
        CustomersTimedOut = shiftStartTimedOut;
        prompts.ResetShiftStats();
        SetPhase(GamePhase.Playing);
        PromptData[] shiftPrompts = days.PromptsForCurrentDay();
        spawner.BeginDay(IsTutorialRun && shiftPrompts != null && shiftPrompts.Length > 0
            ? new[] { shiftPrompts[0] } : shiftPrompts, days.PatienceMultiplier);
    }

    public void RegisterPromptAccepted() { PromptsAccepted++; ui?.Refresh(); }

    public void RegisterCustomerOutcome(CustomerOutcome outcome)
    {
        if (Phase != GamePhase.Playing) return;
        switch (outcome)
        {
            case CustomerOutcome.Completed: PromptsCompleted++; break;
            case CustomerOutcome.Rejected: PromptsRejected++; Sound?.Play(NamiCue.Decline); break;
            case CustomerOutcome.TimedOut: CustomersTimedOut++; Sound?.Play(NamiCue.Timeout); break;
        }
        ui?.Refresh();
    }

    public void CheckShiftComplete()
    {
        if (Phase != GamePhase.Playing || IsTutorialRun || finishingShift || spawner == null || !spawner.IsDayComplete) return;
        finishingShift = true;
        StartCoroutine(FinishAfterReaction());
    }

    private IEnumerator FinishAfterReaction()
    {
        ui?.ShowBanner(ui.UseIndonesian ? "SHIFT SELESAI" : "SHIFT COMPLETE", null);
        yield return new WaitForSeconds(1.8f);
        if (Phase != GamePhase.Playing || IsTutorialRun) yield break;
        SetPhase(GamePhase.ShiftSummary);
        if (!days.IsLastDay && saves != null)
        {
            saves.TrySave(new SaveManager.SaveData
            {
                nextDay = days.CurrentDay + 1,
                resources = resources.Snapshot(),
                promptsAccepted = PromptsAccepted,
                promptsRejected = PromptsRejected,
                promptsCompleted = PromptsCompleted,
                customersTimedOut = CustomersTimedOut
            });
        }
    }

    public void NextDayOrEnding()
    {
        if (Phase != GamePhase.ShiftSummary) return;
        finishingShift = false;
        if (days.IsLastDay)
        {
            EnterEnding(endings.Evaluate(resources, PromptsCompleted, PromptsRejected, CustomersTimedOut));
            return;
        }
        days.MoveToNextDay();
        SetPhase(GamePhase.VisualNovel);
    }

    private void HandleStatsChanged(ResourceSnapshot stats)
    {
        ui?.Refresh();
        if (Phase == GamePhase.Playing && stats.water <= 0)
            EnterEnding(EndingType.Drought);
    }

    public void EnterEnding(EndingType ending)
    {
        if (Phase == GamePhase.Ending) return;
        CurrentEnding = ending;
        StopAllCoroutines();
        IsPaused = false; Time.timeScale = 1f; finishingShift = false;
        prompts?.ResetJob();
        spawner?.StopAndClear();
        saves?.DeleteSave();
        SetPhase(GamePhase.Ending);
    }

    public void Pause()
    {
        if (Phase != GamePhase.Playing || IsPaused) return;
        IsPaused = true; Time.timeScale = 0f; ui?.Refresh();
    }

    public void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false; Time.timeScale = 1f; ui?.Refresh();
    }

    public void BackToMainMenu()
    {
        StopAllCoroutines();
        IsPaused = false; Time.timeScale = 1f; finishingShift = false; IsTutorialRun = false;
        prompts?.ResetJob(); spawner?.StopAndClear();
        SetPhase(GamePhase.MainMenu);
    }

    public void ShowStatus(string message) { ui?.ShowMessage(message); }

    public ResourceSnapshot ShiftStartStats => shiftStartStats;
    public int ShiftAccepted => PromptsAccepted - shiftStartAccepted;
    public int ShiftRejected => PromptsRejected - shiftStartRejected;
    public int ShiftCompleted => PromptsCompleted - shiftStartCompleted;
    public int ShiftTimedOut => CustomersTimedOut - shiftStartTimedOut;

    private void SnapshotShiftStart()
    {
        prompts?.ResetShiftStats();
        shiftStartStats = resources.Snapshot();
        shiftStartAccepted = PromptsAccepted;
        shiftStartRejected = PromptsRejected;
        shiftStartCompleted = PromptsCompleted;
        shiftStartTimedOut = CustomersTimedOut;
    }

    private bool ManagersReady() => resources != null && days != null && spawner != null &&
                                    prompts != null && endings != null && saves != null;

    private void SetPhase(GamePhase next)
    {
        Phase = next;
        PhaseChanged?.Invoke(next);
        ui?.Refresh();
    }
}
