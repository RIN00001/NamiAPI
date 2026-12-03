using UnityEngine;

public enum CustomerStatus { Arriving, Waiting, BeingServed, Leaving }
public enum CustomerOutcome { Completed, Rejected, TimedOut }

/// <summary>One customer. Patience continues while their prompt is being processed.</summary>
public class CustomerController : MonoBehaviour
{
    [SerializeField] public float walkingSpeed = 2f;
    [SerializeField] public float despawnDelay = 0.15f;

    public PromptData Prompt { get; private set; }
    public CustomerStatus Status { get; private set; }
    public float PatienceRemaining { get; private set; }
    public float PatienceTotal { get; private set; }
    public Vector2 MovementDirection { get; private set; }
    public bool CanInteract => Status == CustomerStatus.Waiting || Status == CustomerStatus.BeingServed;

    private CustomerSpawner spawner;
    private Vector3 waitingPosition;
    private PromptManager prompts;
    private ResourceManager resources;
    private UIManager ui;

    public void Initialize(PromptData data, CustomerSpawner owner, float patienceMultiplier, Vector3 waitAt)
    {
        Prompt = data;
        spawner = owner;
        waitingPosition = waitAt;
        PatienceRemaining = Mathf.Max(1f, data.patienceSeconds * patienceMultiplier);
        PatienceTotal = PatienceRemaining;
        Status = (transform.position - waitingPosition).sqrMagnitude <= 0.01f
            ? CustomerStatus.Waiting : CustomerStatus.Arriving;
        prompts = FindFirstObjectByType<PromptManager>();
        resources = FindFirstObjectByType<ResourceManager>();
        ui = FindFirstObjectByType<UIManager>();
    }

    private void Update()
    {
        if (Prompt == null || Status == CustomerStatus.Leaving) return;
        if (GameManager.Instance == null || !GameManager.Instance.IsGameplayActive) return;
        MovementDirection = Vector2.zero;
        if (Status == CustomerStatus.Arriving)
        {
            MovementDirection = (waitingPosition - transform.position).normalized;
            transform.position = Vector3.MoveTowards(transform.position, waitingPosition, walkingSpeed * Time.deltaTime);
            if ((transform.position - waitingPosition).sqrMagnitude <= 0.001f)
                Status = CustomerStatus.Waiting;
            return;
        }
        // Unity timeScale pauses the customer's timer when game is paused.
        PatienceRemaining -= Time.deltaTime;
        if (PatienceRemaining <= 0f) Timeout();
    }

    public void MarkAccepted()
    {
        if (Status == CustomerStatus.Waiting) Status = CustomerStatus.BeingServed;
    }

    public void FinishCompleted(bool satisfied)
    {
        if (Status == CustomerStatus.Leaving) return;
        Status = CustomerStatus.Leaving;
        ui?.ShowReaction(satisfied ? "Customer satisfied!" : "Customer disappointed with the result.");
        spawner?.NotifyCustomerFinished(this, CustomerOutcome.Completed);
        Destroy(gameObject, despawnDelay);
    }

    public void FinishRejected()
    {
        if (Status == CustomerStatus.Leaving) return;
        Status = CustomerStatus.Leaving;
        ui?.ShowMessage("Prompt rejected. Customer leaves.");
        spawner?.NotifyCustomerFinished(this, CustomerOutcome.Rejected);
        Destroy(gameObject, despawnDelay);
    }

    private void Timeout()
    {
        if (Status == CustomerStatus.Leaving) return;
        Status = CustomerStatus.Leaving;
        prompts?.HandleCustomerTimedOut(this);
        resources?.ChangeHappiness(Prompt.timeoutHappiness);
        resources?.ChangeSocial(Prompt.timeoutSocial);
        ui?.ShowMessage("Customer waited too long and left.");
        spawner?.NotifyCustomerFinished(this, CustomerOutcome.TimedOut);
        Destroy(gameObject, despawnDelay);
    }
}
