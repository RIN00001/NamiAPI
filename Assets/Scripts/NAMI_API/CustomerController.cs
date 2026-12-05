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
    public CustomerStatus Status { get; private set; }
    public float PatienceRemaining { get; private set; }
    public float PatienceTotal { get; private set; }
    public Vector2 MovementDirection { get; private set; }
    public bool CanInteract => Status == CustomerStatus.Waiting || Status == CustomerStatus.BeingServed;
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

    public void Initialize(PromptData data, CustomerSpawner owner, float patienceMultiplier, Vector3 waitAt)
    {
        Prompt = data;
        spawner = owner;
        waitingPosition = waitAt;
        navigation = owner != null ? owner.navigation : null;
        PatienceRemaining = Mathf.Max(1f, data.patienceSeconds * patienceMultiplier);
        PatienceTotal = PatienceRemaining;
        Status = (transform.position - waitingPosition).sqrMagnitude <= 0.01f
            ? CustomerStatus.Waiting : CustomerStatus.Arriving;
        if (Status == CustomerStatus.Arriving && navigation != null)
        {
            arrivalPath = navigation.FindPath(transform.position, waitingPosition, .2f, transform);
            if (arrivalPath == null)
                Debug.LogError("Customer could not find a clear route from the entrance to its workstation seat.");
        }
        prompts = FindFirstObjectByType<PromptManager>();
        resources = FindFirstObjectByType<ResourceManager>();
        ui = FindFirstObjectByType<UIManager>();
        characterAnimation = GetComponent<NamiCharacterAnimation>();
        characterAnimation?.SetCustomerIdentity(data.customerName);
    }

    private void Update()
    {
        if (Prompt == null || Status == CustomerStatus.Leaving) return;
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
        // Unity timeScale pauses the customer's timer when game is paused.
        PatienceRemaining -= Time.deltaTime;
        if (PatienceRemaining <= 0f) Timeout();
    }

    public void MarkAccepted()
    {
        if (Status == CustomerStatus.Waiting) Status = CustomerStatus.BeingServed;
    }

    public void SetDeliveryIndicator(bool visible)
    {
        if (visible)
        {
            if (deliveryIndicator != null) return;
            var indicator = new GameObject("DELIVER! indicator", typeof(RectTransform), typeof(Canvas), typeof(Image));
            indicator.transform.SetParent(transform, false);
            indicator.transform.localPosition = Vector3.up * 1.55f;
            indicator.transform.localScale = Vector3.one * .01f;
            var rect = indicator.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(150f, 32f);
            var canvas = indicator.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 100;
            var background = indicator.GetComponent<Image>();
            background.color = new Color(.95f, .78f, .12f, .96f);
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
            label.text = "DELIVER!";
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
            Portrait, waterCost, happinessChange, socialChange, isJunkPrompt);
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
