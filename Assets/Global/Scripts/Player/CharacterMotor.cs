using UnityEngine;

/// <summary>
/// 2D motor for the player. Applies gravity, tracks ground and walls, and moves the Rigidbody2D.
/// Abilities set forces; they do not write the Rigidbody themselves.
/// </summary>
[AddComponentMenu("Character/Character Motor")]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
[DefaultExecutionOrder(-10)]
public class CharacterMotor : MonoBehaviour
{
    private const int PlatformsLayer = 8;

    [Tooltip("Downward acceleration applied each physics step. The old Wisp motor used -30.")]
    [SerializeField] private float _gravity = -30f;
    [Tooltip("How far below the collider to look for Platforms when deciding if the character is grounded.")]
    [SerializeField] private float _groundCheckDistance = 0.08f;
    [Tooltip("How far beside the collider to look for Platforms when deciding if the character is touching a wall.")]
    [SerializeField] private float _wallCheckDistance = 0.06f;

    public bool IsGrounded { get; private set; }
    public bool IsCollidingLeft { get; private set; }
    public bool IsCollidingRight { get; private set; }
    public Vector2 Velocity => _body != null ? _body.linearVelocity : Vector2.zero;

    private Rigidbody2D _body;
    private BoxCollider2D _collider;
    private float _horizontalForce;

    private void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
        _collider = GetComponent<BoxCollider2D>();
        _body.bodyType = RigidbodyType2D.Dynamic;
        _body.gravityScale = 0f;
        _body.freezeRotation = true;
        _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        _body.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    private void FixedUpdate()
    {
        UpdateContacts();

        Vector2 velocity = _body.linearVelocity;
        velocity.x = _horizontalForce;
        velocity.y += _gravity * Time.fixedDeltaTime;

        if (IsGrounded && velocity.y < 0f)
        {
            velocity.y = 0f;
        }

        _body.linearVelocity = velocity;
    }

    /// <summary>
    /// Sets the horizontal speed the motor should apply this physics step.
    /// </summary>
    public void SetHorizontalForce(float force)
    {
        _horizontalForce = force;
    }

    private void UpdateContacts()
    {
        Bounds bounds = _collider.bounds;
        IsGrounded = Cast(bounds, Vector2.down, _groundCheckDistance, new Vector2(bounds.size.x * 0.9f, 0.04f));
        IsCollidingLeft = Cast(bounds, Vector2.left, _wallCheckDistance, new Vector2(0.04f, bounds.size.y * 0.8f));
        IsCollidingRight = Cast(bounds, Vector2.right, _wallCheckDistance, new Vector2(0.04f, bounds.size.y * 0.8f));
    }

    private static bool Cast(Bounds bounds, Vector2 direction, float distance, Vector2 size)
    {
        RaycastHit2D hit = Physics2D.BoxCast(
            bounds.center,
            size,
            0f,
            direction,
            distance + (direction.x != 0f ? bounds.extents.x : bounds.extents.y),
            1 << PlatformsLayer);
        return hit.collider != null;
    }
}
