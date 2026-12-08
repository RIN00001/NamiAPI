using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Unified touch/mouse interaction with automatic walking to the tapped target.</summary>
public class PlayerInteraction : MonoBehaviour
{
    private const float MachineApproachX = 3f;
    private const float CenterLaneX = 1f;
    private const float UpperLaneY = .65f;
    private const float LowerLaneY = -2.4f;

    [SerializeField] public float interactRadius = 1.3f;
    [SerializeField] public float tapRadius = .75f;
    [SerializeField] public LayerMask interactableLayers = ~0;
    [SerializeField] public GameManager game;
    [SerializeField] public PromptManager prompts;
    [SerializeField] public UIManager ui;
    [SerializeField] public Camera worldCamera;
    [SerializeField] public RoomPathfinder navigation;

    private PlayerMovement movement;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        if (game == null) game = FindFirstObjectByType<GameManager>();
        if (prompts == null) prompts = FindFirstObjectByType<PromptManager>();
        if (ui == null) ui = FindFirstObjectByType<UIManager>();
        if (worldCamera == null) worldCamera = Camera.main;
        if (navigation == null) navigation = FindFirstObjectByType<RoomPathfinder>();
    }

    private void Update()
    {
        if (game == null || !game.IsGameplayActive) return;
#if ENABLE_INPUT_SYSTEM
        if (TryReadPointer(out Vector2 screenPosition, out int pointerId))
            TapScreen(screenPosition, pointerId);
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetMouseButtonDown(0)) TapScreen(Input.mousePosition, -1);
#endif
    }

#if ENABLE_INPUT_SYSTEM
    private static bool TryReadPointer(out Vector2 position, out int pointerId)
    {
        position = default;
        pointerId = -1;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            position = Touchscreen.current.primaryTouch.position.ReadValue();
            pointerId = Touchscreen.current.primaryTouch.touchId.ReadValue();
            return true;
        }
        if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
        {
            position = Pointer.current.position.ReadValue();
            return true;
        }
        return false;
    }
#endif

    private void TapScreen(Vector2 screenPosition, int pointerId)
    {
        if (EventSystemIsOverUI(screenPosition, pointerId) || worldCamera == null) return;
        Vector3 world = worldCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, -worldCamera.transform.position.z));
        Collider2D hit = Physics2D.OverlapPoint(world, interactableLayers);
        if (hit == null) return;
        CustomerController customer = hit.GetComponentInParent<CustomerController>();
        MachineController machine = hit.GetComponentInParent<MachineController>();
        DiscardStation discardStation = hit.GetComponentInParent<DiscardStation>();
        if (customer != null && customer.CanInteract) QueueCustomer(customer);
        else if (machine != null) QueueMachine(machine);
        else if (discardStation != null) QueueDiscard();
    }

    private static bool EventSystemIsOverUI(Vector2 screenPosition, int pointerId)
    {
        if (UnityEngine.EventSystems.EventSystem.current == null) return false;
        return pointerId >= 0
            ? UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(pointerId)
            : UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
    }

    public void QueueCustomer(CustomerController customer)
    {
        if (customer == null || !customer.CanInteract) return;
        System.Action interact = () =>
        {
            if (prompts.State == PromptState.CarryingResult) prompts.TryDeliver(customer);
            else prompts.TryOffer(customer);
        };
        if (Vector2.Distance(transform.position, customer.transform.position) <= .65f)
        {
            interact();
            return;
        }

        Vector3 approach = customer.transform.position;
        bool rightLowerWorkstation = approach.x > 0f && approach.y < -1f;
        if (rightLowerWorkstation)
        {
            approach.x = 1.25f;
            approach.y = LowerLaneY;
        }
        bool crossingToLowerWorkstation = rightLowerWorkstation && transform.position.y > .5f;
        if (crossingToLowerWorkstation)
            MoveSafelyTo(approach, .18f, interact, .45f,
                new Vector3(CenterLaneX, UpperLaneY), new Vector3(CenterLaneX, LowerLaneY));
        else
            MoveSafelyTo(approach, .18f, interact, .45f);
    }

    public void QueueMachine(MachineController machine)
    {
        if (machine == null) return;
        Vector3 approach = new Vector3(MachineApproachX, machine.transform.position.y, machine.transform.position.z);
        bool crossingFromLowerWorkstation = transform.position.y < -1f && approach.y > .5f;
        if (crossingFromLowerWorkstation)
            MoveSafelyTo(approach, .18f, machine.Interact, .08f,
                new Vector3(CenterLaneX, LowerLaneY), new Vector3(CenterLaneX, UpperLaneY));
        else
            MoveSafelyTo(approach, .18f, machine.Interact, .08f);
    }

    public void QueueDiscard()
    {
        DiscardStation station = FindFirstObjectByType<DiscardStation>();
        if (station != null) MoveSafelyTo(station.transform.position, .18f, () => prompts.DiscardJob(), .8f);
        else prompts?.DiscardJob();
    }

    public void WalkToMachineArea()
    {
        MachineController machine = FindFirstObjectByType<MachineController>();
        if (machine != null) MoveSafelyTo(machine.transform.position + Vector3.left * .8f, .18f, null, .8f);
    }

    private void MoveSafelyTo(Vector3 target, float radius, System.Action action, float fallbackStopDistance,
        params Vector3[] waypoints)
    {
        if (movement == null || game == null || !game.IsGameplayActive) return;
        if (Vector2.Distance(transform.position, target) <= fallbackStopDistance)
        {
            action?.Invoke();
            return;
        }
        if (navigation == null) navigation = FindFirstObjectByType<RoomPathfinder>();
        if (navigation == null)
        {
            movement.MoveTo(target, fallbackStopDistance, action);
            return;
        }

        Vector3[] path = waypoints != null && waypoints.Length > 0
            ? navigation.FindPathThrough(transform.position, target, radius, transform, waypoints)
            : navigation.FindPath(transform.position, target, radius, transform);
        if (path == null)
        {
            ui?.ShowMessage("No clear route to that destination.");
            return;
        }
        movement.MoveToPath(path, action);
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
        CustomerController customer = selected.GetComponentInParent<CustomerController>();
        MachineController machine = selected.GetComponentInParent<MachineController>();
        if (customer != null) QueueCustomer(customer);
        else if (machine != null) QueueMachine(machine);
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
