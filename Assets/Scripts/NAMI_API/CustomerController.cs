using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum CustomerStatus { Arriving, Waiting, BeingServed, Leaving }
public enum CustomerOutcome { Completed, Rejected, TimedOut }

/// <summary>One customer. Patience runs from the moment they sit down and keeps running while their prompt is processed.</summary>
public class CustomerController : MonoBehaviour
{
    [SerializeField] public float walkingSpeed = 2.2f;
    [SerializeField] public float despawnDelay = 0.15f;

    public PromptData Prompt { get; private set; }
    public int QueueNumber { get; private set; }
    public int WorkstationIndex { get; private set; } = -1;
    public CustomerStatus Status { get; private set; }
    public float PatienceRemaining { get; private set; }
    public float PatienceTotal { get; private set; }
    public float PatienceRatio => PatienceTotal <= 0f ? 0f : Mathf.Clamp01(PatienceRemaining / PatienceTotal);
    public Vector2 MovementDirection { get; private set; }
    /// <summary>How many results this customer has already sent back (a vague prompt that missed the mark).</summary>
    public int Attempts { get; private set; }
    public bool NeedsRetry => Attempts > 0 && Status == CustomerStatus.Waiting;
    public bool IsSeated => WorkstationIndex >= 0 && reachedSeat &&
        (Status == CustomerStatus.Waiting || Status == CustomerStatus.BeingServed);
    public bool CanInteract => Status == CustomerStatus.BeingServed || (Status == CustomerStatus.Waiting && IsSeated);
    public bool IsAtEntrance => WorkstationIndex < 0 && Status == CustomerStatus.Waiting;
    public bool IsLeaving => Status == CustomerStatus.Leaving;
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
    private bool workstationDragActive;
    private Vector3 workstationDragStart;
    private bool reachedSeat;
    private float appear;
    private Vector3[] exitPath;
    private int exitIndex;

    // Floating status above the head: request bubble + patience bar.
    private GameObject statusRoot;
    private Image bubbleBackground, patienceFill, patienceBack;
    private TMP_Text bubbleText;
    private bool deliveryReady;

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
        prompts = FindAnyObjectByType<PromptManager>();
        resources = FindAnyObjectByType<ResourceManager>();
        ui = FindAnyObjectByType<UIManager>();
        characterAnimation = GetComponent<NamiCharacterAnimation>();
        characterAnimation?.SetCustomerIdentity(data.customerName);
        appear = 0f;
        if (characterAnimation != null) characterAnimation.Alpha = 0f;
        BuildStatusDisplay();
    }

    private void Update()
    {
        if (Prompt == null || workstationDragActive) return;
        if (characterAnimation != null && appear < 1f)
        {
            appear = Mathf.Min(1f, appear + Time.deltaTime * 3f);
            if (Status != CustomerStatus.Leaving) characterAnimation.Alpha = appear;
        }
        if (GameManager.Instance == null || !GameManager.Instance.IsGameplayActive) return;
        MovementDirection = Vector2.zero;
        if (Status == CustomerStatus.Leaving) { WalkOut(); return; }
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
                    if (WorkstationIndex >= 0) reachedSeat = true;
                }
            }
            return;
        }
        UpdateStatusDisplay();
        // Patience starts only after the customer reaches an assigned workstation, then
        // continues while their prompt is being processed. Reading a request slows it down.
        if (!IsSeated) return;
        float rate = prompts != null ? prompts.PatienceRate : 1f;
        PatienceRemaining -= Time.deltaTime * rate;
        if (PatienceRemaining <= 0f) Timeout();
    }

    public void MarkAccepted()
    {
        if (Status == CustomerStatus.Waiting && WorkstationIndex >= 0)
            Status = CustomerStatus.BeingServed;
    }

    /// <summary>The delivered result missed the mark: the customer stays and asks for another try.</summary>
    public void RequestRetry()
    {
        if (Status == CustomerStatus.Leaving) return;
        Attempts++;
        Status = CustomerStatus.Waiting;
        SetDeliveryIndicator(false);
        FloatingEmote.Spawn(transform, null, 1.2f);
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

    public float DragDistance => workstationDragActive ? Vector2.Distance(transform.position, workstationDragStart) : 0f;

    public bool TrySetWorkstation(int index, Transform seat)
    {
        if (seat == null || navigation == null || !workstationDragActive) return false;
        // Walk from where the customer was standing, not from where they were dropped.
        transform.position = workstationDragStart;
        Vector3[] newPath = navigation.FindPath(transform.position, seat.position, .14f, transform);
        if (newPath == null) return false;
        WorkstationIndex = index;
        waitingPosition = seat.position;
        arrivalPath = newPath;
        arrivalPathIndex = 0;
        Status = CustomerStatus.Arriving;
        workstationDragActive = false;
        reachedSeat = false;
        return true;
    }

    public void CancelWorkstationDrag()
    {
        if (!workstationDragActive) return;
        transform.position = workstationDragStart;
        workstationDragActive = false;
        RebuildArrivalPath();
    }

    public void SetQueuePosition(Vector3 position)
    {
        if (!IsAtEntrance && Status != CustomerStatus.Arriving) return;
        if (WorkstationIndex >= 0 || (waitingPosition - position).sqrMagnitude < .0001f) return;
        waitingPosition = position;
        Status = CustomerStatus.Arriving;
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
        arrivalPath = navigation.FindPath(transform.position, waitingPosition, .14f, transform);
        arrivalPathIndex = 0;
        if (arrivalPath == null)
            arrivalPath = new[] { waitingPosition };
    }

    void BuildStatusDisplay()
    {
        if (statusRoot != null) return;
        statusRoot = new GameObject("Customer status", typeof(RectTransform), typeof(Canvas));
        statusRoot.transform.SetParent(transform, false);
        statusRoot.transform.localPosition = new Vector3(0f, 1.18f, 0f);
        statusRoot.transform.localScale = Vector3.one * .01f;
        var rootRect = statusRoot.GetComponent<RectTransform>();
        rootRect.sizeDelta = new Vector2(80f, 50f);
        var canvas = statusRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = NamiWorld.SortBadges + 5;

        var bubble = new GameObject("Request bubble", typeof(RectTransform), typeof(Image));
        bubble.transform.SetParent(statusRoot.transform, false);
        var bubbleRect = bubble.GetComponent<RectTransform>();
        bubbleRect.sizeDelta = new Vector2(30f, 28f);
        bubbleRect.anchoredPosition = new Vector2(0f, 10f);
        bubbleBackground = bubble.GetComponent<Image>();
        bubbleBackground.raycastTarget = false;
        var labelObject = new GameObject("Bubble label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(bubble.transform, false);
        var labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
        bubbleText = labelObject.GetComponent<TextMeshProUGUI>();
        bubbleText.font = NamiWorld.PixelTMPFont;
        bubbleText.fontSize = 20;
        bubbleText.fontStyle = FontStyles.Bold;
        bubbleText.alignment = TextAlignmentOptions.Center;
        bubbleText.color = new Color(.1f, .08f, .1f);
        bubbleText.raycastTarget = false;
        bubbleText.textWrappingMode = TextWrappingModes.NoWrap;

        var back = new GameObject("Patience back", typeof(RectTransform), typeof(Image));
        back.transform.SetParent(statusRoot.transform, false);
        var backRect = back.GetComponent<RectTransform>();
        backRect.sizeDelta = new Vector2(44f, 7f);
        backRect.anchoredPosition = new Vector2(0f, -10f);
        patienceBack = back.GetComponent<Image>();
        patienceBack.color = new Color(.05f, .06f, .1f, .9f);
        patienceBack.raycastTarget = false;
        var fill = new GameObject("Patience fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(back.transform, false);
        var fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(1f, 1f);
        fillRect.pivot = new Vector2(0f, .5f);
        fillRect.offsetMin = new Vector2(1f, 1f);
        fillRect.offsetMax = new Vector2(-1f, -1f);
        patienceFill = fill.GetComponent<Image>();
        patienceFill.raycastTarget = false;
        statusRoot.SetActive(false);
    }

    void UpdateStatusDisplay()
    {
        if (statusRoot == null) return;
        bool show = IsSeated || deliveryReady;
        if (statusRoot.activeSelf != show) statusRoot.SetActive(show);
        if (!show) return;
        PromptJob job = prompts != null ? prompts.JobFor(this) : null;
        bool indonesian = ui != null && ui.UseIndonesian;
        float pulse = 1f + Mathf.Sin(Time.time * 7f) * .08f;
        if (deliveryReady)
        {
            SetBubble(indonesian ? "ANTAR!" : "DELIVER!", new Color(.95f, .78f, .12f), 74f, pulse);
        }
        else if (job == null && NeedsRetry)
        {
            SetBubble(indonesian ? "ULANG" : "REDO", new Color(1f, .55f, .35f), 54f, pulse);
        }
        else if (job == null)
        {
            SetBubble("!", new Color(1f, .93f, .4f), 24f, pulse);
        }
        else
        {
            string dots = new string('.', 1 + Mathf.FloorToInt(Time.time * 3f) % 3);
            SetBubble(dots, new Color(.8f, .9f, 1f, .85f), 30f, 1f);
        }
        float ratio = PatienceRatio;
        patienceFill.rectTransform.localScale = new Vector3(ratio, 1f, 1f);
        patienceFill.color = ratio > .5f ? new Color(.35f, .85f, .4f) : ratio > .25f ? new Color(.97f, .78f, .2f) : new Color(.93f, .3f, .3f);
    }

    void SetBubble(string text, Color color, float width, float scale)
    {
        bubbleText.text = text;
        bubbleBackground.color = color;
        bubbleBackground.rectTransform.sizeDelta = new Vector2(width, 26f);
        bubbleBackground.rectTransform.localScale = Vector3.one * scale;
    }

    public void SetDeliveryIndicator(bool visible)
    {
        deliveryReady = visible;
        UpdateStatusDisplay();
    }

    public void FinishCompleted(bool satisfied, int waterCost = 8, int happinessChange = 8,
        int socialChange = 3, bool isJunkPrompt = false)
    {
        FinishCompleted(satisfied, waterCost, happinessChange, socialChange, isJunkPrompt, null);
    }

    public void FinishCompleted(bool satisfied, int waterCost, int happinessChange, int socialChange,
        bool isJunkPrompt, string lesson)
    {
        if (Status == CustomerStatus.Leaving) return;
        ui?.ShowReaction(satisfied ? "Customer satisfied!" : "Customer disappointed with the result.",
            Portrait, waterCost, happinessChange, socialChange, isJunkPrompt, Prompt, lesson);
        if (satisfied && !isJunkPrompt)
            FloatingEmote.Spawn(transform, happinessChange >= 8 ? NamiArt.Frames.emoteDelighted : NamiArt.Frames.emoteHappy, 1.3f);
        BeginLeaving(CustomerOutcome.Completed);
    }

    public void FinishRejected()
    {
        if (Status == CustomerStatus.Leaving) return;
        ui?.ShowMessage("Prompt rejected. Customer leaves.");
        BeginLeaving(CustomerOutcome.Rejected);
    }

    private void Timeout()
    {
        if (Status == CustomerStatus.Leaving) return;
        prompts?.HandleCustomerTimedOut(this);
        resources?.ChangeHappiness(Prompt.timeoutHappiness);
        resources?.ChangeSocial(Prompt.timeoutSocial);
        ui?.ShowMessage("Customer waited too long · Happiness " + Prompt.timeoutHappiness);
        BeginLeaving(CustomerOutcome.TimedOut);
    }

    /// <summary>Frees the desk immediately and walks back out through the door before disappearing.</summary>
    void BeginLeaving(CustomerOutcome outcome)
    {
        Status = CustomerStatus.Leaving;
        deliveryReady = false;
        if (statusRoot != null) statusRoot.SetActive(false);
        spawner?.NotifyCustomerFinished(this, outcome);
        Vector3 exit = spawner != null && spawner.spawnPoint != null ? spawner.spawnPoint.position : transform.position;
        exitPath = navigation != null ? navigation.FindPath(transform.position, exit, .14f, transform) : null;
        if (exitPath == null) exitPath = new[] { exit };
        exitIndex = 0;
        if (GameManager.Instance == null || walkingSpeed > 50f) Destroy(gameObject, despawnDelay);
    }

    void WalkOut()
    {
        if (exitPath == null || exitIndex >= exitPath.Length) { FadeAndDestroy(); return; }
        Vector3 target = exitPath[exitIndex];
        transform.position = Vector3.MoveTowards(transform.position, target, walkingSpeed * 1.15f * Time.deltaTime);
        if ((transform.position - target).sqrMagnitude <= .001f) exitIndex++;
    }

    void FadeAndDestroy()
    {
        if (characterAnimation == null) { Destroy(gameObject); return; }
        characterAnimation.Alpha -= Time.deltaTime * 4f;
        if (characterAnimation.Alpha <= 0f) Destroy(gameObject);
    }
}
