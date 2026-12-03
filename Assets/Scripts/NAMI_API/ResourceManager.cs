using System;
using UnityEngine;

[Serializable]
public struct ResourceSnapshot
{
    public int water;
    public int happiness;
    public int social;
    public int waterUsedTotal;
}

/// <summary>Single source of truth for the three resources. All values are 0..100.</summary>
public class ResourceManager : MonoBehaviour
{
    [Header("Initial values (edit in Inspector)")]
    [Range(0, 100)] [SerializeField] public int startingWater = 100;
    [Range(0, 100)] [SerializeField] public int startingHappiness = 80;
    [Range(0, 100)] [SerializeField] public int startingSocial = 60;

    public int Water { get; private set; }
    public int Happiness { get; private set; }
    public int Social { get; private set; }
    public int WaterUsedTotal { get; private set; }

    public event Action<ResourceSnapshot> StatsChanged;

    private void Awake() { ResetResources(); }

    public ResourceSnapshot Snapshot() => new ResourceSnapshot
    {
        water = Water,
        happiness = Happiness,
        social = Social,
        waterUsedTotal = WaterUsedTotal
    };

    public void ResetResources()
    {
        Water = startingWater;
        Happiness = startingHappiness;
        Social = startingSocial;
        WaterUsedTotal = 0;
        Notify();
    }

    public void Restore(ResourceSnapshot saved)
    {
        Water = Mathf.Clamp(saved.water, 0, 100);
        Happiness = Mathf.Clamp(saved.happiness, 0, 100);
        Social = Mathf.Clamp(saved.social, 0, 100);
        WaterUsedTotal = Mathf.Max(0, saved.waterUsedTotal);
        Notify();
    }

    public bool TrySpendWater(int amount)
    {
        if (amount < 0 || Water < amount) return false;
        Water -= amount;
        WaterUsedTotal += amount;
        Notify();
        return true;
    }

    public void ChangeWater(int amount) { Water = Mathf.Clamp(Water + amount, 0, 100); Notify(); }
    public void ChangeHappiness(int amount) { Happiness = Mathf.Clamp(Happiness + amount, 0, 100); Notify(); }
    public void ChangeSocial(int amount) { Social = Mathf.Clamp(Social + amount, 0, 100); Notify(); }

    private void Notify() { StatsChanged?.Invoke(Snapshot()); }
}
