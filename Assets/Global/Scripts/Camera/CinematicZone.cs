using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Trigger volume that activates a child Cinematic Zone Camera.
/// Entering the zone confines the follow camera to this room and applies that child camera's settings.
/// Replaces the old Corgi Cinemachine Zone.
/// </summary>
[AddComponentMenu("Camera/Cinematic Zone")]
[RequireComponent(typeof(BoxCollider2D))]
[ExecuteAlways]
public class CinematicZone : MonoBehaviour
{
    private const string BackgroundChildName = "Zone Background";

    [Header("Camera")]
    [Tooltip("If true, this zone is the active camera room when the scene starts. Use this on the first zone.")]
    [SerializeField] private bool _cameraStartsActive;
    [Tooltip("Child camera settings used while this zone is active. Leave empty to use the first Cinematic Zone Camera in children.")]
    [SerializeField] private CinematicZoneCamera _zoneCamera;

    [Header("Collisions")]
    [Tooltip("Layers that can activate this zone. Player is layer 9.")]
    [SerializeField] private LayerMask _triggerMask = 1 << 9;
    [Tooltip("If true, only a Character can activate this zone.")]
    [SerializeField] private bool _requiresPlayerCharacter = true;

    [Header("State")]
    [Tooltip("True while this zone is the active camera room.")]
    [SerializeField] private bool _currentRoom;
    [Tooltip("True after the player has entered this zone at least once.")]
    [SerializeField] private bool _roomVisited;

    [Header("Events")]
    [Tooltip("Runs the first time the player enters this zone.")]
    [SerializeField] private UnityEvent _onEnterZoneForTheFirstTime;
    [Tooltip("Runs each time the player enters this zone.")]
    [SerializeField] private UnityEvent _onEnterZone;
    [Tooltip("Runs when the player leaves this zone.")]
    [SerializeField] private UnityEvent _onExitZone;

    [Header("Activation")]
    [Tooltip("Objects enabled while this zone is active, and disabled when the player leaves.")]
    [SerializeField] private List<GameObject> _activationList = new List<GameObject>();

    [Header("Debug")]
    [Tooltip("If true, Scene view draws a filled box for this zone.")]
    [SerializeField] private bool _drawGizmos = true;
    [Tooltip("Fill color for the Scene gizmo and the semi-transparent background.")]
    [SerializeField] private Color _gizmosColor = new Color(0.2f, 0.6f, 0.6f, 0.2f);
    [Tooltip("If true, a semi-transparent quad is drawn behind the level so the zone is visible in Game view.")]
    [SerializeField] private bool _showBackground = true;

    public static CinematicZone ActiveZone { get; private set; }

    public CinematicZoneCamera ZoneCamera => _zoneCamera;
    public bool CurrentRoom => _currentRoom;
    public bool RoomVisited => _roomVisited;
    public float OrthographicSize => _zoneCamera != null ? _zoneCamera.OrthographicSize : 5f;
    public Bounds WorldBounds => _collider != null ? _collider.bounds : new Bounds(transform.position, Vector3.zero);

    private BoxCollider2D _collider;
    private SpriteRenderer _backgroundRenderer;
    private static Sprite _backgroundSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        ActiveZone = null;
        _backgroundSprite = null;
    }

    private void OnEnable()
    {
        CacheCollider();
        CacheZoneCamera();
        RefreshBackground();
        if (Application.isPlaying && _cameraStartsActive)
        {
            Activate();
        }
    }

    private void Start()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        if (_cameraStartsActive || ContainsPlayer())
        {
            Activate();
        }
        else
        {
            SetActivationListActive(false);
        }
    }

    private void OnDisable()
    {
        if (ActiveZone == this)
        {
            CinematicZone nextZone = FindZoneContainingPlayer(this);
            ActiveZone = nextZone;
            if (nextZone != null)
            {
                nextZone.Activate();
            }
        }
    }

    private void OnValidate()
    {
        CacheCollider();
        CacheZoneCamera();
        if (_collider != null)
        {
            _collider.isTrigger = true;
        }

        RefreshBackground();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsPlayerCollider(other))
        {
            return;
        }

        Activate();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!IsPlayerCollider(other) || ActiveZone != this)
        {
            return;
        }

        Deactivate();
        CinematicZone nextZone = FindZoneContainingPlayer(this);
        if (nextZone != null)
        {
            nextZone.Activate();
        }
        else
        {
            ActiveZone = null;
        }
    }

    private void OnDrawGizmos()
    {
        if (!_drawGizmos)
        {
            return;
        }

        CacheCollider();
        if (_collider == null)
        {
            return;
        }

        Gizmos.color = _gizmosColor;
        Gizmos.DrawCube(_collider.bounds.center, _collider.bounds.size);
        Gizmos.color = new Color(_gizmosColor.r, _gizmosColor.g, _gizmosColor.b, 0.9f);
        Gizmos.DrawWireCube(_collider.bounds.center, _collider.bounds.size);
    }

    private void Activate()
    {
        CacheZoneCamera();
        ActiveZone = this;
        _currentRoom = true;

        if (!_roomVisited)
        {
            _roomVisited = true;
            _onEnterZoneForTheFirstTime?.Invoke();
        }

        _onEnterZone?.Invoke();
        SetActivationListActive(true);
    }

    private void Deactivate()
    {
        _currentRoom = false;
        _onExitZone?.Invoke();
        SetActivationListActive(false);
    }

    private void CacheCollider()
    {
        if (_collider == null)
        {
            _collider = GetComponent<BoxCollider2D>();
        }
    }

    private void CacheZoneCamera()
    {
        if (_zoneCamera == null)
        {
            _zoneCamera = GetComponentInChildren<CinematicZoneCamera>();
        }
    }

    private bool IsPlayerCollider(Collider2D other)
    {
        if (other == null)
        {
            return false;
        }

        if (((1 << other.gameObject.layer) & _triggerMask) == 0)
        {
            return false;
        }

        if (!_requiresPlayerCharacter)
        {
            return true;
        }

        return other.GetComponentInParent<Character>() != null;
    }

    private bool ContainsPlayer()
    {
        CacheCollider();
        if (_collider == null)
        {
            return false;
        }

        Character player = FindPlayer();
        if (player == null)
        {
            return false;
        }

        return _collider.bounds.Contains(player.transform.position);
    }

    private static CinematicZone FindZoneContainingPlayer(CinematicZone exclude = null)
    {
        Character player = FindPlayer();
        if (player == null)
        {
            return null;
        }

        CinematicZone[] zones = FindObjectsByType<CinematicZone>(FindObjectsSortMode.None);
        foreach (CinematicZone zone in zones)
        {
            if (zone != null && zone != exclude && zone.isActiveAndEnabled && zone.ContainsPoint(player.transform.position))
            {
                return zone;
            }
        }

        return null;
    }

    private bool ContainsPoint(Vector3 point)
    {
        CacheCollider();
        return _collider != null && _collider.bounds.Contains(point);
    }

    private static Character FindPlayer()
    {
        if (LevelManager.Instance != null && LevelManager.Instance.Player != null)
        {
            return LevelManager.Instance.Player;
        }

        return FindAnyObjectByType<Character>();
    }

    private void SetActivationListActive(bool active)
    {
        if (_activationList == null)
        {
            return;
        }

        foreach (GameObject item in _activationList)
        {
            if (item != null)
            {
                item.SetActive(active);
            }
        }
    }

    private void RefreshBackground()
    {
        CacheCollider();
        Transform existing = transform.Find(BackgroundChildName);
        if (!_showBackground || _collider == null)
        {
            if (existing != null)
            {
                existing.gameObject.SetActive(false);
            }

            return;
        }

        if (existing == null)
        {
            GameObject background = new GameObject(BackgroundChildName);
            background.transform.SetParent(transform, false);
            background.hideFlags = HideFlags.DontSave;
            _backgroundRenderer = background.AddComponent<SpriteRenderer>();
        }
        else
        {
            existing.gameObject.SetActive(true);
            existing.gameObject.hideFlags = HideFlags.DontSave;
            _backgroundRenderer = existing.GetComponent<SpriteRenderer>();
            if (_backgroundRenderer == null)
            {
                _backgroundRenderer = existing.gameObject.AddComponent<SpriteRenderer>();
            }
        }

        _backgroundRenderer.sprite = GetBackgroundSprite();
        _backgroundRenderer.color = _gizmosColor;
        _backgroundRenderer.sortingLayerName = "Background";
        _backgroundRenderer.sortingOrder = -20;

        Vector3 size = _collider.bounds.size;
        _backgroundRenderer.transform.position = new Vector3(_collider.bounds.center.x, _collider.bounds.center.y, 1f);
        _backgroundRenderer.transform.rotation = Quaternion.identity;
        _backgroundRenderer.transform.localScale = new Vector3(size.x, size.y, 1f);
    }

    private static Sprite GetBackgroundSprite()
    {
        if (_backgroundSprite != null)
        {
            return _backgroundSprite;
        }

        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        texture.hideFlags = HideFlags.HideAndDontSave;
        _backgroundSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        _backgroundSprite.hideFlags = HideFlags.HideAndDontSave;
        return _backgroundSprite;
    }
}
