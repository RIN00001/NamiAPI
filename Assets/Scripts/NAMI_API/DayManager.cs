using System;
using UnityEngine;

[Serializable]
public class DaySchedule
{
    [Range(1, 7)] public int dayNumber = 1;
    public PromptData[] prompts;
    [Tooltip("Resources restored or changed when this day's briefing opens.")]
    public int waterChange;
    public int happinessChange;
    public int socialChange;
    [Min(0.1f)] public float patienceMultiplier = 1f;
}

/// <summary>Defines which prompts occur per shift; no scene reload is required.</summary>
public class DayManager : MonoBehaviour
{
    [Min(1)] [SerializeField] public int maxDays = 7;
    [SerializeField] public DaySchedule[] schedules;
    [Tooltip("Used if a day has no matching schedule. Assign at least one prompt asset.")]
    [SerializeField] public PromptData[] fallbackPrompts;

    public int CurrentDay { get; private set; } = 1;
    public int MaxDays => maxDays;
    public bool IsLastDay => CurrentDay >= maxDays;

    public void SetDay(int day) { CurrentDay = Mathf.Clamp(day, 1, maxDays); }
    public bool MoveToNextDay()
    {
        if (IsLastDay) return false;
        CurrentDay++;
        return true;
    }

    public PromptData[] PromptsForCurrentDay()
    {
        DaySchedule schedule = FindSchedule();
        return schedule != null && schedule.prompts != null && schedule.prompts.Length > 0
            ? schedule.prompts : fallbackPrompts;
    }

    public float PatienceMultiplier
    {
        get { DaySchedule s = FindSchedule(); return s == null ? 1f : Mathf.Max(0.1f, s.patienceMultiplier); }
    }

    public void ApplyDayStart(ResourceManager resources)
    {
        DaySchedule s = FindSchedule();
        if (s == null || resources == null) return;
        resources.ChangeWater(s.waterChange);
        resources.ChangeHappiness(s.happinessChange);
        resources.ChangeSocial(s.socialChange);
    }

    private DaySchedule FindSchedule()
    {
        if (schedules == null) return null;
        foreach (DaySchedule s in schedules)
            if (s != null && s.dayNumber == CurrentDay) return s;
        return null;
    }
}
