using UnityEngine;

/// <summary>
/// Single jump with optional variable height. Reads Player1_Jump and asks the motor to rise.
/// Down + Jump drops through the one-way platform the character is standing on.
/// </summary>
[AddComponentMenu("Character/Abilities/Character Jump")]
[RequireComponent(typeof(Character))]
[RequireComponent(typeof(CharacterMotor))]
[DefaultExecutionOrder(-22)]
public class CharacterJump : MonoBehaviour
{
    [Header("Jump")]
    [Tooltip("How many jumps the character can make before touching the ground again.")]
    [SerializeField] private int _numberOfJumps = 1;
    [Tooltip("How high the character can jump.")]
    [SerializeField] private float _jumpHeight = 3.025f;
    [Tooltip("If true, Down + Jump drops through the one-way platform the character is standing on.")]
    [SerializeField] private bool _canJumpDownOneWayPlatforms = true;

    [Header("Proportional Jump")]
    [Tooltip("If true, releasing jump early cuts the rise so a tap is a shorter hop.")]
    [SerializeField] private bool _jumpIsProportionalToThePressTime = true;
    [Tooltip("Shortest time the character stays rising after a jump before a release can cut it.")]
    [SerializeField] private float _jumpMinimumAirTime = 0.1f;
    [Tooltip("How strongly a released jump is cut. 2 halves the remaining upward speed. 0 stops the rise.")]
    [SerializeField] private float _jumpReleaseForceFactor = 2f;

    [Header("Quality of Life")]
    [Tooltip("Time after leaving the ground during which a jump is still allowed.")]
    [SerializeField] private float _coyoteTime;
    [Tooltip("Time before landing during which a jump press is remembered.")]
    [SerializeField] private float _inputBufferDuration;

    [Header("One Way Platforms")]
    [Tooltip("How long the current one-way platform stays passable after dropping through.")]
    [SerializeField] private float _oneWayPlatformsJumpCollisionOffDuration = 0.3f;
    [Tooltip("How far down the stick or keys must go before Down + Jump drops through.")]
    [SerializeField] private float _downInputThreshold = 0.1f;

    public int NumberOfJumpsLeft { get; private set; }
    public bool IsJumping { get; private set; }

    private CharacterMotor _motor;
    private float _jumpButtonPressTime;
    private float _lastJumpAt = -10f;
    private float _lastTimeGrounded = -10f;
    private float _lastJumpPressedAt = -10f;
    private bool _jumpButtonReleased;
    private bool _wasGrounded;
    private bool _droppingFromOneWayPlatform;

    private void Awake()
    {
        _motor = GetComponent<CharacterMotor>();
        NumberOfJumpsLeft = _numberOfJumps;
    }

    private void Update()
    {
        HandleInput();
        UpdateJumpCut();
    }

    private void HandleInput()
    {
        GameplayInput input = FindInput();
        bool grounded = _motor.IsGrounded;

        if (grounded)
        {
            _lastTimeGrounded = Time.time;
            if (!_wasGrounded || Time.time - _lastJumpAt > _jumpMinimumAirTime)
            {
                NumberOfJumpsLeft = _numberOfJumps;
                IsJumping = false;
            }
        }

        // Corgi clears this flag when jump is released, but the drop itself keeps going until the body is clear.
        if (_droppingFromOneWayPlatform && (input == null || input.Vertical > -_downInputThreshold || input.JumpReleased))
        {
            _droppingFromOneWayPlatform = false;
        }

        if (input != null && input.JumpPressed)
        {
            _lastJumpPressedAt = Time.time;
            if (!TryDropFromOneWayPlatform(input))
            {
                TryJump();
            }
        }

        if (_inputBufferDuration > 0f && grounded && !_wasGrounded)
        {
            if (Time.time - _lastJumpPressedAt <= _inputBufferDuration && Time.time - _lastJumpAt > _inputBufferDuration)
            {
                NumberOfJumpsLeft = _numberOfJumps;
                TryJump();
            }
        }

        if (input != null && input.JumpReleased)
        {
            _jumpButtonReleased = true;
        }

        _wasGrounded = grounded;
    }

    private bool TryDropFromOneWayPlatform(GameplayInput input)
    {
        if (!_canJumpDownOneWayPlatforms || _droppingFromOneWayPlatform)
        {
            return false;
        }

        if (!_motor.IsGrounded || !_motor.IsStandingOnlyOnOneWay)
        {
            return false;
        }

        if (input.Vertical >= -_downInputThreshold)
        {
            return false;
        }

        _droppingFromOneWayPlatform = true;
        IsJumping = false;
        _motor.DropThroughOneWayPlatforms(_oneWayPlatformsJumpCollisionOffDuration);
        return true;
    }

    private void TryJump()
    {
        if (!CanJump())
        {
            return;
        }

        NumberOfJumpsLeft--;
        _lastJumpAt = Time.time;
        _jumpButtonPressTime = Time.time;
        _jumpButtonReleased = false;
        IsJumping = true;

        float jumpForce = Mathf.Sqrt(2f * _jumpHeight * Mathf.Abs(_motor.Gravity));
        _motor.SetVerticalForce(jumpForce);
    }

    private bool CanJump()
    {
        if (_numberOfJumps <= 0 || NumberOfJumpsLeft <= 0)
        {
            return false;
        }

        if (_motor.IsCollidingAbove)
        {
            return false;
        }

        if (_motor.IsGrounded)
        {
            return true;
        }

        return _coyoteTime > 0f && Time.time - _lastTimeGrounded <= _coyoteTime && Time.time - _lastJumpAt > _coyoteTime;
    }

    private void UpdateJumpCut()
    {
        if (_motor.IsDroppingThroughOneWay)
        {
            return;
        }

        if (!_jumpIsProportionalToThePressTime || !_jumpButtonReleased || _jumpButtonPressTime <= 0f)
        {
            return;
        }

        if (Time.time - _jumpButtonPressTime < _jumpMinimumAirTime)
        {
            return;
        }

        if (_motor.Velocity.y <= Mathf.Sqrt(Mathf.Abs(_motor.Gravity)))
        {
            return;
        }

        _jumpButtonReleased = false;
        _jumpButtonPressTime = 0f;

        if (_jumpReleaseForceFactor == 0f)
        {
            _motor.SetVerticalForce(0f);
        }
        else
        {
            _motor.AddVerticalForce(-_motor.Velocity.y / _jumpReleaseForceFactor);
        }
    }

    private static GameplayInput FindInput()
    {
        if (GameplayInput.Instance != null)
        {
            return GameplayInput.Instance;
        }

        return FindAnyObjectByType<GameplayInput>();
    }
}
