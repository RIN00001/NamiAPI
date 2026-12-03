using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Interact with the nearest customer or machine using E or the UI button.</summary>
public class PlayerInteraction : MonoBehaviour
{
    [SerializeField] public float interactRadius = 1.3f;
    [SerializeField] public LayerMask interactableLayers = ~0;
    [SerializeField] public GameManager game;
    [SerializeField] public PromptManager prompts;
    [SerializeField] public UIManager ui;

    private void Awake()
    {
        if (game == null) game = FindFirstObjectByType<GameManager>();
        if (prompts == null) prompts = FindFirstObjectByType<PromptManager>();
        if (ui == null) ui = FindFirstObjectByType<UIManager>();
    }

    private void Update()
    {
        if (game == null || !game.IsGameplayActive) return;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) TryInteract();
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.E)) TryInteract();
#endif
    }

    public void TryInteract()
    {
        if (game == null || !game.IsGameplayActive) return;
        // Delivery is the relevant action inside the dispatch area, even if a machine is closer.
        if (prompts != null && prompts.State == PromptState.CarryingResult && prompts.dispatchPoint != null &&
            Vector2.Distance(transform.position, prompts.dispatchPoint.position) <= prompts.deliveryRadius)
        {
            prompts.TryDeliver();
            return;
        }
        Collider2D[] nearby = Physics2D.OverlapCircleAll(transform.position, interactRadius, interactableLayers);
        float best = float.MaxValue;
        CustomerController nearestCustomer = null;
        MachineController nearestMachine = null;
        foreach (Collider2D col in nearby)
        {
            float distance = ((Vector2)col.ClosestPoint(transform.position) - (Vector2)transform.position).sqrMagnitude;
            if (distance >= best) continue;
            CustomerController customer = col.GetComponentInParent<CustomerController>();
            MachineController machine = col.GetComponentInParent<MachineController>();
            if (customer != null && customer.CanInteract) { best = distance; nearestCustomer = customer; nearestMachine = null; }
            else if (machine != null) { best = distance; nearestMachine = machine; nearestCustomer = null; }
        }
        if (nearestCustomer != null)
        {
            if (prompts.State == PromptState.CarryingResult) prompts.TryDeliver(nearestCustomer);
            else prompts.TryOffer(nearestCustomer);
        }
        else if (nearestMachine != null) nearestMachine.Interact();
        else ui?.ShowMessage("Move closer to a customer or machine.");
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }
}
