using System.Collections;
using UnityEngine;

public enum MachineType { Spring, Tidal }
public enum MachineState { Idle, Processing, Ready }

/// <summary>One reusable machine. Water is paid at start, not at delivery.</summary>
public class MachineController : MonoBehaviour
{
    [SerializeField] public MachineType machineType = MachineType.Spring;
    [Min(0)] [SerializeField] public int waterCost = 8;
    [Min(0.1f)] [SerializeField] public float processSeconds = 1.5f;
    [Range(0, 100)] [SerializeField] public int outputQuality = 65;
    [SerializeField] public Animator animator;
    [SerializeField] public ResourceManager resources;
    [SerializeField] public GameManager game;
    [SerializeField] public PromptManager prompts;
    [SerializeField] public UIManager ui;

    public MachineType Type => machineType;
    public MachineState State { get; private set; } = MachineState.Idle;
    public int WaterCost => waterCost;
    public int OutputQuality => outputQuality;
    public float SecondsRemaining { get; private set; }
    public float Progress => State == MachineState.Ready ? 1f : State == MachineState.Processing
        ? 1f - Mathf.Clamp01(SecondsRemaining / Mathf.Max(0.1f, processSeconds)) : 0f;

    private Coroutine processRoutine;
    private PromptManager jobOwner;

    private void Awake()
    {
        if (resources == null) resources = FindFirstObjectByType<ResourceManager>();
        if (game == null) game = FindFirstObjectByType<GameManager>();
        if (prompts == null) prompts = FindFirstObjectByType<PromptManager>();
        if (ui == null) ui = FindFirstObjectByType<UIManager>();
    }

    public void Interact()
    {
        if (State == MachineState.Ready) prompts?.TryCollectResult(this);
        else if (State == MachineState.Idle) prompts?.TryStartProcessing(this);
        else ui?.ShowMessage("Still processing. Wait for READY.");
    }

    public bool TryBegin(PromptManager owner)
    {
        if (State != MachineState.Idle || owner == null || owner.State != PromptState.CarryingPrompt ||
            owner.CurrentCustomer == null || resources == null || game == null || !game.IsGameplayActive)
            return false;
        if (resources.Water < waterCost)
        {
            ui?.ShowMessage("Not enough water! Choose another machine or reject the job.");
            return false;
        }
        if (!resources.TrySpendWater(waterCost)) return false;
        // Spending the last water can immediately trigger the Drought ending.
        if (!game.IsGameplayActive) return false;
        jobOwner = owner;
        State = MachineState.Processing;
        SecondsRemaining = Mathf.Max(0.1f, processSeconds);
        owner.NotifyProcessingStarted(this);
        if (animator != null) animator.SetBool("IsProcessing", true);
        processRoutine = StartCoroutine(Process());
        return true;
    }

    private IEnumerator Process()
    {
        while (SecondsRemaining > 0f)
        {
            yield return null;
            if (game != null && game.IsGameplayActive) SecondsRemaining -= Time.deltaTime;
        }
        SecondsRemaining = 0f;
        processRoutine = null;
        if (State != MachineState.Processing) yield break;
        State = MachineState.Ready;
        if (animator != null) animator.SetBool("IsProcessing", false);
        jobOwner?.NotifyMachineReady(this);
    }

    public void ClearResult() { ResetMachine(); }

    public void ResetMachine()
    {
        if (processRoutine != null) StopCoroutine(processRoutine);
        processRoutine = null;
        jobOwner = null;
        SecondsRemaining = 0f;
        State = MachineState.Idle;
        if (animator != null) animator.SetBool("IsProcessing", false);
    }
}
