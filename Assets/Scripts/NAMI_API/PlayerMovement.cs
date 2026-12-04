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
    private float stopDistance;
    private Action arrived;
    public bool IsAutoWalking { get; private set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        if (game == null) game = FindFirstObjectByType<GameManager>();
    }

    private void Update()
    {
        if (game == null || !game.IsGameplayActive)
        {
            IsAutoWalking = false;
            move = Vector2.zero;
        }
        else if (IsAutoWalking)
        {
            Vector2 delta = (Vector2)(destination - transform.position);
            if (delta.sqrMagnitude <= stopDistance * stopDistance)
            {
                IsAutoWalking = false;
                move = Vector2.zero;
                Action callback = arrived;
                arrived = null;
                callback?.Invoke();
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
        destination = point;
        stopDistance = Mathf.Max(.05f, distance);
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
