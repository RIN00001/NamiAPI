using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Touch/mouse interaction. Tapping a machine, customer or the discard bin walks Nami there along the
/// shortest clear route and performs the action. Taps made while she is walking are queued (up to
/// three, shown as numbered markers) so the player can plan ahead, Diner-Dash style.
/// </summary>
public class PlayerInteraction : MonoBehaviour
{
    const int MaxQueuedActions = 3;
    const float NavigationRadius = .19f;

    [SerializeField] public float interactRadius = 1.3f;
    [SerializeField] public float tapRadius = .75f;
    [SerializeField] public LayerMask interactableLayers = ~0;
    [SerializeField] public GameManager game;
    [SerializeField] public PromptManager prompts;
    [SerializeField] public UIManager ui;
    [SerializeField] public Camera worldCamera;
    [SerializeField] public RoomPathfinder navigation;

    private PlayerMovement movement;
    private CustomerController draggedCustomer;
    private int dragPointerId = int.MinValue;
    private Vector3 dragOffset;
    private Vector2 dragStart;
    private bool dragging;
    internal NamiBootstrap bootstrap;
    private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
    private SpriteRenderer destinationMark;

    struct PlannedAction
    {
        public Vector3[] destinations;
        public System.Action perform;
        public Transform marker;
        public float stopDistance;
    }
    readonly Queue<PlannedAction> planned = new Queue<PlannedAction>();
    readonly List<GameObject> markers = new List<GameObject>();
    bool executing;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        if (game == null) game = FindAnyObjectByType<GameManager>();
        if (prompts == null) prompts = FindAnyObjectByType<PromptManager>();
        if (ui == null) ui = FindAnyObjectByType<UIManager>();
        if (worldCamera == null) worldCamera = Camera.main;
        if (navigation == null) navigation = FindAnyObjectByType<RoomPathfinder>();
    }

    private void Update()
    {
        if (game == null || !game.IsGameplayActive)
        {
            EndDrag();
            if (game != null && game.Phase != GamePhase.Playing) ClearPlan();
            return;
        }
        if (executing && movement != null && !movement.IsAutoWalking) executing = false;
        if (!executing && planned.Count > 0) ExecuteNext();
        UpdateMarkers();
        if (ui != null && ui.BlocksWorldInput)
        {
            EndDrag();
            return;
        }
#if ENABLE_INPUT_SYSTEM
        bool touchHandled = false;
        if (Touchscreen.current != null)
        {
            var touch = Touchscreen.current.primaryTouch;
            bool down = touch.press.wasPressedThisFrame;
            bool pressed = touch.press.isPressed;
            bool up = touch.press.wasReleasedThisFrame;
            if (down || pressed || up)
            {
                HandlePointer(touch.position.ReadValue(), touch.touchId.ReadValue(), down, pressed, up);
                touchHandled = true;
            }
        }
        if (!touchHandled && Pointer.current != null)
        {
            var pointer = Pointer.current;
            bool down = pointer.press.wasPressedThisFrame;
            bool pressed = pointer.press.isPressed;
            bool up = pointer.press.wasReleasedThisFrame;
            if (down || pressed || up)
                HandlePointer(pointer.position.ReadValue(), -1, down, pressed, up);
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            HandlePointer(touch.position, touch.fingerId, touch.phase == TouchPhase.Began,
                touch.phase == TouchPhase.Began || touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary,
                touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled);
        }
        else
        {
            bool down = Input.GetMouseButtonDown(0);
            bool pressed = Input.GetMouseButton(0);
            bool up = Input.GetMouseButtonUp(0);
            if (down || pressed || up) HandlePointer(Input.mousePosition, -1, down, pressed, up);
        }
#endif
    }

    private void HandlePointer(Vector2 screenPosition, int pointerId, bool down, bool pressed, bool up)
    {
        if (draggedCustomer == null && dragPointerId != int.MinValue) EndDrag();
        if (draggedCustomer != null)
        {
            if (pointerId != dragPointerId) return;
            // A tap is measured in screen space so a moving camera can't turn it into a drag.
            if (!dragging && Vector2.Distance(screenPosition, dragStart) >= Mathf.Max(7f, Screen.height * .016f))
            {
                dragging = true;
                if (bootstrap != null) bootstrap.ShowingDesks = true;
                game.spawner.SetDropHighlights(true, draggedCustomer);
            }
            Vector3 dragWorld = PointerWorldPosition(screenPosition);
            if (dragging && pressed && !up) draggedCustomer.MoveDuringWorkstationDrag(dragWorld + dragOffset);
            if (up)
            {
                CustomerController customer = draggedCustomer;
                if (!dragging)
                {
                    EndDrag();
                    QueueCustomer(customer);
                    return;
                }
                customer.MoveDuringWorkstationDrag(dragWorld + dragOffset);
                if (!game.spawner.TryDropCustomerAt(customer, dragWorld))
                    ui?.ShowMessage(ui.UseIndonesian ? "Pilih meja kosong." : "Drop onto a free desk.");
                EndDrag();
            }
            return;
        }

        if (!down || worldCamera == null || !worldCamera.pixelRect.Contains(screenPosition) ||
            EventSystemIsOverUI(screenPosition, pointerId)) return;
        Vector3 worldPosition = PointerWorldPosition(screenPosition);
        Collider2D hit = PickInteractable(worldPosition);
        CustomerController arrivingCustomer = hit != null ? hit.GetComponentInParent<CustomerController>() : null;
        if (arrivingCustomer != null && arrivingCustomer.BeginWorkstationDrag())
        {
            draggedCustomer = arrivingCustomer;
            dragPointerId = pointerId;
            dragOffset = arrivingCustomer.transform.position - worldPosition;
            dragStart = screenPosition;
            return;
        }
        if (hit != null) TapWorld(hit);
        else if (Mathf.Abs(worldPosition.x) < NamiOffice.HalfWidth && Mathf.Abs(worldPosition.y) < NamiOffice.HalfHeight &&
            RoomPathfinder.IsClear(worldPosition, NavigationRadius, transform))
        {
            // Floor taps share the service queue. Never interrupt a pickup or delivery.
            Plan(new[] { worldPosition }, null, null, .08f);
        }
    }

    private void EndDrag()
    {
        if (dragPointerId == int.MinValue) return;
        if (draggedCustomer != null) draggedCustomer.CancelWorkstationDrag();
        if (game != null && game.spawner != null) game.spawner.SetDropHighlights(false);
        if (bootstrap != null) bootstrap.ShowingDesks = false;
        draggedCustomer = null;
        dragPointerId = int.MinValue;
        dragging = false;
    }

    /// <summary>Finds what was tapped, forgiving near-misses on small targets.</summary>
    Collider2D PickInteractable(Vector3 world)
    {
        Collider2D best = null;
        float bestDistance = float.PositiveInfinity;
        foreach (Collider2D candidate in Physics2D.OverlapCircleAll(world, .22f, interactableLayers))
        {
            if (candidate == null) continue;
            bool relevant = candidate.GetComponentInParent<CustomerController>() != null ||
                candidate.GetComponentInParent<MachineController>() != null ||
                candidate.GetComponentInParent<DiscardStation>() != null;
            if (!relevant) continue;
            float distance = ((Vector2)candidate.ClosestPoint(world) - (Vector2)world).sqrMagnitude;
            if (distance < bestDistance) { bestDistance = distance; best = candidate; }
        }
        return best;
    }

    private Vector3 PointerWorldPosition(Vector2 screenPosition)
    {
        Vector3 world = worldCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y,
            -worldCamera.transform.position.z));
        world.z = 0f;
        return world;
    }

    private void TapWorld(Collider2D hit)
    {
        if (hit == null) return;
        CustomerController customer = hit.GetComponentInParent<CustomerController>();
        MachineController machine = hit.GetComponentInParent<MachineController>();
        DiscardStation discardStation = hit.GetComponentInParent<DiscardStation>();
        if (customer != null) QueueCustomer(customer);
        else if (machine != null) QueueMachine(machine);
        else if (discardStation != null) QueueDiscard();
    }

    private bool EventSystemIsOverUI(Vector2 screenPosition, int pointerId)
    {
        var events = EventSystem.current;
        if (events == null) return false;
        // Query this frame's actual touch location, even on the first frame of a touch.
        uiHits.Clear();
        events.RaycastAll(new PointerEventData(events) { position = screenPosition, pointerId = pointerId }, uiHits);
        foreach (RaycastResult hit in uiHits)
            if (hit.module is UnityEngine.UI.GraphicRaycaster) return true;
        return false;
    }

    /// <summary>Deliver if Nami holds this customer's result; otherwise open their request card right away.</summary>
    public void QueueCustomer(CustomerController customer)
    {
        if (customer == null || customer.IsLeaving || game == null || !game.IsGameplayActive) return;
        if (customer.IsAtEntrance)
        {
            if (!game.spawner.TryAutoSeat(customer))
                ui?.ShowMessage(ui.UseIndonesian ? "Semua meja terisi." : "All desks are taken.");
            return;
        }
        PromptJob job = prompts != null ? prompts.JobFor(customer) : null;
        if (job != null && job.Stage == JobStage.ResultInHand)
        {
            Vector3 approach = game.spawner.ApproachPointFor(customer);
            Plan(new[] { approach }, () =>
            {
                if (customer != null && !customer.IsLeaving) prompts.TryDeliver(customer);
            }, customer.transform, .3f);
            return;
        }
        if (game != null && game.IsTutorialRun && prompts != null && prompts.State == PromptState.None &&
            !customer.CanInteract)
            return;
        if (job == null && customer.CanInteract)
        {
            prompts?.TryOffer(customer);
            return;
        }
        if (job != null) ui?.ShowMessage(JobStatus(job));
    }

    string JobStatus(PromptJob job)
    {
        switch (job.Stage)
        {
            case JobStage.InHand: return "Take " + job.Customer.Prompt.customerName + "'s card to SPRING or TIDAL.";
            case JobStage.Processing: return job.Machine.Type.ToString().ToUpperInvariant() + " is busy · " + Mathf.CeilToInt(job.Machine.SecondsRemaining) + "s left";
            case JobStage.Ready: return job.Machine.Type.ToString().ToUpperInvariant() + " READY! Tap the machine to collect.";
            default: return "Tap the seated customer to deliver.";
        }
    }

    public void QueueMachine(MachineController machine)
    {
        if (machine == null) return;
        // Only walk over if the action could succeed (or will become possible after earlier queued steps).
        if (planned.Count == 0 && !executing && prompts != null && !prompts.CanUseMachine(machine, out string reason))
        {
            ui?.ShowMessage(reason);
            return;
        }
        Vector3[] approaches = NamiWorld.Instance != null
            ? NamiWorld.Instance.MachineApproachPoints(machine)
            : new[] { machine.transform.position + Vector3.left * .9f };
        Plan(approaches, machine.Interact, machine.transform, .12f);
    }

    public void QueueDiscard()
    {
        if (game != null && game.IsTutorialRun)
        {
            ui?.ShowMessage("Follow the highlighted tutorial step to finish this request.");
            return;
        }
        if (prompts == null || prompts.HeldCount == 0)
        {
            ui?.ShowMessage("Nothing in your hands to discard.");
            return;
        }
        Vector3 approach = NamiWorld.Instance != null ? NamiWorld.Instance.DiscardApproachPoint : transform.position;
        Transform target = NamiWorld.Instance != null ? NamiWorld.Instance.DiscardStationTransform : null;
        Plan(new[] { approach }, () => prompts.DiscardJob(), target, .25f);
    }

    public void WalkToMachineArea()
    {
        MachineController machine = FindAnyObjectByType<MachineController>();
        if (machine != null) QueueMachine(machine);
    }

    void Plan(Vector3[] destinations, System.Action perform, Transform target, float stopDistance)
    {
        if (movement == null || game == null || !game.IsGameplayActive) return;
        var action = new PlannedAction { destinations = destinations, perform = perform, marker = target, stopDistance = stopDistance };
        if (!executing && planned.Count == 0)
        {
            planned.Enqueue(action);
            ExecuteNext();
            return;
        }
        if (planned.Count >= MaxQueuedActions)
        {
            ui?.ShowMessage("Nami can plan three steps ahead. Wait a moment.");
            return;
        }
        planned.Enqueue(action);
    }

    void ExecuteNext()
    {
        if (planned.Count == 0) return;
        PlannedAction action = planned.Dequeue();
        executing = true;
        if (navigation == null) navigation = FindAnyObjectByType<RoomPathfinder>();
        System.Action done = () =>
        {
            executing = false;
            if (destinationMark != null) destinationMark.enabled = false;
            action.perform?.Invoke();
        };
        // Already standing at (or right next to) one of the destinations: act immediately.
        foreach (Vector3 destination in action.destinations)
            if (Vector2.Distance(transform.position, destination) <= Mathf.Max(.2f, action.stopDistance + .1f)) { movement.CancelAutoWalk(); done(); return; }
        if (navigation == null)
        {
            movement.MoveTo(action.destinations[0], action.stopDistance, done);
            return;
        }
        Vector3[] path = navigation.FindBestPath(transform.position, action.destinations, NavigationRadius, transform);
        if (path == null)
        {
            executing = false;
            ui?.ShowMessage("No clear route to that destination.");
            return;
        }
        if (action.perform == null)
        {
            if (destinationMark == null)
            {
                destinationMark = new GameObject("Walk destination").AddComponent<SpriteRenderer>();
                destinationMark.sprite = NamiArt.Shadow;
                destinationMark.sortingOrder = NamiWorld.SortShadow - 1;
            }
            destinationMark.transform.position = path[path.Length - 1];
            destinationMark.enabled = true;
        }
        movement.MoveToPath(path, done);
    }

    internal void ResetPlan()
    {
        EndDrag();
        ClearPlan();
    }

    void ClearPlan()
    {
        planned.Clear();
        if (destinationMark != null) destinationMark.enabled = false;
        executing = false;
        foreach (GameObject marker in markers) if (marker != null) marker.SetActive(false);
    }

    void UpdateMarkers()
    {
        int index = 0;
        foreach (PlannedAction action in planned)
        {
            if (action.marker == null) continue;
            GameObject marker = MarkerAt(index);
            marker.SetActive(true);
            marker.transform.position = action.marker.position + new Vector3(.38f, .55f, 0f);
            marker.GetComponentInChildren<TMP_Text>().text = (index + 1).ToString();
            index++;
        }
        for (int i = index; i < markers.Count; i++) if (markers[i] != null) markers[i].SetActive(false);
    }

    GameObject MarkerAt(int index)
    {
        while (markers.Count <= index)
        {
            var marker = new GameObject("Planned step marker", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.Image));
            marker.transform.localScale = Vector3.one * .01f;
            marker.GetComponent<RectTransform>().sizeDelta = new Vector2(26f, 26f);
            var canvas = marker.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = NamiWorld.SortEmotes - 10;
            var background = marker.GetComponent<UnityEngine.UI.Image>();
            background.color = new Color(.2f, .78f, .83f, .95f);
            background.raycastTarget = false;
            var label = new GameObject("Step", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(marker.transform, false);
            var rect = label.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = label.GetComponent<TextMeshProUGUI>();
            text.font = NamiWorld.PixelTMPFont;
            text.fontSize = 18;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(.08f, .08f, .12f);
            text.raycastTarget = false;
            markers.Add(marker);
        }
        return markers[index];
    }

    /// <summary>Compatibility entry point for non-keyboard UI integrations.</summary>
    public void TryInteract()
    {
        if (game == null || !game.IsGameplayActive) return;
        Collider2D[] nearby = Physics2D.OverlapCircleAll(transform.position, interactRadius, interactableLayers);
        float best = float.MaxValue;
        Collider2D selected = null;
        foreach (Collider2D col in nearby)
        {
            float distance = ((Vector2)col.ClosestPoint(transform.position) - (Vector2)transform.position).sqrMagnitude;
            if (distance < best) { best = distance; selected = col; }
        }
        if (selected == null) { ui?.ShowMessage("Tap a customer or machine to interact."); return; }
        TapWorld(selected);
    }

    private void OnDestroy()
    {
        if (destinationMark != null) Destroy(destinationMark.gameObject);
        foreach (GameObject marker in markers) if (marker != null) Destroy(marker);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }
}

/// <summary>Large world target for discarding a prompt or result by tapping the room station.</summary>
public class DiscardStation : MonoBehaviour
{
}
