using UnityEngine;

/// <summary>Create assets using Assets > Create > NAMI API > Prompt.</summary>
[CreateAssetMenu(fileName = "Prompt_", menuName = "NAMI API/Prompt")]
public class PromptData : ScriptableObject
{
    [Header("Identity")]
    public string promptId = "P001";
    public string title = "Summarize a report";
    [TextArea(2, 5)] public string description = "A customer needs a summary.";
    public string customerName = "Customer";
    public bool isJunkPrompt;

    [Header("Difficulty")]
    [Range(0, 100)] public int requiredQuality = 70;
    [Min(5f)] public float patienceSeconds = 45f;

    [Header("Consequences: edit to balance your game")]
    public int successHappiness = 8;
    public int failureHappiness = -10;
    public int successSocial = 3;
    public int failureSocial = -2;
    public int rejectHappiness = -4;
    public int rejectSocial = 0;
    public int timeoutHappiness = -8;
    public int timeoutSocial = -2;

    public int SocialChangeForOutcome(bool successful)
    {
        int change = successful ? successSocial : failureSocial;
        return isJunkPrompt ? -Mathf.Max(1, Mathf.Abs(change)) : change;
    }
}
