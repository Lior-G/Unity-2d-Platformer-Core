using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Orthographic follow camera. Replaces the old Corgi CameraController:
/// look-ahead, damping, speed zoom, pixel perfect, look up/down, shake, and optional level bounds.
/// An active Cinematic Zone applies its child Cinematic Zone Camera settings.
/// </summary>
[AddComponentMenu("Camera/Camera Controller")]
[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(-150)]
public class CameraController : MonoBehaviour
{
    public static CameraController Instance { get; private set; }

    [Header("Follow")]
    [Tooltip("If true, the camera follows the current target each LateUpdate.")]
    [SerializeField] private bool _followPlayer = true;
    [Tooltip("If true, the camera follows on X.")]
    [SerializeField] private bool _followHorizontal = true;
    [Tooltip("If true, the camera follows on Y.")]
    [SerializeField] private bool _followVertical = true;
    [Tooltip("If true, the camera finds the first Character in the scene when no target is assigned.")]
    [SerializeField] private bool _assignCameraOnSpawn = true;
    [Tooltip("Optional follow target. Leave empty to find the spawned Character automatically.")]
    [SerializeField] private Transform _target;

    [Header("Distances")]
    [Tooltip("How far ahead of the player the camera sits while moving. The old Demo camera used 3.")]
    [SerializeField] private float _horizontalLookDistance = 3f;
    [Tooltip("Offset applied to the follow position at all times.")]
    [SerializeField] private Vector3 _cameraOffset;
    [Tooltip("Minimum horizontal move that updates look-ahead. Smaller moves let look-ahead ease back to center.")]
    [SerializeField] private float _lookAheadTrigger = 0.1f;
    [Tooltip("How far the camera moves up or down when looking up or down.")]
    [SerializeField] private float _manualUpDownLookDistance = 3f;

    [Header("Movement Speed")]
    [Tooltip("How quickly look-ahead returns to the player after movement stops. Higher is faster.")]
    [SerializeField] private float _resetSpeed = 0.5f;
    [Tooltip("SmoothDamp time for camera movement. Lower is faster. The old Demo camera used 0.3.")]
    [SerializeField] private float _cameraSpeed = 0.3f;

    [Header("Camera Zoom")]
    [Tooltip("If true, orthographic size grows as the character moves faster. Leave off to keep a fixed view size. Pixel Perfect also turns this off.")]
    [SerializeField] private bool _useSpeedZoom;
    [Tooltip("Fixed orthographic size while Speed Zoom is off. Also the size used when the character is still.")]
    [Range(1f, 20f)]
    [SerializeField] private float _minimumZoom = 5f;
    [Tooltip("Orthographic size at full zoom-out speed. Used only when Speed Zoom is on.")]
    [Range(1f, 20f)]
    [SerializeField] private float _maximumZoom = 10f;
    [Tooltip("SmoothDamp time for zoom. Lower is faster.")]
    [SerializeField] private float _zoomSpeed = 0.4f;
    [Tooltip("Horizontal speed that maps to Maximum Zoom. Corgi used 10.")]
    [SerializeField] private float _zoomFullSpeed = 10f;

    [Header("Pixel Perfect")]
    [Tooltip("If true, orthographic size is set from screen height, reference resolution, and pixels per unit. Zoom is disabled.")]
    [SerializeField] private bool _pixelPerfect;
    [Tooltip("Vertical resolution the art was authored for.")]
    [SerializeField] private int _referenceVerticalResolution = 768;
    [Tooltip("Pixels per unit used by the sprites.")]
    [SerializeField] private float _referencePixelsPerUnit = 32f;

    [Header("Level Bounds")]
    [Tooltip("If true, the camera stays inside LevelManager Level Bounds so the view does not leave the level.")]
    [SerializeField] private bool _confineToLevelBounds = true;
    [Tooltip("Fallback bounds center used only when no LevelManager is in the scene.")]
    [SerializeField] private Vector3 _levelBoundsCenter = new Vector3(0f, 4f, 0f);
    [Tooltip("Fallback bounds size used only when no LevelManager is in the scene.")]
    [SerializeField] private Vector3 _levelBoundsSize = new Vector3(40f, 20f, 10f);

    [Header("Respawn")]
    [Tooltip("If true, TeleportCameraToTarget snaps immediately. If false, the camera travels at Camera Speed.")]
    [SerializeField] private bool _instantRepositionCameraOnRespawn;

    public bool FollowsPlayer => EffectiveFollowPlayer;
    public Transform Target => _target;
    public bool InstantRepositionCameraOnRespawn => EffectiveInstantReposition;

    private Camera _camera;
    private CharacterMotor _targetMotor;
    private Vector3 _currentVelocity;
    private Vector3 _lookAheadPos;
    private Vector3 _lookDirectionModifier;
    private Vector3 _lastTargetPosition;
    private float _offsetZ;
    private float _currentZoom;
    private float _zoomVelocity;
    private float _shakeIntensity;
    private float _shakeDuration;
    private float _shakeDecay;
    private bool _initialized;
    private bool _duplicate;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            _duplicate = true;
            Destroy(gameObject);
            return;
        }

        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        _camera = GetComponent<Camera>();
        _currentZoom = _minimumZoom;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        if (_duplicate || Instance != this)
        {
            return;
        }

        Initialize();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (_duplicate || Instance != this)
        {
            return;
        }

        _target = null;
        _targetMotor = null;
        AssignTargetFromScene();
        if (_target != null)
        {
            TeleportCameraToTarget();
        }
    }

    private void LateUpdate()
    {
        if (_duplicate || Instance != this)
        {
            return;
        }

        if (!_initialized)
        {
            Initialize();
        }

        if (_assignCameraOnSpawn && _target == null)
        {
            AssignTargetFromScene();
        }

        if (!EffectiveFollowPlayer || _target == null)
        {
            return;
        }

        if (!_pixelPerfect)
        {
            if (EffectiveUseSpeedZoom)
            {
                Zoom();
            }
            else
            {
                ApplyFixedZoom();
            }
        }

        FollowTarget();
    }

    /// <summary>
    /// Assigns a new follow target and caches its motor when present.
    /// </summary>
    public void SetTarget(Transform newTarget)
    {
        _target = newTarget;
        _targetMotor = newTarget != null ? newTarget.GetComponent<CharacterMotor>() : null;
        if (_target != null)
        {
            _lastTargetPosition = _target.position;
            _offsetZ = transform.position.z - _target.position.z;
        }
    }

    /// <summary>
    /// Starts following the current target.
    /// </summary>
    public void StartFollowing()
    {
        _followPlayer = true;
    }

    /// <summary>
    /// Stops following. The camera stays where it is.
    /// </summary>
    public void StopFollowing()
    {
        _followPlayer = false;
    }

    /// <summary>
    /// Moves the camera up by Manual Up Down Look Distance.
    /// </summary>
    public void LookUp()
    {
        _lookDirectionModifier = Vector3.up * _manualUpDownLookDistance;
    }

    /// <summary>
    /// Moves the camera down by Manual Up Down Look Distance.
    /// </summary>
    public void LookDown()
    {
        _lookDirectionModifier = Vector3.down * _manualUpDownLookDistance;
    }

    /// <summary>
    /// Clears the look up/down offset.
    /// </summary>
    public void ResetLookUpDown()
    {
        _lookDirectionModifier = Vector3.zero;
    }

    /// <summary>
    /// Shakes the camera. Intensity, duration, and decay match the old Corgi Shake vector.
    /// </summary>
    public void Shake(Vector3 shakeParameters)
    {
        _shakeIntensity = shakeParameters.x;
        _shakeDuration = shakeParameters.y;
        _shakeDecay = shakeParameters.z;
    }

    /// <summary>
    /// Snaps the camera to the target plus look-ahead, look offset, and camera offset.
    /// </summary>
    public void TeleportCameraToTarget()
    {
        if (_target == null)
        {
            return;
        }

        transform.position = GetDesiredPosition();
        _currentVelocity = Vector3.zero;
    }

    /// <summary>
    /// Replaces the clamp box used when Confine To Level Bounds is on.
    /// </summary>
    public void SetLevelBounds(Vector3 center, Vector3 size)
    {
        _levelBoundsCenter = center;
        _levelBoundsSize = size;
    }

    private void Initialize()
    {
        if (_camera == null)
        {
            _camera = GetComponent<Camera>();
        }

        if (_assignCameraOnSpawn && _target == null)
        {
            AssignTargetFromScene();
        }

        if (_target != null)
        {
            SetTarget(_target);
        }

        transform.SetParent(null);

        if (_pixelPerfect)
        {
            MakeCameraPixelPerfect();
        }
        else
        {
            float startZoom = GetTargetFixedZoom();
            _camera.orthographicSize = startZoom;
            _currentZoom = startZoom;
        }

        if (_target != null)
        {
            TeleportCameraToTarget();
        }

        _initialized = true;
    }

    private void AssignTargetFromScene()
    {
        if (LevelManager.Instance != null && LevelManager.Instance.Player != null)
        {
            SetTarget(LevelManager.Instance.Player.transform);
            return;
        }

        Character character = FindAnyObjectByType<Character>();
        if (character != null)
        {
            SetTarget(character.transform);
        }
    }

    private void FollowTarget()
    {
        float xMoveDelta = (_target.position - _lastTargetPosition).x;
        if (Mathf.Abs(xMoveDelta) > _lookAheadTrigger)
        {
            _lookAheadPos = EffectiveLookDistance * Vector3.right * Mathf.Sign(xMoveDelta);
        }
        else
        {
            _lookAheadPos = Vector3.MoveTowards(_lookAheadPos, Vector3.zero, Time.deltaTime * _resetSpeed);
        }

        Vector3 desired = GetDesiredPosition();
        Vector3 next = Vector3.SmoothDamp(transform.position, desired, ref _currentVelocity, EffectiveCameraSpeed);

        if (!EffectiveFollowHorizontal)
        {
            next.x = transform.position.x;
        }

        if (!EffectiveFollowVertical)
        {
            next.y = transform.position.y;
        }

        next.z = desired.z;

        if (_shakeDuration > 0f)
        {
            next += (Vector3)(Random.insideUnitCircle * _shakeIntensity * _shakeDuration);
            _shakeDuration -= _shakeDecay * Time.deltaTime;
        }

        transform.position = next;
        _lastTargetPosition = _target.position;
    }

    private Vector3 GetDesiredPosition()
    {
        Vector3 desired = _target.position + _lookAheadPos + Vector3.forward * _offsetZ + _lookDirectionModifier + EffectiveCameraOffset;
        if (EffectiveConfine)
        {
            desired = ClampToLevelBounds(desired);
        }

        return desired;
    }

    private Vector3 ClampToLevelBounds(Vector3 position)
    {
        if (_camera == null)
        {
            return position;
        }

        Bounds bounds = GetLevelBounds();
        if (bounds.size == Vector3.zero)
        {
            return position;
        }
        float cameraHeight = _camera.orthographicSize * 2f;
        float cameraWidth = cameraHeight * _camera.aspect;

        float xMin = bounds.min.x + cameraWidth * 0.5f;
        float xMax = bounds.max.x - cameraWidth * 0.5f;
        float yMin = bounds.min.y + cameraHeight * 0.5f;
        float yMax = bounds.max.y - cameraHeight * 0.5f;

        if (bounds.size.x <= cameraWidth)
        {
            xMin = bounds.center.x;
            xMax = bounds.center.x;
        }

        if (bounds.size.y <= cameraHeight)
        {
            yMin = bounds.center.y;
            yMax = bounds.center.y;
        }

        position.x = Mathf.Clamp(position.x, xMin, xMax);
        position.y = Mathf.Clamp(position.y, yMin, yMax);
        return position;
    }

    private Bounds GetLevelBounds()
    {
        if (ActiveZoneCamera != null && ActiveZoneCamera.ConfineToZone && CinematicZone.ActiveZone != null)
        {
            return CinematicZone.ActiveZone.WorldBounds;
        }

        if (CinematicZone.ActiveZone != null && ActiveZoneCamera == null)
        {
            return CinematicZone.ActiveZone.WorldBounds;
        }

        if (LevelManager.Instance != null)
        {
            return LevelManager.Instance.LevelBounds;
        }

        return new Bounds(_levelBoundsCenter, _levelBoundsSize);
    }

    private float GetTargetFixedZoom()
    {
        if (ActiveZoneCamera != null && ActiveZoneCamera.OrthographicSize > 0f)
        {
            return ActiveZoneCamera.OrthographicSize;
        }

        if (CinematicZone.ActiveZone != null && CinematicZone.ActiveZone.OrthographicSize > 0f)
        {
            return CinematicZone.ActiveZone.OrthographicSize;
        }

        return _minimumZoom;
    }

    private void ApplyFixedZoom()
    {
        float targetZoom = GetTargetFixedZoom();
        _currentZoom = Mathf.SmoothDamp(_currentZoom, targetZoom, ref _zoomVelocity, EffectiveZoomSpeed);
        _camera.orthographicSize = _currentZoom;
    }

    private CinematicZoneCamera ActiveZoneCamera =>
        CinematicZone.ActiveZone != null ? CinematicZone.ActiveZone.ZoneCamera : null;

    private bool EffectiveFollowPlayer => ActiveZoneCamera != null ? ActiveZoneCamera.FollowsPlayer : _followPlayer;
    private bool EffectiveFollowHorizontal => ActiveZoneCamera != null ? ActiveZoneCamera.FollowHorizontal : _followHorizontal;
    private bool EffectiveFollowVertical => ActiveZoneCamera != null ? ActiveZoneCamera.FollowVertical : _followVertical;
    private float EffectiveLookDistance => ActiveZoneCamera != null ? ActiveZoneCamera.HorizontalLookDistance : _horizontalLookDistance;
    private Vector3 EffectiveCameraOffset => ActiveZoneCamera != null ? ActiveZoneCamera.CameraOffset : _cameraOffset;
    private float EffectiveCameraSpeed => ActiveZoneCamera != null ? ActiveZoneCamera.CameraSpeed : _cameraSpeed;
    private bool EffectiveUseSpeedZoom => ActiveZoneCamera != null ? ActiveZoneCamera.UseSpeedZoom : _useSpeedZoom;
    private float EffectiveZoomSpeed => ActiveZoneCamera != null ? ActiveZoneCamera.ZoomSpeed : _zoomSpeed;
    private bool EffectiveConfine => ActiveZoneCamera != null ? ActiveZoneCamera.ConfineToZone : _confineToLevelBounds;
    private bool EffectiveInstantReposition => ActiveZoneCamera != null ? ActiveZoneCamera.InstantRepositionCameraOnRespawn : _instantRepositionCameraOnRespawn;

    private void Zoom()
    {
        float characterSpeed = 0f;
        if (_targetMotor != null)
        {
            characterSpeed = Mathf.Abs(_targetMotor.Velocity.x);
        }

        float minimumZoom = GetTargetFixedZoom();
        float maximumZoom = ActiveZoneCamera != null ? ActiveZoneCamera.MaximumZoom : _maximumZoom;
        float zoomRange = maximumZoom - minimumZoom;
        float targetZoom = minimumZoom;
        if (_zoomFullSpeed > 0f)
        {
            targetZoom = (characterSpeed / _zoomFullSpeed) * zoomRange + minimumZoom;
        }

        targetZoom = Mathf.Clamp(targetZoom, Mathf.Min(minimumZoom, maximumZoom), Mathf.Max(minimumZoom, maximumZoom));
        _currentZoom = Mathf.SmoothDamp(_currentZoom, targetZoom, ref _zoomVelocity, EffectiveZoomSpeed);
        _camera.orthographicSize = _currentZoom;
    }

    private void MakeCameraPixelPerfect()
    {
        int screenHeight = Screen.height;
        float newOrthographicSize = (screenHeight / _referencePixelsPerUnit) * 0.5f;
        float referenceSize = (_referenceVerticalResolution / _referencePixelsPerUnit) * 0.5f;
        float rounder = Mathf.Max(1f, Mathf.Round(newOrthographicSize / referenceSize));
        newOrthographicSize /= rounder;

        QualitySettings.antiAliasing = 0;
        _camera.orthographicSize = newOrthographicSize;
    }

    private void OnDrawGizmosSelected()
    {
        if (!_confineToLevelBounds || LevelManager.Instance != null)
        {
            return;
        }

        Bounds bounds = GetLevelBounds();
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(bounds.center, bounds.size);
    }
}
