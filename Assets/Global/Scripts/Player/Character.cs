using UnityEngine;

/// <summary>
/// Player actor. Owns identity, facing, the Model child, and the Animator.
/// Movement abilities read this and ask the motor to move.
/// </summary>
[AddComponentMenu("Character/Character")]
[RequireComponent(typeof(CharacterMotor))]
public class Character : MonoBehaviour
{
    public enum FacingDirections
    {
        Left,
        Right
    }

    [Tooltip("Must match the gameplay input player id. The current template uses Player1.")]
    [SerializeField] private string _playerId = "Player1";
    [Tooltip("The direction this character faces when it first appears. Build sprites facing right when you can.")]
    [SerializeField] private FacingDirections _initialFacingDirection = FacingDirections.Right;
    [Tooltip("The Animator on the Model child. Leave empty to find it automatically.")]
    [SerializeField] private Animator _characterAnimator;
    [Tooltip("The visual child that flips when the character turns. Leave empty to use the Model child.")]
    [SerializeField] private GameObject _characterModel;
    [Tooltip("If true, the Model flips on X when the character changes facing direction.")]
    [SerializeField] private bool _flipModelOnDirectionChange = true;

    public string PlayerId => _playerId;
    public bool IsFacingRight { get; private set; }
    public Animator CharacterAnimator => _characterAnimator;
    public GameObject CharacterModel => _characterModel;
    public CharacterMotor Motor { get; private set; }

    private void Awake()
    {
        Motor = GetComponent<CharacterMotor>();
        BindModelAndAnimator();
        Face(_initialFacingDirection);
    }

    private void Update()
    {
        UpdateAnimator();
    }

    /// <summary>
    /// Turns the character to face left or right.
    /// </summary>
    public void Face(FacingDirections direction)
    {
        bool faceRight = direction == FacingDirections.Right;
        if (IsFacingRight == faceRight && ModelFaces(faceRight))
        {
            return;
        }

        IsFacingRight = faceRight;
        ApplyModelFacing();
    }

    /// <summary>
    /// Flips the character to the opposite facing direction.
    /// </summary>
    public void Flip()
    {
        Face(IsFacingRight ? FacingDirections.Left : FacingDirections.Right);
    }

    private void BindModelAndAnimator()
    {
        if (_characterModel == null)
        {
            Transform found = transform.Find("Model");
            _characterModel = found != null ? found.gameObject : gameObject;
        }

        if (_characterAnimator == null && _characterModel != null)
        {
            _characterAnimator = _characterModel.GetComponent<Animator>();
        }
    }

    private void ApplyModelFacing()
    {
        if (!_flipModelOnDirectionChange || _characterModel == null)
        {
            return;
        }

        Vector3 scale = _characterModel.transform.localScale;
        scale.x = IsFacingRight ? Mathf.Abs(scale.x) : -Mathf.Abs(scale.x);
        _characterModel.transform.localScale = scale;
    }

    private bool ModelFaces(bool faceRight)
    {
        if (_characterModel == null)
        {
            return true;
        }

        return faceRight ? _characterModel.transform.localScale.x >= 0f : _characterModel.transform.localScale.x < 0f;
    }

    private void UpdateAnimator()
    {
        if (_characterAnimator == null || Motor == null)
        {
            return;
        }

        Vector2 velocity = Motor.Velocity;
        bool idle = Motor.IsGrounded && Mathf.Abs(velocity.x) <= 0.01f;
        _characterAnimator.SetBool("Alive", true);
        _characterAnimator.SetBool("Grounded", Motor.IsGrounded);
        _characterAnimator.SetBool("Idle", idle);
        _characterAnimator.SetFloat("xSpeed", velocity.x);
        _characterAnimator.SetFloat("ySpeed", velocity.y);
        _characterAnimator.SetBool("FacingRight", IsFacingRight);
        _characterAnimator.SetBool("CollidingLeft", Motor.IsCollidingLeft);
        _characterAnimator.SetBool("CollidingRight", Motor.IsCollidingRight);
    }
}
