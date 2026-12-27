using System;
using System.Collections.Generic;
using UnityEngine;

public enum PromptState { None, Offered, CarryingPrompt, Processing, ReadyAtMachine, CarryingResult }
public enum JobStage { InHand, Processing, Ready, ResultInHand }

/// <summary>One accepted request on its way through a machine and back to its customer.</summary>
public class PromptJob
{
    public CustomerController Customer;
    public PromptData Prompt;
    public PromptStyle Style;
    public MachineController PreferredMachine;
    public MachineController Machine;
    public JobStage Stage;
    public int WaterSpent;
    public float AcceptedAt;
    public bool IsHeld => Stage == JobStage.InHand || Stage == JobStage.ResultInHand;
}

/// <summary>Per-shift record of how efficiently the player prompted.</summary>
[Serializable]
public struct PromptEfficiencyStats
{
    public int clearSent, ramblingSent, vagueSent, redos, junkDeclined, junkProcessed, waterWasted, waterSaved;
    public int TotalSent => clearSent + ramblingSent + vagueSent;
}

/// <summary>
/// Any number of requests can be in progress at once. Nami has two hands: each holds a prompt card
/// on its way to a machine or a finished result on its way back. Both machines can run at the same
/// time, and every customer's patience keeps ticking until their result is delivered.
/// </summary>
public class PromptManager : MonoBehaviour
{
    public const int HandCapacity = 2;
    /// <summary>Customer patience drains at this rate while a request card is open for reading.</summary>
    public const float ReadingPatienceRate = .35f;

    [SerializeField] public ResourceManager resources;
    [SerializeField] public GameManager game;
    [SerializeField] public UIManager ui;
    [Header("Optional dispatch location; leave empty to allow delivery near customer")]
    [SerializeField] public Transform dispatchPoint;
    [SerializeField] public Transform player;
    [Min(0.1f)] [SerializeField] public float deliveryRadius = 1.5f;

    readonly List<PromptJob> jobs = new List<PromptJob>();
    PromptEfficiencyStats shiftStats;

    public IReadOnlyList<PromptJob> Jobs => jobs;
    public CustomerController OfferedCustomer { get; private set; }
    public PromptEfficiencyStats ShiftStats => shiftStats;
    public event Action<PromptState> StateChanged;

    public int HeldCount
    {
        get { int count = 0; foreach (PromptJob job in jobs) if (job.IsHeld) count++; return count; }
    }
    public bool HandsFull => HeldCount >= HandCapacity;
    public bool IsHoldingResult => jobs.Exists(j => j.Stage == JobStage.ResultInHand);
    public float PatienceRate => OfferedCustomer != null ? ReadingPatienceRate : 1f;

    public IEnumerable<PromptJob> HeldJobs
    {
        get { foreach (PromptJob job in jobs) if (job.IsHeld) yield return job; }
    }

    /// <summary>Summary state of the most advanced job (kept for the tutorial and status text).</summary>
    public PromptState State
    {
        get
        {
            if (OfferedCustomer != null) return PromptState.Offered;
            if (jobs.Exists(j => j.Stage == JobStage.ResultInHand)) return PromptState.CarryingResult;
            if (jobs.Exists(j => j.Stage == JobStage.Ready)) return PromptState.ReadyAtMachine;
            if (jobs.Exists(j => j.Stage == JobStage.Processing)) return PromptState.Processing;
            if (jobs.Exists(j => j.Stage == JobStage.InHand)) return PromptState.CarryingPrompt;
            return PromptState.None;
        }
    }

    PromptJob FocusJob
    {
        get
        {
            PromptJob best = null;
            foreach (PromptJob job in jobs)
                if (best == null || Rank(job.Stage) > Rank(best.Stage)) best = job;
            return best;
        }
    }
    static int Rank(JobStage stage) => stage == JobStage.ResultInHand ? 4 : stage == JobStage.Ready ? 3 : stage == JobStage.Processing ? 2 : 1;

    public PromptData CurrentPrompt => OfferedCustomer != null ? OfferedCustomer.Prompt : FocusJob?.Prompt;
    public CustomerController CurrentCustomer => OfferedCustomer != null ? OfferedCustomer : FocusJob?.Customer;
    public MachineController CurrentMachine => FocusJob?.Machine;

    private void Awake()
    {
        if (resources == null) resources = FindAnyObjectByType<ResourceManager>();
        if (game == null) game = FindAnyObjectByType<GameManager>();
        if (ui == null) ui = FindAnyObjectByType<UIManager>();
    }

    public PromptJob JobFor(CustomerController customer)
    {
        if (customer == null) return null;
        foreach (PromptJob job in jobs) if (job.Customer == customer) return job;
        return null;
    }

    public PromptJob JobAt(MachineController machine)
    {
        if (machine == null) return null;
        foreach (PromptJob job in jobs)
            if (job.Machine == machine && (job.Stage == JobStage.Processing || job.Stage == JobStage.Ready)) return job;
        return null;
    }

    /// <summary>Opens a seated customer's request card. Reading is allowed at any time, even with full hands.</summary>
    public bool TryOffer(CustomerController customer)
    {
        if (game == null || !game.IsGameplayActive || customer == null || !customer.CanInteract) return false;
        if (JobFor(customer) != null || customer.Status != CustomerStatus.Waiting) return false;
        if (OfferedCustomer == customer) return false;
        OfferedCustomer = customer;
        if (dispatchPoint != null && game.spawner != null) dispatchPoint.position = game.spawner.ApproachPointFor(customer);
        Notify();
        ui?.ShowPromptDetail(customer.Prompt);
        return true;
    }

    /// <summary>Closes the request card without deciding ("Later").</summary>
    public void CloseOffer()
    {
        if (OfferedCustomer == null) return;
        OfferedCustomer = null;
        Notify();
    }

    public bool AcceptPrompt() => AcceptPrompt(PromptStyle.Clear, null) != null;

    /// <summary>Takes the request card into a free hand with the chosen prompt draft.</summary>
    public PromptJob AcceptPrompt(PromptStyle style, MachineController preferredMachine)
    {
        if (game == null || !game.IsGameplayActive) return null;
        CustomerController customer = OfferedCustomer;
        if (customer == null || customer.IsLeaving || JobFor(customer) != null) return null;
        if (HandsFull)
        {
            ui?.ShowMessage("Hands full! Load a machine or deliver a result first.");
            return null;
        }
        customer.MarkAccepted();
        var job = new PromptJob
        {
            Customer = customer, Prompt = customer.Prompt, Style = style, PreferredMachine = preferredMachine,
            Stage = JobStage.InHand, AcceptedAt = Time.time
        };
        jobs.Add(job);
        OfferedCustomer = null;
        CountStyle(style);
        game?.RegisterPromptAccepted();
        game?.Sound?.Play(NamiCue.Accept);
        ui?.HidePromptDetail();
        Notify();
        return job;
    }

    public bool RejectPrompt()
    {
        if (game == null || !game.IsGameplayActive) return false;
        CustomerController customer = OfferedCustomer;
        if (customer == null) return false;
        PromptData prompt = customer.Prompt;
        OfferedCustomer = null;
        ui?.HidePromptDetail();
        if (prompt != null && resources != null)
        {
            resources.ChangeHappiness(prompt.rejectHappiness);
            resources.ChangeSocial(prompt.rejectSocial);
        }
        if (prompt != null && prompt.isJunkPrompt) shiftStats.junkDeclined++;
        ui?.ShowLesson(PromptCraft.DeclineLesson(prompt, ui != null && ui.UseIndonesian), prompt != null && prompt.isJunkPrompt);
        Notify();
        customer.FinishRejected();
        return true;
    }

    /// <summary>What would happen if Nami used this machine now (used to avoid pointless walks).</summary>
    public bool CanUseMachine(MachineController machine, out string reason)
    {
        reason = null;
        if (machine == null) return false;
        if (machine.State == MachineState.Ready)
        {
            if (HandsFull) { reason = "Hands full! Load a machine or deliver a result first."; return false; }
            return true;
        }
        if (machine.State == MachineState.Processing)
        {
            reason = machine.Type.ToString().ToUpperInvariant() + " is busy · " + Mathf.CeilToInt(machine.SecondsRemaining) + "s left";
            return false;
        }
        if (PickCardFor(machine) == null) { reason = "You must be holding a prompt to process it."; return false; }
        return true;
    }

    PromptJob PickCardFor(MachineController machine)
    {
        PromptJob preferred = null, any = null;
        foreach (PromptJob job in jobs)
        {
            if (job.Stage != JobStage.InHand) continue;
            if (job.PreferredMachine == machine && (preferred == null || Urgency(job) < Urgency(preferred))) preferred = job;
            if (any == null || Urgency(job) < Urgency(any)) any = job;
        }
        return preferred ?? any;
    }

    static float Urgency(PromptJob job) => job.Customer != null ? job.Customer.PatienceRemaining : float.MaxValue;

    public bool TryStartProcessing(MachineController machine)
    {
        if (game == null || !game.IsGameplayActive) return false;
        PromptJob job = PickCardFor(machine);
        if (job == null)
        {
            ui?.ShowMessage("You must be holding a prompt to process it.");
            return false;
        }
        if (machine == null || !machine.TryBegin(this, job)) return false;
        ui?.ShowMessage("Water deducted -" + job.WaterSpent + " · Processing with " + machine.Type + "...");
        return true;
    }

    // Called only by the machine when it starts successfully.
    public void NotifyProcessingStarted(MachineController machine, PromptJob job, int waterSpent)
    {
        if (job == null || !jobs.Contains(job)) return;
        job.Machine = machine;
        job.Stage = JobStage.Processing;
        job.WaterSpent += waterSpent;
        game?.Sound?.Play(machine.Type == MachineType.Spring ? NamiCue.StartSpring : NamiCue.StartTidal);
        Notify();
    }

    public void NotifyProcessingStarted(MachineController machine) { }

    public void NotifyMachineReady(MachineController machine)
    {
        PromptJob job = JobAt(machine);
        if (job == null || job.Stage != JobStage.Processing)
        {
            if (machine != null) machine.ResetMachine();
            return;
        }
        job.Stage = JobStage.Ready;
        game?.Sound?.Play(machine.Type == MachineType.Spring ? NamiCue.SpringReady : NamiCue.TidalReady);
        ui?.ShowMessage(machine.Type.ToString().ToUpperInvariant() + " READY! Tap the machine to collect.");
        Notify();
    }

    public bool TryCollectResult(MachineController machine)
    {
        if (game == null || !game.IsGameplayActive) return false;
        PromptJob job = JobAt(machine);
        if (job == null || job.Stage != JobStage.Ready)
        {
            ui?.ShowMessage("No finished result at this machine.");
            return false;
        }
        if (HandsFull)
        {
            ui?.ShowMessage("Hands full! Load a machine or deliver a result first.");
            return false;
        }
        machine.ClearResult();
        job.Stage = JobStage.ResultInHand;
        game?.Sound?.Play(NamiCue.Collect);
        job.Customer?.SetDeliveryIndicator(true);
        ui?.ShowMessage("RESULT IN HANDS. Tap the seated customer to deliver.");
        Notify();
        return true;
    }

    public bool TryDeliver(CustomerController customer = null)
    {
        if (game == null || !game.IsGameplayActive) return false;
        PromptJob job = null;
        foreach (PromptJob candidate in jobs)
            if (candidate.Stage == JobStage.ResultInHand && (customer == null || candidate.Customer == customer)) { job = candidate; break; }
        if (job == null || job.Customer == null || job.Prompt == null)
        {
            ui?.ShowMessage("Collect a finished result first.");
            return false;
        }
        if (player != null && Vector2.Distance(player.position, DeliveryPoint(job.Customer)) > deliveryRadius)
        {
            ui?.ShowMessage("Move closer to the customer to deliver.");
            return false;
        }

        PromptData prompt = job.Prompt;
        CustomerController recipient = job.Customer;
        int quality = (job.Machine != null ? job.Machine.OutputQuality : 0) + PromptCraft.QualityModifier(job.Style);
        bool satisfied = quality >= PromptCraft.RequiredQuality(prompt);
        MachineType machineType = job.Machine != null ? job.Machine.Type : MachineType.Spring;
        int springCost = MachineCost(MachineType.Spring), tidalCost = MachineCost(MachineType.Tidal);
        bool indonesian = ui != null && ui.UseIndonesian;
        jobs.Remove(job);
        recipient.SetDeliveryIndicator(false);

        if (!satisfied && recipient.Attempts + 1 < PromptCraft.MaxAttempts)
        {
            // The result missed: the customer asks for a redo. The water is already gone.
            shiftStats.redos++;
            shiftStats.waterWasted += job.WaterSpent;
            resources?.ChangeHappiness(-3);
            recipient.RequestRetry();
            game.Sound?.Play(NamiCue.Retry);
            ui?.ShowLesson(PromptCraft.Lesson(prompt, job.Style, machineType, false, job.WaterSpent, springCost, tidalCost, indonesian, false), false);
            ui?.ShowMessage(indonesian ? "Hasil meleset! Pelanggan minta diulang." : "Result missed! The customer asks for a redo.");
            Notify();
            return true;
        }

        int happinessChange = satisfied ? prompt.successHappiness : prompt.failureHappiness;
        int socialChange = prompt.SocialChangeForOutcome(satisfied);
        if (prompt.isJunkPrompt)
        {
            shiftStats.junkProcessed++;
            shiftStats.waterWasted += job.WaterSpent;
        }
        else if (satisfied)
        {
            int optimal = PromptCraft.OptimalWater(prompt, springCost, tidalCost);
            shiftStats.waterWasted += Mathf.Max(0, job.WaterSpent - optimal);
            // Water a vague prompt on the big model (plus its likely redo) would have cost.
            int careless = tidalCost * 2;
            shiftStats.waterSaved += Mathf.Max(0, careless - job.WaterSpent);
        }
        else shiftStats.waterWasted += job.WaterSpent;

        if (resources != null)
        {
            resources.ChangeHappiness(happinessChange);
            resources.ChangeSocial(socialChange);
        }
        string lesson = PromptCraft.Lesson(prompt, job.Style, machineType, satisfied, job.WaterSpent, springCost, tidalCost,
            indonesian, recipient.Attempts > 0);
        Notify();
        game.Sound?.Play(!satisfied ? NamiCue.Retry : prompt.isJunkPrompt ? NamiCue.Decline : NamiCue.Delivered);
        recipient.FinishCompleted(satisfied, job.WaterSpent, happinessChange, socialChange, prompt.isJunkPrompt, lesson);
        return true;
    }

    public Vector3 DeliveryPoint(CustomerController customer) =>
        game != null && game.spawner != null ? game.spawner.ApproachPointFor(customer) : customer.transform.position;

    int MachineCost(MachineType type)
    {
        foreach (MachineController machine in FindObjectsByType<MachineController>())
            if (machine.Type == type) return machine.WaterCost;
        return type == MachineType.Spring ? 8 : 14;
    }

    /// <summary>Throws away a held card or result. The customer leaves unhappy.</summary>
    public bool DiscardHeld(PromptJob job)
    {
        if (game == null || !game.IsGameplayActive || job == null || !job.IsHeld || !jobs.Contains(job)) return false;
        jobs.Remove(job);
        PromptData prompt = job.Prompt;
        CustomerController customer = job.Customer;
        if (resources != null && prompt != null)
        {
            resources.ChangeHappiness(prompt.rejectHappiness);
            resources.ChangeSocial(prompt.rejectSocial);
        }
        if (job.Stage == JobStage.ResultInHand) shiftStats.waterWasted += job.WaterSpent;
        if (customer != null) { customer.SetDeliveryIndicator(false); customer.FinishRejected(); }
        Notify();
        return true;
    }

    /// <summary>Discard the most recently picked-up item (tapping the room's discard bin).</summary>
    public bool DiscardJob()
    {
        PromptJob latest = null;
        foreach (PromptJob job in jobs)
            if (job.IsHeld && (latest == null || job.AcceptedAt >= latest.AcceptedAt)) latest = job;
        return DiscardHeld(latest);
    }

    public void HandleCustomerTimedOut(CustomerController customer)
    {
        if (customer == null) return;
        if (OfferedCustomer == customer) { OfferedCustomer = null; ui?.HidePromptDetail(); }
        PromptJob job = JobFor(customer);
        if (job == null) { Notify(); return; }
        // Machine work is aborted, but spent water is NOT refunded.
        if (job.Machine != null && JobAt(job.Machine) == job) job.Machine.ResetMachine();
        shiftStats.waterWasted += job.WaterSpent;
        customer.SetDeliveryIndicator(false);
        jobs.Remove(job);
        Notify();
    }

    /// <summary>Clears every job (new shift, restart, menu).</summary>
    public void ResetJob()
    {
        foreach (PromptJob job in jobs)
        {
            if (job.Machine != null) job.Machine.ResetMachine();
            job.Customer?.SetDeliveryIndicator(false);
        }
        jobs.Clear();
        OfferedCustomer = null;
        Notify();
        ui?.HidePromptDetail();
        ui?.HideMachineSelection();
    }

    public void ResetShiftStats() { shiftStats = new PromptEfficiencyStats(); }

    void CountStyle(PromptStyle style)
    {
        switch (style)
        {
            case PromptStyle.Clear: shiftStats.clearSent++; break;
            case PromptStyle.Rambling: shiftStats.ramblingSent++; break;
            default: shiftStats.vagueSent++; break;
        }
    }

    void Notify()
    {
        StateChanged?.Invoke(State);
        ui?.Refresh();
    }
}
