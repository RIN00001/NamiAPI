using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Unified touch/mouse interaction with automatic walking to the tapped target.</summary>
public class PlayerInteraction : MonoBehaviour
{
    private const float CenterLaneX = .95f;
    private const float MachineApproachX = 3f;
    private const float MainHallY = -.4f;
    private const float UpperHallY = .65f;
    private const float BottomHallY = -3.8f;

    [SerializeField] public float interactRadius = 1.3f;
    [SerializeField] public float tapRadius = .75f;
    [SerializeField] public LayerMask interactableLayers = ~0;
    [SerializeField] public GameManager game;
    [SerializeField] public PromptManager prompts;
    [SerializeField] public UIManager ui;
    [SerializeField] public Camera worldCamera;

    private PlayerMovement movement;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        if (game == null) game = FindFirstObjectByType<GameManager>();
        if (prompts == null) prompts = FindFirstObjectByType<PromptManager>();
        if (ui == null) ui = FindFirstObjectByType<UIManager>();
        if (worldCamera == null) worldCamera = Camera.main;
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
        if (customer.transform.position.y < -2f)
        {
            bool leftSeat = customer.transform.position.x < 0f;
            Vector3 approach = customer.transform.position + (leftSeat ? Vector3.right : Vector3.left) * .85f;
            Vector3[] route;
            if (transform.position.y < -2f)
                route = new[]
                {
                    new Vector3(transform.position.x, BottomHallY),
                    new Vector3(approach.x, BottomHallY),
                    approach
                };
            else if (transform.position.x >= MachineApproachX - .2f)
                route = new[]
                {
                    new Vector3(MachineApproachX, MainHallY),
                    new Vector3(CenterLaneX, MainHallY),
                    new Vector3(CenterLaneX, BottomHallY),
                    new Vector3(approach.x, BottomHallY),
                    approach
                };
            else
                route = new[]
                {
                    new Vector3(CenterLaneX, UpperHallY),
                    new Vector3(CenterLaneX, MainHallY),
                    new Vector3(CenterLaneX, BottomHallY),
                    new Vector3(approach.x, BottomHallY),
                    approach
                };
            MoveAlong(route, approach, .12f, interact);
        }
        else QueueTo(customer.transform, .65f, interact);
    }

    public void QueueMachine(MachineController machine)
    {
        if (machine == null) return;
        Vector3 approach = new Vector3(MachineApproachX, machine.transform.position.y, machine.transform.position.z);
        Vector3[] route;
        if (transform.position.y < -2f)
            route = new[]
            {
                new Vector3(transform.position.x, BottomHallY),
                new Vector3(CenterLaneX, BottomHallY),
                new Vector3(CenterLaneX, MainHallY),
                new Vector3(MachineApproachX, MainHallY),
                approach
            };
        else if (transform.position.x >= MachineApproachX - .2f)
            route = new[] { approach };
        else
            route = new[]
            {
                new Vector3(CenterLaneX, UpperHallY),
                new Vector3(CenterLaneX, MainHallY),
                new Vector3(MachineApproachX, MainHallY),
                approach
            };
        MoveAlong(route, approach, .08f, machine.Interact);
    }

    public void QueueDiscard()
    {
        DiscardStation station = FindFirstObjectByType<DiscardStation>();
        if (station != null)
        {
            var route = transform.position.y < -2f
                ? new[] { new Vector3(.95f, -2.25f), new Vector3(.95f, -.15f), new Vector3(3f, -.15f), new Vector3(3f, 2.55f) }
                : new[] { new Vector3(.95f, .65f), new Vector3(.95f, -.15f), new Vector3(3f, -.15f), new Vector3(3f, 2.55f) };
            MoveAlong(route, station.transform.position, .8f, () => prompts.DiscardJob());
        }
        else prompts?.DiscardJob();
    }

    public void WalkToMachineArea()
    {
        MachineController machine = FindFirstObjectByType<MachineController>();
        if (machine != null) movement.MoveTo(machine.transform.position + Vector3.left * .8f, .8f);
    }

    private void QueueTo(Transform target, float distance, System.Action action)
    {
        if (movement == null || target == null || game == null || !game.IsGameplayActive) return;
        movement.MoveTo(target.position, distance, action);
    }

    private void MoveAlong(Vector3[] waypoints, Vector3 destination, float distance, System.Action action)
    {
        if (movement == null || game == null || !game.IsGameplayActive) return;
        System.Action<int> moveNext = null;
        moveNext = index =>
        {
            if (index >= waypoints.Length)
            {
                movement.MoveTo(destination, distance, action);
                return;
            }
            movement.MoveTo(waypoints[index], .12f, () => moveNext(index + 1));
        };
        moveNext(0);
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
