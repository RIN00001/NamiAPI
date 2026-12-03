using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>2D movement for keyboard/gamepad or a future virtual joystick.</summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] public float speed = 3.5f;
    [SerializeField] public Animator animator;
    [SerializeField] public GameManager game;

    private Rigidbody2D rb;
    private Vector2 move;
    private Vector2 mobileMove;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        if (game == null) game = FindFirstObjectByType<GameManager>();
    }

    private void Update()
    {
        move = mobileMove.sqrMagnitude > 0.01f ? mobileMove : ReadKeyboardAndGamepad();
        move = Vector2.ClampMagnitude(move, 1f);
        if (game == null || !game.IsGameplayActive) move = Vector2.zero;
        if (animator != null)
        {
            animator.SetFloat("MoveX", move.x);
            animator.SetFloat("MoveY", move.y);
            animator.SetBool("IsMoving", move.sqrMagnitude > 0.01f);
        }
    }

    private void FixedUpdate() { rb.linearVelocity = move * speed; }

    /// <summary>Call from a mobile joystick controller; send Vector2.zero on release.</summary>
    public void SetVirtualMovement(Vector2 direction) { mobileMove = Vector2.ClampMagnitude(direction, 1f); }

    private static Vector2 ReadKeyboardAndGamepad()
    {
#if ENABLE_INPUT_SYSTEM
        Vector2 result = Vector2.zero;
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) result.x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) result.x += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) result.y -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) result.y += 1f;
        }
        Gamepad pad = Gamepad.current;
        if (pad != null && result.sqrMagnitude < 0.01f)
            result = pad.leftStick.ReadValue() + pad.dpad.ReadValue();
        return result;
#elif ENABLE_LEGACY_INPUT_MANAGER
        float x = Input.GetAxisRaw("Horizontal");
        float y = Input.GetAxisRaw("Vertical");
        return new Vector2(x, y);
#else
        return Vector2.zero;
#endif
    }
}
