using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Animator))]
public class CatMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 2f;
    private Animator animator;
    private Rigidbody2D body;
    private Vector2 input;
    internal float Speed => moveSpeed;
    public Vector2 Facing { get; private set; } = Vector2.down;
    void Awake() { animator = GetComponent<Animator>(); body = GetComponent<Rigidbody2D>(); }
    public void HandleMovement()
    {
        input = Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
        if (input != Vector2.zero) Facing = Mathf.Abs(input.x) >= Mathf.Abs(input.y) ? new Vector2(Mathf.Sign(input.x), 0) : new Vector2(0, Mathf.Sign(input.y));
        Animate(animator, input);
    }
    public void StopMovement() { input = Vector2.zero; Animate(animator, input); }
    internal static void Animate(Animator animator, Vector2 value)
    {
        animator.SetBool("right", value.x > 0); animator.SetBool("left", value.x < 0);
        animator.SetBool("up", value.y > 0); animator.SetBool("down", value.y < 0);
    }
    void FixedUpdate() { if (body != null) body.linearVelocity = (GameplayState.WorldInputBlocked ? Vector2.zero : input) * moveSpeed; }
    void OnDisable() { input = Vector2.zero; if (body != null) body.linearVelocity = Vector2.zero; }
}
