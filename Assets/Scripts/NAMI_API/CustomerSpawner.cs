using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Spawns scheduled customers and reports when the entire shift is complete.</summary>
public class CustomerSpawner : MonoBehaviour
{
    [SerializeField] public CustomerController customerPrefab;
    [SerializeField] public Transform spawnPoint;
    [SerializeField] public Transform waitingPoint;
    [SerializeField] public Transform[] workstationSeats;
    [SerializeField] public Transform[] workstationDropPoints;
    [Tooltip("Where Nami stands to serve the customer seated at each workstation.")]
    [SerializeField] public Transform[] workstationApproachPoints;
    [SerializeField] public LineRenderer[] workstationHighlights;
    [SerializeField] public Vector2[] workstationHighlightCenters;
    [SerializeField] public Vector2[] workstationHighlightSizes;
    [SerializeField] public RoomPathfinder navigation;
    [Min(0f)] [SerializeField] public float intervalBetweenCustomers = 2f;
    [Min(0.5f)] [SerializeField] public float entranceQueueSpacing = 1.4f;
    [Min(1)] [SerializeField] public int maxConcurrentCustomers = 1;
    [SerializeField] public GameManager game;

    private readonly List<CustomerController> active = new List<CustomerController>();
    private readonly List<CustomerController> leaving = new List<CustomerController>();
    private PromptData[] scheduled = new PromptData[0];
    private int nextIndex;
    private float patienceMultiplier = 1f;
    private bool dayStarted;
    private bool showDropHighlights;
    private CustomerController highlightedCustomer;
    private bool[] occupiedWorkstations;

    public int ActiveCount => active.Count;
    public int ScheduledCount => scheduled.Length;
    public int ResolvedCount => nextIndex - active.Count;
    public int CurrentCustomerNumber => scheduled.Length == 0 ? 0 :
        Mathf.Min(Mathf.Max(1, nextIndex), scheduled.Length);
    public int NextPromptIndex => nextIndex;
    public IReadOnlyList<CustomerController> ActiveCustomers => active;
    public CustomerController FirstWaitingCustomer
    {
        get
        {
            foreach (var customer in active)
                if (customer != null && customer.Status == CustomerStatus.Waiting && customer.WorkstationIndex >= 0)
                    return customer;
            return null;
        }
    }
    public CustomerController FirstCustomerAtEntrance
    {
        get
        {
            foreach (var customer in active)
                if (customer != null && customer.IsAtEntrance) return customer;
            return null;
        }
    }
    public CustomerController FirstAssignedCustomer
    {
        get
        {
            foreach (var customer in active)
                if (customer != null && customer.WorkstationIndex >= 0 &&
                    (customer.Status == CustomerStatus.Arriving || customer.Status == CustomerStatus.Waiting))
                    return customer;
            return null;
        }
    }
    public bool IsDayComplete => dayStarted && nextIndex >= scheduled.Length && active.Count == 0;

    private void Awake()
    {
        if (game == null) game = FindAnyObjectByType<GameManager>();
    }

    public void BeginDay(PromptData[] dayPrompts, float multiplier)
    {
        StopAndClear();
        if (customerPrefab == null)
        {
            Debug.LogError("CustomerSpawner: Assign Customer Prefab in Inspector.");
            return;
        }
        scheduled = dayPrompts ?? new PromptData[0];
        patienceMultiplier = Mathf.Max(0.1f, game != null && game.IsTutorialRun
            ? Mathf.Max(multiplier, 10f) : multiplier);
        nextIndex = 0;
        occupiedWorkstations = new bool[workstationSeats != null ? workstationSeats.Length : 0];
        SetDropHighlights(false);
        dayStarted = true;
        StartCoroutine(SpawnRoutine());
    }

    private IEnumerator SpawnRoutine()
    {
        // A day with no configured prompts finishes immediately (with a warning).
        if (scheduled.Length == 0) Debug.LogWarning("No prompts assigned to the current day.");
        while (nextIndex < scheduled.Length)
        {
            while (dayStarted && active.Count >= Mathf.Max(1, maxConcurrentCustomers)) yield return null;
            if (!dayStarted) yield break;
            if (nextIndex > 0 && intervalBetweenCustomers > 0f)
                yield return new WaitForSeconds(intervalBetweenCustomers);
            if (!dayStarted) yield break;

            int promptIndex = nextIndex++;
            PromptData prompt = scheduled[promptIndex];
            if (prompt == null) { Debug.LogWarning("Null PromptData in DaySchedule."); continue; }
            Vector3 entrance = spawnPoint != null ? spawnPoint.position : transform.position;
            int entranceQueueCount = 0;
            foreach (CustomerController queued in active)
                if (queued != null && WaitingForDesk(queued)) entranceQueueCount++;
            Vector3 queueSpot = QueueSpot(entranceQueueCount);
            // Step in through the doorway, then walk to the next free spot in the entrance queue.
            Vector3 spawn = entrance + Vector3.right * .35f;
            CustomerController customer = Instantiate(customerPrefab, spawn, Quaternion.identity);
            customer.name = prompt.customerName;
            customer.Initialize(prompt, this, patienceMultiplier, queueSpot, promptIndex + 1);
            active.Add(customer);
            customer.gameObject.SetActive(true);
            NamiWorld.Instance?.AnnounceNewCustomer();
            game?.Sound?.Play(NamiCue.Arrival);
            game?.ShowStatus("NEW CUSTOMER · " + prompt.customerName);
        }
        // Give the next Update a chance to process a customer completion.
        yield return null;
        if (IsDayComplete) game?.CheckShiftComplete();
    }

    static bool WaitingForDesk(CustomerController customer) =>
        customer.WorkstationIndex < 0 && customer.Status != CustomerStatus.Leaving;

    Vector3 QueueSpot(int index)
    {
        Vector3 entrance = spawnPoint != null ? spawnPoint.position : transform.position;
        return entrance + Vector3.down * (index * entranceQueueSpacing);
    }

    /// <summary>Moves customers still waiting at the door up the queue after someone takes a desk.</summary>
    void CompactEntranceQueue()
    {
        int index = 0;
        foreach (CustomerController customer in active)
        {
            if (customer == null || !WaitingForDesk(customer)) continue;
            customer.SetQueuePosition(QueueSpot(index));
            index++;
        }
    }

    /// <summary>Seats an entrance customer at the closest free desk (tap instead of drag).</summary>
    public bool TryAutoSeat(CustomerController customer)
    {
        if (customer == null || !active.Contains(customer) || !customer.IsAtEntrance || occupiedWorkstations == null) return false;
        int best = -1;
        float bestDistance = float.PositiveInfinity;
        for (int i = 0; i < workstationSeats.Length && i < occupiedWorkstations.Length; i++)
        {
            if (occupiedWorkstations[i] || workstationSeats[i] == null) continue;
            float distance = Vector2.Distance(customer.transform.position, workstationSeats[i].position);
            if (distance < bestDistance) { bestDistance = distance; best = i; }
        }
        if (best < 0) return false;
        if (!customer.BeginWorkstationDrag()) return false;
        if (!customer.TrySetWorkstation(best, workstationSeats[best])) { customer.CancelWorkstationDrag(); return false; }
        occupiedWorkstations[best] = true;
        CompactEntranceQueue();
        SetDropHighlights(showDropHighlights, highlightedCustomer);
        return true;
    }

    public bool IsWorkstationFree(int index) =>
        occupiedWorkstations != null && index >= 0 && index < occupiedWorkstations.Length && !occupiedWorkstations[index];

    public bool HasFreeWorkstation
    {
        get
        {
            if (occupiedWorkstations == null) return false;
            foreach (bool occupied in occupiedWorkstations) if (!occupied) return true;
            return false;
        }
    }

    public Vector3 ApproachPointFor(CustomerController customer)
    {
        int index = customer != null ? customer.WorkstationIndex : -1;
        if (index >= 0 && workstationApproachPoints != null && index < workstationApproachPoints.Length &&
            workstationApproachPoints[index] != null)
            return workstationApproachPoints[index].position;
        return customer != null ? customer.transform.position + Vector3.right * .55f : Vector3.zero;
    }

    public void NotifyCustomerFinished(CustomerController customer, CustomerOutcome outcome)
    {
        if (!dayStarted || !active.Remove(customer)) return;
        leaving.RemoveAll(c => c == null);
        leaving.Add(customer);
        ReleaseWorkstation(customer);
        CompactEntranceQueue();
        SetDropHighlights(showDropHighlights, highlightedCustomer);
        game?.RegisterCustomerOutcome(outcome);
        if (IsDayComplete) game?.CheckShiftComplete();
    }

    public bool TryDropCustomerAt(CustomerController customer, Vector3 worldPosition)
    {
        if (customer == null || !active.Contains(customer) || !customer.IsAtEntrance ||
            workstationDropPoints == null || workstationSeats == null || occupiedWorkstations == null) return false;
        int targetIndex = -1;
        float nearest = .85f * .85f;
        for (int i = 0; i < workstationDropPoints.Length; i++)
        {
            if (i >= occupiedWorkstations.Length || i >= workstationSeats.Length ||
                (occupiedWorkstations[i] && i != customer.WorkstationIndex)) continue;
            Transform dropPoint = workstationDropPoints[i];
            if (dropPoint == null) continue;
            float distance = ((Vector2)dropPoint.position - (Vector2)worldPosition).sqrMagnitude;
            if (distance > nearest) continue;
            nearest = distance;
            targetIndex = i;
        }
        if (targetIndex < 0 || targetIndex >= workstationSeats.Length || workstationSeats[targetIndex] == null) return false;
        int previousIndex = customer.WorkstationIndex;
        customer.MoveDuringWorkstationDrag(workstationDropPoints[targetIndex].position);
        if (!customer.TrySetWorkstation(targetIndex, workstationSeats[targetIndex])) return false;
        if (previousIndex >= 0 && previousIndex < occupiedWorkstations.Length && previousIndex != targetIndex)
            occupiedWorkstations[previousIndex] = false;
        occupiedWorkstations[targetIndex] = true;
        CompactEntranceQueue();
        SetDropHighlights(showDropHighlights, highlightedCustomer);
        return true;
    }

    public void SetDropHighlights(bool visible, CustomerController draggedCustomer = null)
    {
        showDropHighlights = visible;
        highlightedCustomer = visible ? draggedCustomer : null;
        int count = Mathf.Max(workstationHighlightCenters != null ? workstationHighlightCenters.Length : 0,
            workstationHighlights != null ? workstationHighlights.Length : 0);
        for (int i = 0; i < count; i++)
        {
            bool available = visible && occupiedWorkstations != null && i < occupiedWorkstations.Length &&
                (!occupiedWorkstations[i] || (draggedCustomer != null && draggedCustomer.WorkstationIndex == i));
            if (workstationHighlights != null && i < workstationHighlights.Length && workstationHighlights[i] != null)
                workstationHighlights[i].enabled = false;
            game?.ui?.SetWorkstationDropHighlight(i, available);
        }
    }

    private bool HasWorkstations => workstationSeats != null && workstationSeats.Length > 0;

    private int FindAvailableWorkstation()
    {
        if (!HasWorkstations || occupiedWorkstations == null) return -1;
        for (int i = 0; i < workstationSeats.Length; i++)
            if (workstationSeats[i] != null && i < occupiedWorkstations.Length && !occupiedWorkstations[i]) return i;
        return -1;
    }

    private void ReleaseWorkstation(CustomerController customer)
    {
        if (customer == null || occupiedWorkstations == null) return;
        int index = customer.WorkstationIndex;
        if (index >= 0 && index < occupiedWorkstations.Length)
            occupiedWorkstations[index] = false;
    }

    public void StopAndClear()
    {
        dayStarted = false;
        StopAllCoroutines();
        foreach (CustomerController customer in active)
            if (customer != null) { customer.gameObject.SetActive(false); Destroy(customer.gameObject); }
        active.Clear();
        foreach (CustomerController customer in leaving)
            if (customer != null) { customer.gameObject.SetActive(false); Destroy(customer.gameObject); }
        leaving.Clear();
        scheduled = new PromptData[0];
        nextIndex = 0;
        occupiedWorkstations = new bool[workstationSeats != null ? workstationSeats.Length : 0];
        SetDropHighlights(false);
    }
}
