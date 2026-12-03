using UnityEngine;

public enum EndingType { Drought, BalancedFuture, ThirstyWorld, FrustratedUsers, WastedPotential }

/// <summary>Ending priority is explicit, preventing two endings from firing together.</summary>
public class EndingManager : MonoBehaviour
{
    [Header("Example thresholds; these are design defaults, NOT confirmed prototype rules")]
    [Range(0, 100)] [SerializeField] public int thirstyWaterBelow = 30;
    [Range(0, 100)] [SerializeField] public int frustratedHappinessBelow = 40;
    [Range(0, 100)] [SerializeField] public int balancedSocialAtLeast = 50;
    [Range(0, 100)] [SerializeField] public int balancedHappinessAtLeast = 60;
    [Range(0, 100)] [SerializeField] public int balancedWaterAtLeast = 30;
    [Range(0, 1)] [SerializeField] public float minimumCompletionRate = 0.5f;

    public EndingType Evaluate(ResourceManager resources, int completed, int rejected, int timedOut)
    {
        if (resources.Water <= 0) return EndingType.Drought;
        if (resources.Water < thirstyWaterBelow) return EndingType.ThirstyWorld;
        if (resources.Happiness < frustratedHappinessBelow) return EndingType.FrustratedUsers;

        int total = completed + rejected + timedOut;
        float completionRate = total == 0 ? 0f : (float)completed / total;
        bool balanced = resources.Water >= balancedWaterAtLeast &&
                        resources.Happiness >= balancedHappinessAtLeast &&
                        resources.Social >= balancedSocialAtLeast &&
                        completionRate >= minimumCompletionRate;
        return balanced ? EndingType.BalancedFuture : EndingType.WastedPotential;
    }

    public string GetTitle(EndingType ending)
    {
        switch (ending)
        {
            case EndingType.Drought: return "EARLY ENDING — Drought";
            case EndingType.ThirstyWorld: return "ENDING — Thirsty World";
            case EndingType.FrustratedUsers: return "ENDING — Frustrated Users";
            case EndingType.WastedPotential: return "ENDING — Wasted Potential";
            default: return "ENDING — Balanced Future";
        }
    }

    public string GetDescription(EndingType ending)
    {
        switch (ending)
        {
            case EndingType.Drought: return "The reservoir ran dry before the last shift.";
            case EndingType.ThirstyWorld: return "Progress came at the cost of precious water.";
            case EndingType.FrustratedUsers: return "Your service left too many customers unhappy.";
            case EndingType.WastedPotential: return "Your choices left potential benefits unrealized.";
            default: return "You balanced useful AI services with people and the environment.";
        }
    }
}
