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
    [SerializeField] public RoomPathfinder navigation;
    [Min(0f)] [SerializeField] public float intervalBetweenCustomers = 1.5f;
    [Min(1)] [SerializeField] public int maxConcurrentCustomers = 1;
    [SerializeField] public GameManager game;

    private readonly List<CustomerController> active = new List<CustomerController>();
    private PromptData[] scheduled = new PromptData[0];
    private int nextIndex;
    private float patienceMultiplier = 1f;
    private bool dayStarted;

    public int ActiveCount => active.Count;
    public int ScheduledCount => scheduled.Length;
    public int ResolvedCount => nextIndex - active.Count;
    public int CurrentCustomerNumber => scheduled.Length == 0 ? 0 :
        Mathf.Min(Mathf.Max(1, nextIndex), scheduled.Length);
    public IReadOnlyList<CustomerController> ActiveCustomers => active;
    public CustomerController FirstWaitingCustomer
    {
        get
        {
            foreach (var customer in active)
                if (customer != null && customer.Status == CustomerStatus.Waiting) return customer;
            return null;
        }
    }
    public bool IsDayComplete => dayStarted && nextIndex >= scheduled.Length && active.Count == 0;

    private void Awake()
    {
        if (game == null) game = FindFirstObjectByType<GameManager>();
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
        patienceMultiplier = Mathf.Max(0.1f, multiplier);
        nextIndex = 0;
        dayStarted = true;
        StartCoroutine(SpawnRoutine());
    }

    private IEnumerator SpawnRoutine()
    {
        // A day with no configured prompts finishes immediately (with a warning).
        if (scheduled.Length == 0) Debug.LogWarning("No prompts assigned to the current day.");
        while (nextIndex < scheduled.Length)
        {
            while (active.Count >= maxConcurrentCustomers) yield return null;
            if (intervalBetweenCustomers > 0f) yield return new WaitForSeconds(intervalBetweenCustomers);
            if (!dayStarted) yield break;
            int promptIndex = nextIndex++;
            PromptData prompt = scheduled[promptIndex];
            if (prompt == null) { Debug.LogWarning("Null PromptData in DaySchedule."); continue; }
            Vector3 spawn = spawnPoint != null ? spawnPoint.position : transform.position;
            Vector3 waiting = waitingPoint != null ? waitingPoint.position : spawn;
            if (workstationSeats != null && workstationSeats.Length > 0)
            {
                Transform seat = workstationSeats[promptIndex % workstationSeats.Length];
                if (seat != null) waiting = seat.position;
            }
            CustomerController customer = Instantiate(customerPrefab, spawn, Quaternion.identity);
            customer.name = prompt.customerName;
            customer.Initialize(prompt, this, patienceMultiplier, waiting);
            active.Add(customer);
            customer.gameObject.SetActive(true);
            game?.ShowStatus("NEW CUSTOMER · " + prompt.customerName);
        }
        // Give the next Update a chance to process a customer completion.
        yield return null;
        if (IsDayComplete) game?.CheckShiftComplete();
    }

    public void NotifyCustomerFinished(CustomerController customer, CustomerOutcome outcome)
    {
        if (!dayStarted || !active.Remove(customer)) return;
        game?.RegisterCustomerOutcome(outcome);
        if (IsDayComplete) game?.CheckShiftComplete();
    }

    public void StopAndClear()
    {
        dayStarted = false;
        StopAllCoroutines();
        foreach (CustomerController customer in active)
            if (customer != null) { customer.gameObject.SetActive(false); Destroy(customer.gameObject); }
        active.Clear();
        scheduled = new PromptData[0];
        nextIndex = 0;
    }
}
