using System;
using UnityEngine;

/// <summary>Touch/mouse-driven auto-walk movement. Keyboard movement is intentionally unsupported.</summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] public float speed = 3.5f;
    [SerializeField] public Animator animator;
    [SerializeField] public GameManager game;

    private Rigidbody2D rb;
    private Vector2 move;
    private Vector3 destination;
    private Vector3[] route;
    private int routeIndex;
    private float stopDistance;
    private Action arrived;
    public bool IsAutoWalking { get; private set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        if (game == null) game = FindAnyObjectByType<GameManager>();
    }

    private void Update()
    {
        if (game == null || game.Phase != GamePhase.Playing)
        {
            IsAutoWalking = false;
            route = null;
            arrived = null;
            move = Vector2.zero;
        }
        else if (game.IsPaused)
        {
            // Pausing holds the walk; it resumes where it left off.
            move = Vector2.zero;
        }
        else if (IsAutoWalking)
        {
            Vector3 target = route != null && routeIndex < route.Length ? route[routeIndex] : destination;
            float targetDistance = route != null && routeIndex < route.Length ? .08f : stopDistance;
            Vector2 delta = (Vector2)(target - transform.position);
            if (delta.sqrMagnitude <= targetDistance * targetDistance)
            {
                if (route != null && routeIndex < route.Length - 1)
                {
                    routeIndex++;
                    delta = (Vector2)(route[routeIndex] - transform.position);
                    move = delta.sqrMagnitude > 0.001f ? delta.normalized : Vector2.zero;
                }
                else
                {
                    IsAutoWalking = false;
                    route = null;
                    move = Vector2.zero;
                    Action callback = arrived;
                    arrived = null;
                    callback?.Invoke();
                }
            }
            else move = delta.normalized;
        }
        else move = Vector2.zero;

        if (animator != null)
        {
            animator.SetFloat("MoveX", move.x);
            animator.SetFloat("MoveY", move.y);
            animator.SetBool("IsMoving", move.sqrMagnitude > 0.01f);
        }
    }

    private void FixedUpdate() { rb.linearVelocity = move * speed; }

    /// <summary>Walk to a world point and invoke the action once Nami is close enough.</summary>
    public void MoveTo(Vector3 point, float distance, Action onArrived = null)
    {
        route = null;
        routeIndex = 0;
        destination = point;
        stopDistance = Mathf.Max(.05f, distance);
        arrived = onArrived;
        IsAutoWalking = true;
    }

    public void MoveToPath(Vector3[] path, Action onArrived = null)
    {
        if (path == null || path.Length == 0)
        {
            CancelAutoWalk();
            onArrived?.Invoke();
            return;
        }
        route = path;
        routeIndex = 0;
        destination = path[path.Length - 1];
        stopDistance = .08f;
        arrived = onArrived;
        IsAutoWalking = true;
    }

    public void CancelAutoWalk()
    {
        IsAutoWalking = false;
        arrived = null;
        move = Vector2.zero;
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }
}
