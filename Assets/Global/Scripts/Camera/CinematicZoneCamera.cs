using UnityEngine;

/// <summary>
/// Per-room camera settings. This is the local stand-in for the Corgi child CinemachineCamera.
/// It does not render. The scene Camera Controller reads these values while the parent zone is active.
/// </summary>
[AddComponentMenu("Camera/Cinematic Zone Camera")]
public class CinematicZoneCamera : MonoBehaviour
{
    [Header("Follow")]
    [Tooltip("If true, the scene camera follows the player while this zone is active.")]
    [SerializeField] private bool _followPlayer = true;
    [Tooltip("If true, the camera follows on X.")]
    [SerializeField] private bool _followHorizontal = true;
    [Tooltip("If true, the camera follows on Y.")]
    [SerializeField] private bool _followVertical = true;
    [Tooltip("How far ahead of the player the camera sits while moving.")]
    [SerializeField] private float _horizontalLookDistance = 3f;
    [Tooltip("Offset applied to the follow position at all times.")]
    [SerializeField] private Vector3 _cameraOffset;
    [Tooltip("SmoothDamp time for camera movement. Lower is faster.")]
    [SerializeField] private float _cameraSpeed = 0.3f;

    [Header("Zoom")]
    [Tooltip("Orthographic size used while this zone is active. Default is 5. Smaller zooms in, larger zooms out.")]
    [SerializeField] private float _orthographicSize = 5f;
    [Tooltip("If true, orthographic size grows as the character moves faster.")]
    [SerializeField] private bool _useSpeedZoom;
    [Tooltip("Orthographic size at full zoom-out speed. Used only when Speed Zoom is on.")]
    [SerializeField] private float _maximumZoom = 10f;
    [Tooltip("SmoothDamp time for zoom. Lower is faster.")]
    [SerializeField] private float _zoomSpeed = 0.4f;

    [Header("Confiner")]
    [Tooltip("If true, the camera stays inside the parent zone box.")]
    [SerializeField] private bool _confineToZone = true;

    [Header("Respawn")]
    [Tooltip("If true, the camera snaps to the player on respawn. If false, it travels at Camera Speed.")]
    [SerializeField] private bool _instantRepositionCameraOnRespawn;

    public bool FollowsPlayer => _followPlayer;
    public bool FollowHorizontal => _followHorizontal;
    public bool FollowVertical => _followVertical;
    public float HorizontalLookDistance => _horizontalLookDistance;
    public Vector3 CameraOffset => _cameraOffset;
    public float CameraSpeed => _cameraSpeed;
    public float OrthographicSize => _orthographicSize;
    public bool UseSpeedZoom => _useSpeedZoom;
    public float MaximumZoom => _maximumZoom;
    public float ZoomSpeed => _zoomSpeed;
    public bool ConfineToZone => _confineToZone;
    public bool InstantRepositionCameraOnRespawn => _instantRepositionCameraOnRespawn;
}
