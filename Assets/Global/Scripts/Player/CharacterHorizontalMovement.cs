using UnityEngine;

/// <summary>
/// Left and right walk. Reads Player1_Horizontal, flips the character, and asks the motor to move.
/// </summary>
[AddComponentMenu("Character/Abilities/Character Horizontal Movement")]
[RequireComponent(typeof(Character))]
[RequireComponent(typeof(CharacterMotor))]
[DefaultExecutionOrder(-20)]
public class CharacterHorizontalMovement : MonoBehaviour
{
    [Tooltip("The speed of the character when it is walking.")]
    [SerializeField] private float _walkSpeed = 2f;
    [Tooltip("If true, horizontal move comes from Player1_Horizontal. If false, another script must set the move value.")]
    [SerializeField] private bool _readInput = true;
    [Tooltip("The threshold after which input is considered. Usually 0.1 to ignore small joystick noise.")]
    [SerializeField] private float _inputThreshold = 0.1f;
    [Tooltip("How much air control the player has. 1 is full control, 0 keeps the last grounded direction.")]
    [Range(0f, 1f)]
    [SerializeField] private float _airControl = 1f;
    [Tooltip("If true, the character automatically flips to face its movement direction.")]
    [SerializeField] private bool _flipCharacterToFaceDirection = true;
    [Tooltip("If true, the character can flip while airborne.")]
    [SerializeField] private bool _allowFlipInTheAir = true;
    [Tooltip("If true, walking stops when the character is colliding with a wall in the move direction.")]
    [SerializeField] private bool _stopWalkingWhenCollidingWithAWall = true;
    [Tooltip("How quickly horizontal speed reaches the target while grounded.")]
    [SerializeField] private float _groundAcceleration = 20f;
    [Tooltip("How quickly horizontal speed reaches the target while airborne.")]
    [SerializeField] private float _airAcceleration = 5f;

    public float WalkSpeed => _walkSpeed;
    public float MovementSpeed { get; private set; }
    public bool IsRunning { get; set; }

    private Character _character;
    private CharacterMotor _motor;
    private float _horizontalInput;
    private float _lastGroundedInput;
    private float _horizontalForce;

    private void Awake()
    {
        _character = GetComponent<Character>();
        _motor = GetComponent<CharacterMotor>();
        MovementSpeed = _walkSpeed;
    }

    /// <summary>
    /// Changes the current horizontal speed. Run uses this to switch from walk to run.
    /// </summary>
    public void SetMovementSpeed(float speed)
    {
        MovementSpeed = speed;
    }

    /// <summary>
    /// Restores the walk speed.
    /// </summary>
    public void ResetMovementSpeed()
    {
        MovementSpeed = _walkSpeed;
        IsRunning = false;
    }

    private void Update()
    {
        ReadHorizontalInput();
        HandleFacing();
        UpdateAnimator();
    }

    private void FixedUpdate()
    {
        HandleHorizontalMovement();
    }

    private void ReadHorizontalInput()
    {
        if (!_readInput)
        {
            return;
        }

        float input = ReadGameplayHorizontal();
        if (_airControl < 1f && !_motor.IsGrounded)
        {
            _horizontalInput = Mathf.Lerp(_lastGroundedInput, input, _airControl);
        }
        else
        {
            _horizontalInput = input;
        }
    }

    private void HandleFacing()
    {
        if (!_flipCharacterToFaceDirection)
        {
            return;
        }

        if (!_motor.IsGrounded && !_allowFlipInTheAir)
        {
            return;
        }

        if (_horizontalInput > _inputThreshold && _character.FacingDirection != Direction.Right)
        {
            _character.Face(Direction.Right);
        }
        else if (_horizontalInput < -_inputThreshold && _character.FacingDirection != Direction.Left)
        {
            _character.Face(Direction.Left);
        }
    }

    private void HandleHorizontalMovement()
    {
        float normalized = Mathf.Abs(_horizontalInput) > _inputThreshold ? _horizontalInput : 0f;

        if (_stopWalkingWhenCollidingWithAWall)
        {
            if (normalized < 0f && _motor.IsCollidingLeft)
            {
                normalized = 0f;
            }
            else if (normalized > 0f && _motor.IsCollidingRight)
            {
                normalized = 0f;
            }
        }

        float targetSpeed = normalized * MovementSpeed;
        float acceleration = _motor.IsGrounded ? _groundAcceleration : _airAcceleration;
        _horizontalForce = Mathf.Lerp(_motor.Velocity.x, targetSpeed, Time.fixedDeltaTime * acceleration);
        _motor.SetHorizontalForce(_horizontalForce);

        if (_motor.IsGrounded)
        {
            _lastGroundedInput = _horizontalInput;
        }
    }

    private void UpdateAnimator()
    {
        Animator animator = _character.CharacterAnimator;
        if (animator == null)
        {
            return;
        }

        bool moving = Mathf.Abs(_horizontalForce) > _inputThreshold;
        bool walking = _motor.IsGrounded && moving && !IsRunning;
        animator.SetBool("Walking", walking);
        animator.SetBool("Running", _motor.IsGrounded && moving && IsRunning);
        animator.SetFloat("Speed", Mathf.Abs(_horizontalForce));
    }

    private static float ReadGameplayHorizontal()
    {
        GameplayInput input = GameplayInput.Instance;
        if (input == null)
        {
            input = FindAnyObjectByType<GameplayInput>();
        }

        return input != null ? input.Horizontal : 0f;
    }
}
