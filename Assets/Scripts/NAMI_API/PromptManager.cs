using System;
using UnityEngine;

public enum PromptState { None, Offered, CarryingPrompt, Processing, ReadyAtMachine, CarryingResult }

/// <summary>One active job at a time: READ -> ACCEPT -> PROCESS -> COLLECT -> DELIVER.</summary>
public class PromptManager : MonoBehaviour
{
    [SerializeField] public ResourceManager resources;
    [SerializeField] public GameManager game;
    [SerializeField] public UIManager ui;
    [Header("Optional dispatch location; leave empty to allow delivery near customer")]
    [SerializeField] public Transform dispatchPoint;
    [SerializeField] public Transform player;
    [Min(0.1f)] [SerializeField] public float deliveryRadius = 1.5f;

    public PromptState State { get; private set; } = PromptState.None;
    public PromptData CurrentPrompt { get; private set; }
    public CustomerController CurrentCustomer { get; private set; }
    public MachineController CurrentMachine { get; private set; }
    public event Action<PromptState> StateChanged;

    private void Awake()
    {
        if (resources == null) resources = FindFirstObjectByType<ResourceManager>();
        if (game == null) game = FindFirstObjectByType<GameManager>();
        if (ui == null) ui = FindFirstObjectByType<UIManager>();
    }

    public bool TryOffer(CustomerController customer)
    {
        if (game == null || !game.IsGameplayActive || customer == null || !customer.CanInteract)
            return false;
        if (State != PromptState.None)
        {
            ui?.ShowMessage("Finish your current job first.");
            return false;
        }
        if (customer.Status != CustomerStatus.Waiting) return false;
        CurrentCustomer = customer;
        CurrentPrompt = customer.Prompt;
        if (dispatchPoint != null) dispatchPoint.position = customer.transform.position;
        SetState(PromptState.Offered);
        ui?.ShowPromptDetail(CurrentPrompt);
        return true;
    }

    public bool AcceptPrompt()
    {
        if (game == null || !game.IsGameplayActive) return false;
        if (State != PromptState.Offered || CurrentCustomer == null) return false;
        CurrentCustomer.MarkAccepted();
        SetState(PromptState.CarryingPrompt);
        ui?.HidePromptDetail();
        game?.RegisterPromptAccepted();
        ui?.ShowMessage("HANDS FULL. Tap SPRING -8 or TIDAL -14.");
        return true;
    }

    public bool RejectPrompt()
    {
        if (game == null || !game.IsGameplayActive) return false;
        if (State != PromptState.Offered) return false;
        CustomerController customer = CurrentCustomer;
        PromptData prompt = CurrentPrompt;
        ResetJob();
        if (prompt != null && resources != null)
        {
            resources.ChangeHappiness(prompt.rejectHappiness);
            resources.ChangeSocial(prompt.rejectSocial);
        }
        if (customer != null) customer.FinishRejected();
        return true;
    }

    public bool TryStartProcessing(MachineController machine)
    {
        if (game == null || !game.IsGameplayActive) return false;
        if (State != PromptState.CarryingPrompt)
        {
            ui?.ShowMessage("You must be holding a prompt to process it.");
            return false;
        }
        if (machine == null || !machine.TryBegin(this)) return false;
        ui?.HideMachineSelection();
        ui?.ShowMessage("Water deducted -" + machine.WaterCost + " · Processing with " + machine.Type + "...");
        return true;
    }

    // Called only by the machine when it starts successfully.
    public void NotifyProcessingStarted(MachineController machine)
    {
        if (State != PromptState.CarryingPrompt) return;
        CurrentMachine = machine;
        SetState(PromptState.Processing);
    }

    public void NotifyMachineReady(MachineController machine)
    {
        if (State != PromptState.Processing || machine != CurrentMachine)
        {
            if (machine != null) machine.ResetMachine();
            return;
        }
        SetState(PromptState.ReadyAtMachine);
        ui?.ShowMessage(machine.Type.ToString().ToUpperInvariant() + " READY! Tap the machine to collect.");
    }

    public bool TryCollectResult(MachineController machine)
    {
        if (game == null || !game.IsGameplayActive) return false;
        if (State != PromptState.ReadyAtMachine || machine == null || machine != CurrentMachine)
        {
            ui?.ShowMessage("No finished result at this machine.");
            return false;
        }
        machine.ClearResult();
        // Keep CurrentMachine reference to read quality during delivery.
        SetState(PromptState.CarryingResult);
        CurrentCustomer?.SetDeliveryIndicator(true);
        ui?.ShowMessage("RESULT IN HANDS. Tap the seated customer to deliver.");
        return true;
    }

    public bool TryDeliver(CustomerController customer = null)
    {
        if (game == null || !game.IsGameplayActive) return false;
        if (State != PromptState.CarryingResult || CurrentCustomer == null || CurrentPrompt == null)
        {
            ui?.ShowMessage("Collect a finished result first.");
            return false;
        }
        if (customer != null && customer != CurrentCustomer) return false;
        if (dispatchPoint != null && (player == null || Vector2.Distance(player.position, dispatchPoint.position) > deliveryRadius))
        {
            ui?.ShowMessage("Move closer to the customer to deliver.");
            return false;
        }

        bool satisfied = CurrentMachine != null && CurrentMachine.OutputQuality >= CurrentPrompt.requiredQuality;
        int waterCost = CurrentMachine != null ? CurrentMachine.WaterCost : 8;
        PromptData prompt = CurrentPrompt;
        CustomerController recipient = CurrentCustomer;
        int happinessChange = satisfied ? prompt.successHappiness : prompt.failureHappiness;
        int socialChange = prompt.SocialChangeForOutcome(satisfied);
        ResetJob();
        if (resources != null)
        {
            resources.ChangeHappiness(happinessChange);
            resources.ChangeSocial(socialChange);
        }
        recipient.FinishCompleted(satisfied, waterCost, happinessChange, socialChange, prompt.isJunkPrompt);
        return true;
    }

    /// <summary>Discard an unfinished prompt or already collected result.</summary>
    public bool DiscardJob()
    {
        if (game == null || !game.IsGameplayActive) return false;
        if (State != PromptState.CarryingPrompt && State != PromptState.CarryingResult) return false;
        PromptData prompt = CurrentPrompt;
        CustomerController customer = CurrentCustomer;
        ResetJob();
        if (resources != null && prompt != null)
        {
            resources.ChangeHappiness(prompt.rejectHappiness);
            resources.ChangeSocial(prompt.rejectSocial);
        }
        if (customer != null) customer.FinishRejected();
        return true;
    }

    public void HandleCustomerTimedOut(CustomerController customer)
    {
        if (customer == null || customer != CurrentCustomer) return;
        ResetJob(); // Machine work is aborted, but spent water is NOT refunded.
        if (player != null) player.GetComponent<PlayerMovement>()?.CancelAutoWalk();
    }

    public void ResetJob()
    {
        if (CurrentMachine != null) CurrentMachine.ResetMachine();
        if (CurrentCustomer != null) CurrentCustomer.SetDeliveryIndicator(false);
        CurrentPrompt = null;
        CurrentCustomer = null;
        CurrentMachine = null;
        SetState(PromptState.None);
        ui?.HidePromptDetail();
        ui?.HideMachineSelection();
    }

    private void SetState(PromptState newState)
    {
        State = newState;
        StateChanged?.Invoke(State);
        ui?.Refresh();
    }
}
