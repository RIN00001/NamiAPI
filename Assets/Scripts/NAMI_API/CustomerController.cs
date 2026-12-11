using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum CustomerStatus { Arriving, Waiting, BeingServed, Leaving }
public enum CustomerOutcome { Completed, Rejected, TimedOut }

/// <summary>One customer. Patience continues while their prompt is being processed.</summary>
public class CustomerController : MonoBehaviour
{
    [SerializeField] public float walkingSpeed = 2f;
    [SerializeField] public float despawnDelay = 0.15f;

    public PromptData Prompt { get; private set; }
    public int QueueNumber { get; private set; }
    public int WorkstationIndex { get; private set; } = -1;
    public CustomerStatus Status { get; private set; }
    public float PatienceRemaining { get; private set; }
    public float PatienceTotal { get; private set; }
    public Vector2 MovementDirection { get; private set; }
    public bool CanInteract => Status == CustomerStatus.BeingServed ||
        (Status == CustomerStatus.Waiting && WorkstationIndex >= 0);
    public bool IsAtEntrance => WorkstationIndex < 0 && Status == CustomerStatus.Waiting;
    public Sprite Portrait => characterAnimation != null
        ? characterAnimation.Portrait
        : NamiWorld.CustomerPortraitFor(Prompt != null ? Prompt.customerName : "");

    private CustomerSpawner spawner;
    private Vector3 waitingPosition;
    private Vector3[] arrivalPath;
    private int arrivalPathIndex;
    private RoomPathfinder navigation;
    private PromptManager prompts;
    private ResourceManager resources;
    private UIManager ui;
    private NamiCharacterAnimation characterAnimation;
    private GameObject deliveryIndicator;
    private bool workstationDragActive;
    private Vector3 workstationDragStart;

    public void Initialize(PromptData data, CustomerSpawner owner, float patienceMultiplier, Vector3 waitAt,
        int queueNumber = 1)
    {
        Prompt = data;
        QueueNumber = Mathf.Max(1, queueNumber);
        WorkstationIndex = -1;
        spawner = owner;
        waitingPosition = waitAt;
        navigation = owner != null ? owner.navigation : null;
        PatienceRemaining = Mathf.Max(1f, data.patienceSeconds * patienceMultiplier);
        PatienceTotal = PatienceRemaining;
        Status = (transform.position - waitingPosition).sqrMagnitude <= 0.01f
            ? CustomerStatus.Waiting : CustomerStatus.Arriving;
        if (Status == CustomerStatus.Arriving) RebuildArrivalPath();
        prompts = FindFirstObjectByType<PromptManager>();
        resources = FindFirstObjectByType<ResourceManager>();
        ui = FindFirstObjectByType<UIManager>();
        characterAnimation = GetComponent<NamiCharacterAnimation>();
        characterAnimation?.SetCustomerIdentity(data.customerName);
    }

    private void Update()
    {
        if (Prompt == null || Status == CustomerStatus.Leaving || workstationDragActive) return;
        if (GameManager.Instance == null || !GameManager.Instance.IsGameplayActive) return;
        MovementDirection = Vector2.zero;
        if (Status == CustomerStatus.Arriving)
        {
            if (navigation != null && arrivalPath == null) return;
            Vector3 target = arrivalPath != null && arrivalPathIndex < arrivalPath.Length
                ? arrivalPath[arrivalPathIndex] : waitingPosition;
            MovementDirection = (target - transform.position).normalized;
            transform.position = Vector3.MoveTowards(transform.position, target, walkingSpeed * Time.deltaTime);
            if ((transform.position - target).sqrMagnitude <= 0.001f)
            {
                if (arrivalPath != null && arrivalPathIndex < arrivalPath.Length - 1)
                    arrivalPathIndex++;
                else
                {
                    Status = CustomerStatus.Waiting;
                    MovementDirection = Vector2.zero;
                }
            }
            return;
        }
        // Patience starts only after the customer reaches an assigned workstation, then
        // continues while their prompt is being processed.
        if (WorkstationIndex < 0 ||
            (Status != CustomerStatus.Waiting && Status != CustomerStatus.BeingServed)) return;
        PatienceRemaining -= Time.deltaTime;
        if (PatienceRemaining <= 0f) Timeout();
    }

    public void MarkAccepted()
    {
        if (Status == CustomerStatus.Waiting && WorkstationIndex >= 0)
            Status = CustomerStatus.BeingServed;
    }

    public bool BeginWorkstationDrag()
    {
        if (!IsAtEntrance || workstationDragActive || spawner == null) return false;
        workstationDragActive = true;
        workstationDragStart = transform.position;
        return true;
    }

    public void MoveDuringWorkstationDrag(Vector3 position)
    {
        if (!workstationDragActive) return;
        position.z = transform.position.z;
        transform.position = position;
        MovementDirection = Vector2.zero;
    }

    public bool TrySetWorkstation(int index, Transform seat)
    {
        if (seat == null || navigation == null || !workstationDragActive) return false;
        Vector3[] waypoints = RoomPathfinder.WorkstationRoute(seat.position);
        Vector3[] newPath = navigation.FindPathThrough(transform.position, seat.position, .2f, transform, waypoints);
        if (newPath == null)
        {
            transform.position = workstationDragStart;
            newPath = navigation.FindPathThrough(transform.position, seat.position, .2f, transform, waypoints);
        }
        if (newPath == null) return false;
        WorkstationIndex = index;
        waitingPosition = seat.position;
        arrivalPath = newPath;
        arrivalPathIndex = 0;
        Status = CustomerStatus.Arriving;
        workstationDragActive = false;
        return true;
    }

    public void CancelWorkstationDrag()
    {
        if (!workstationDragActive) return;
        transform.position = workstationDragStart;
        workstationDragActive = false;
        RebuildArrivalPath();
    }

    private void RebuildArrivalPath()
    {
        if (navigation == null)
        {
            arrivalPath = null;
            arrivalPathIndex = 0;
            return;
        }
        arrivalPath = navigation.FindPath(transform.position, waitingPosition, .2f, transform);
        arrivalPathIndex = 0;
        if (arrivalPath == null)
            Debug.LogError("Customer could not find a clear route from the entrance to its workstation seat.");
    }

    public void SetDeliveryIndicator(bool visible)
    {
        if (visible)
        {
            if (deliveryIndicator != null) return;
            var indicator = new GameObject("DELIVER! indicator", typeof(RectTransform), typeof(Canvas), typeof(Image));
            indicator.transform.SetParent(transform, false);
            indicator.transform.localPosition = Vector3.up * 1.1f;
            indicator.transform.localScale = Vector3.one * .01f;
            var rect = indicator.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(150f, 32f);
            var canvas = indicator.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 100;
            var background = indicator.GetComponent<Image>();
            background.color = new Color(.95f, .78f, .12f, .96f);
            background.preserveAspect = true;
            background.raycastTarget = false;
            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(indicator.transform, false);
            var labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            var label = labelObject.GetComponent<TextMeshProUGUI>();
            label.font = NamiWorld.PixelTMPFont;
            label.text = ui != null && ui.UseIndonesian ? "ANTARKAN!" : "DELIVER!";
            label.fontSize = 18;
            label.fontStyle = FontStyles.Bold;
            label.characterSpacing = 5f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(.12f, .1f, .08f);
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            deliveryIndicator = indicator;
            return;
        }

        if (deliveryIndicator != null) Destroy(deliveryIndicator);
        deliveryIndicator = null;
    }

    public void FinishCompleted(bool satisfied, int waterCost = 8, int happinessChange = 8,
        int socialChange = 3, bool isJunkPrompt = false)
    {
        if (Status == CustomerStatus.Leaving) return;
        Status = CustomerStatus.Leaving;
        ui?.ShowReaction(satisfied ? "Customer satisfied!" : "Customer disappointed with the result.",
            Portrait, waterCost, happinessChange, socialChange, isJunkPrompt, Prompt);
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
        ui?.ShowMessage("Customer waited too long · Happiness " + Prompt.timeoutHappiness);
        spawner?.NotifyCustomerFinished(this, CustomerOutcome.TimedOut);
        Destroy(gameObject, despawnDelay);
    }
}
