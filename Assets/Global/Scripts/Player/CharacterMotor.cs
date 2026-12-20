using System.Collections;
using UnityEngine;

/// <summary>
/// 2D motor for the player. Applies gravity, tracks ground and walls, and moves the Rigidbody2D.
/// Abilities set forces; they do not write the Rigidbody themselves.
/// One-way platforms are not solid to the player. The motor stands on them only when the feet are on the top surface.
/// </summary>
[AddComponentMenu("Character/Character Motor")]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
[DefaultExecutionOrder(-10)]
public class CharacterMotor : MonoBehaviour
{
    private const int PlatformsLayer = 8;
    private const int OneWayPlatformsLayer = 11;
    private const int MovingOneWayPlatformsLayer = 20;

    [Tooltip("Downward acceleration applied each physics step.")]
    [SerializeField] private float _gravity = -30f;
    [Tooltip("How far below the collider to look for Platforms when deciding if the character is grounded.")]
    [SerializeField] private float _groundCheckDistance = 0.08f;
    [Tooltip("How far beside the collider to look for Platforms when deciding if the character is touching a wall.")]
    [SerializeField] private float _wallCheckDistance = 0.06f;

    public bool IsGrounded { get; private set; }
    public bool IsStandingOnlyOnOneWay { get; private set; }
    public bool IsDroppingThroughOneWay { get; private set; }
    public bool IsCollidingLeft { get; private set; }
    public bool IsCollidingRight { get; private set; }
    public bool IsCollidingAbove { get; private set; }
    public float Gravity => _gravity;
    public Vector2 Velocity => _body != null ? _body.linearVelocity : Vector2.zero;

    private Rigidbody2D _body;
    private BoxCollider2D _collider;
    private float _horizontalForce;
    private int _solidPlatformMask;
    private int _oneWayPlatformMask;
    private Coroutine _dropThroughRoutine;
    private float _oneWaySnap;
    private Collider2D _standingOneWayCollider;
    private Collider2D _dropThroughCollider;
    private float _standingOneWaySurfaceY;
    private float _dropThroughSurfaceY;
    private float _activeGroundCheck;
    private readonly RaycastHit2D[] _castHits = new RaycastHit2D[8];

    private void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
        _collider = GetComponent<BoxCollider2D>();
        _body.bodyType = RigidbodyType2D.Dynamic;
        _body.gravityScale = 0f;
        _body.freezeRotation = true;
        _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        _body.interpolation = RigidbodyInterpolation2D.Interpolate;

        _solidPlatformMask = 1 << PlatformsLayer;
        _oneWayPlatformMask = (1 << OneWayPlatformsLayer) | (1 << MovingOneWayPlatformsLayer);

        // One-way platforms must not generate physics contacts. The motor stands the character
        // only when the feet are on the top surface.
        Physics2D.IgnoreLayerCollision(gameObject.layer, OneWayPlatformsLayer, true);
        Physics2D.IgnoreLayerCollision(gameObject.layer, MovingOneWayPlatformsLayer, true);
    }

    private void FixedUpdate()
    {
        UpdateContacts();
        SnapToOneWaySurface();

        Vector2 velocity = _body.linearVelocity;
        velocity.x = _horizontalForce;
        velocity.y += _gravity * Time.fixedDeltaTime;

        if (IsGrounded && velocity.y < 0f)
        {
            velocity.y = 0f;
        }

        if (IsCollidingAbove && velocity.y > 0f)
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

    /// <summary>
    /// Sets the vertical speed immediately. Jump uses this to start a jump.
    /// </summary>
    public void SetVerticalForce(float force)
    {
        if (_body == null)
        {
            return;
        }

        Vector2 velocity = _body.linearVelocity;
        velocity.y = force;
        _body.linearVelocity = velocity;
    }

    /// <summary>
    /// Adds to the current vertical speed. Used when a short jump cuts the rise.
    /// </summary>
    public void AddVerticalForce(float force)
    {
        if (_body == null)
        {
            return;
        }

        Vector2 velocity = _body.linearVelocity;
        velocity.y += force;
        _body.linearVelocity = velocity;
    }

    /// <summary>
    /// Drops through the one-way platform the character is standing on.
    /// Other one-way platforms stay solid from above, so a drop lands on the platform below.
    /// Releasing jump does not stop the drop.
    /// </summary>
    public void DropThroughOneWayPlatforms(float duration)
    {
        Collider2D platform = _standingOneWayCollider;
        if (platform == null)
        {
            platform = FindOneWayUnderFeet();
        }

        if (platform == null)
        {
            return;
        }

        if (_dropThroughRoutine != null)
        {
            StopCoroutine(_dropThroughRoutine);
        }

        _dropThroughCollider = platform;
        _dropThroughSurfaceY = _standingOneWayCollider == platform
            ? _standingOneWaySurfaceY
            : FindOneWaySurfaceY(platform);
        _dropThroughRoutine = StartCoroutine(DropThroughOneWayPlatformsRoutine(duration));
    }

    private IEnumerator DropThroughOneWayPlatformsRoutine(float duration)
    {
        IsDroppingThroughOneWay = true;
        IsGrounded = false;
        IsStandingOnlyOnOneWay = false;
        _oneWaySnap = 0f;

        Vector2 velocity = _body.linearVelocity;
        if (velocity.y > -0.5f)
        {
            velocity.y = -0.5f;
        }

        _body.linearVelocity = velocity;

        // Nudge below the platform so the feet leave the top surface.
        _body.position += Vector2.down * 0.1f;

        float elapsed = 0f;
        while (elapsed < duration || _collider.bounds.min.y > _dropThroughSurfaceY - 0.2f)
        {
            elapsed += Time.deltaTime;
            if (elapsed > duration + 1f)
            {
                break;
            }

            yield return null;
        }

        IsDroppingThroughOneWay = false;
        _dropThroughCollider = null;
        _dropThroughRoutine = null;
    }

    private Collider2D FindOneWayUnderFeet()
    {
        Bounds bounds = _collider.bounds;
        Vector2 groundSize = new Vector2(bounds.size.x * 0.9f, 0.04f);
        RaycastHit2D hit = FindStandableOneWay(bounds, groundSize, _groundCheckDistance);
        if (hit.collider != null)
        {
            _standingOneWaySurfaceY = hit.point.y;
        }

        return hit.collider;
    }

    private float FindOneWaySurfaceY(Collider2D platform)
    {
        Bounds bounds = _collider.bounds;
        Vector2 groundSize = new Vector2(bounds.size.x * 0.9f, 0.04f);
        int count = CastAll(bounds, Vector2.down, _groundCheckDistance, groundSize, _oneWayPlatformMask);
        for (int i = 0; i < count; i++)
        {
            if (_castHits[i].collider == platform)
            {
                return _castHits[i].point.y;
            }
        }

        return bounds.min.y;
    }

    private void UpdateContacts()
    {
        Bounds bounds = _collider.bounds;
        Vector2 groundSize = new Vector2(bounds.size.x * 0.9f, 0.04f);
        _oneWaySnap = 0f;
        _activeGroundCheck = GroundCheckDistance();

        bool standingOnSolid = Cast(bounds, Vector2.down, _activeGroundCheck, groundSize, _solidPlatformMask).collider != null;
        bool standingOnOneWay = false;
        _standingOneWayCollider = null;

        // Stand on a one-way platform only when the feet are on its top surface.
        // The check reaches as far as this step will fall, matching Corgi's downward rays.
        // During a drop, ignore only the surface being left, so the platform below can still catch the character.
        if (_body.linearVelocity.y <= 0.01f)
        {
            RaycastHit2D hit = FindStandableOneWay(bounds, groundSize, _activeGroundCheck);
            if (hit.collider != null)
            {
                standingOnOneWay = true;
                _standingOneWayCollider = hit.collider;
                _standingOneWaySurfaceY = hit.point.y;
                _oneWaySnap = bounds.min.y - hit.point.y;
            }
        }

        IsGrounded = standingOnSolid || standingOnOneWay;
        IsStandingOnlyOnOneWay = standingOnOneWay && !standingOnSolid;

        IsCollidingLeft = Cast(bounds, Vector2.left, _wallCheckDistance, new Vector2(0.04f, bounds.size.y * 0.8f), _solidPlatformMask).collider != null;
        IsCollidingRight = Cast(bounds, Vector2.right, _wallCheckDistance, new Vector2(0.04f, bounds.size.y * 0.8f), _solidPlatformMask).collider != null;
        IsCollidingAbove = Cast(bounds, Vector2.up, _groundCheckDistance, new Vector2(bounds.size.x * 0.9f, 0.04f), _solidPlatformMask).collider != null;
    }

    private float GroundCheckDistance()
    {
        float nextVerticalSpeed = _body.linearVelocity.y + _gravity * Time.fixedDeltaTime;
        float fallDistance = Mathf.Max(0f, -nextVerticalSpeed) * Time.fixedDeltaTime;
        return _groundCheckDistance + fallDistance;
    }

    private RaycastHit2D FindStandableOneWay(Bounds bounds, Vector2 groundSize, float checkDistance)
    {
        int count = CastAll(bounds, Vector2.down, checkDistance, groundSize, _oneWayPlatformMask);
        RaycastHit2D best = default;
        float bestGap = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            RaycastHit2D hit = _castHits[i];
            if (IsDroppedSurface(hit) || !CanStandOnOneWay(hit, bounds, checkDistance))
            {
                continue;
            }

            float gap = bounds.min.y - hit.point.y;
            if (gap < bestGap)
            {
                bestGap = gap;
                best = hit;
            }
        }

        return best;
    }

    private bool IsDroppedSurface(RaycastHit2D hit)
    {
        if (!IsDroppingThroughOneWay || hit.collider != _dropThroughCollider)
        {
            return false;
        }

        return Mathf.Abs(hit.point.y - _dropThroughSurfaceY) <= 0.2f;
    }

    private bool CanStandOnOneWay(RaycastHit2D hit, Bounds bounds, float checkDistance)
    {
        if (hit.collider == null || hit.normal.y < 0.5f || hit.distance <= 0.001f)
        {
            return false;
        }

        // A hit that starts inside the platform, or lands well above the feet, means the body is still passing through.
        float gap = bounds.min.y - hit.point.y;
        return gap >= -0.05f && gap <= checkDistance + 0.05f;
    }

    private void SnapToOneWaySurface()
    {
        if (!IsStandingOnlyOnOneWay || Mathf.Abs(_oneWaySnap) <= 0.0001f)
        {
            return;
        }

        if (Mathf.Abs(_oneWaySnap) > _activeGroundCheck + 0.05f)
        {
            return;
        }

        Vector2 position = _body.position;
        position.y -= _oneWaySnap;
        _body.position = position;
    }

    private static RaycastHit2D Cast(Bounds bounds, Vector2 direction, float distance, Vector2 size, int layerMask)
    {
        return Physics2D.BoxCast(
            bounds.center,
            size,
            0f,
            direction,
            distance + (direction.x != 0f ? bounds.extents.x : bounds.extents.y),
            layerMask);
    }

    private int CastAll(Bounds bounds, Vector2 direction, float distance, Vector2 size, int layerMask)
    {
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(layerMask);
        filter.useTriggers = false;
        return Physics2D.BoxCast(
            bounds.center,
            size,
            0f,
            direction,
            filter,
            _castHits,
            distance + (direction.x != 0f ? bounds.extents.x : bounds.extents.y));
    }
}
