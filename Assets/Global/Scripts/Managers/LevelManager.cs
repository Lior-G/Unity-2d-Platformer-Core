using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>
/// Spawns the player at the start Checkpoint when the level loads.
/// Owns the live player reference and the yellow Level Bounds box that constrains the camera.
/// Honors a checkpoint stored by GameManager when arriving from another room.
/// </summary>
[AddComponentMenu("Managers/Level Manager")]
[DefaultExecutionOrder(-50)]
public class LevelManager : MonoBehaviour
{
    public enum BoundsModes
    {
        TwoD,
        ThreeD
    }

    [Serializable]
    public struct PointOfEntry
    {
        [Tooltip("Name used by doors to pick this entry point.")]
        public string Name;
        [Tooltip("World position where the player appears when entering through this point.")]
        public Transform Position;
    }

    [Header("Actions")]
    [Tooltip("Runs when this level becomes active.")]
    [SerializeField] private UnityEvent _onEnter;
    [Tooltip("Runs when this level is left.")]
    [SerializeField] private UnityEvent _onExit;

    [Header("Instantiate Characters")]
    [Tooltip("The list of player prefabs to instantiate.")]
    [SerializeField] private Character[] _playerPrefabs;
    [Tooltip("Should the player IDs be auto attributed. Usually yes.")]
    [SerializeField] private bool _autoAttributePlayerIDs = true;
    [Tooltip("Parent for the spawned player. Leave empty to use the Player child under TemplateWorld.")]
    [SerializeField] private Transform _playerParent;

    [Header("Characters already in the scene")]
    [Tooltip("Characters already present in the scene. If this list is filled, Player Prefabs are ignored.")]
    [SerializeField] private List<Character> _sceneCharacters = new List<Character>();

    [Header("Checkpoints")]
    [Tooltip("A checkpoint to use to force the character to spawn at while testing.")]
    [SerializeField] private Checkpoint _debugSpawn;
    [Tooltip("Checkpoint used when Play starts. Leave empty to find Start Checkpoint Id in the scene.")]
    [SerializeField] private Checkpoint _startCheckpoint;
    [Tooltip("Id of the start Checkpoint when Start Checkpoint is empty. DemoLevel uses Start.")]
    [SerializeField] private string _startCheckpointId = "Start";
    [Tooltip("The current checkpoint.")]
    [SerializeField] private Checkpoint _currentCheckpoint;

    [Header("Points of Entry")]
    [Tooltip("Named entry points used when arriving from another room.")]
    [SerializeField] private List<PointOfEntry> _pointsOfEntry = new List<PointOfEntry>();

    [Header("Level Bounds")]
    [Tooltip("Whether to use a 3D or 2D bounds box. DemoLevel uses Two D.")]
    [SerializeField] private BoundsModes _boundsMode = BoundsModes.TwoD;
    [Tooltip("The level limits. The camera stays inside this box. DemoLevel uses Center Y 4 and Extent 20, 10, 5.")]
    [SerializeField] private Bounds _levelBounds = new Bounds(new Vector3(0f, 4f, 0f), new Vector3(40f, 20f, 10f));

    public static LevelManager Instance { get; private set; }

    public Character Player { get; private set; }
    public Character PlayerPrefab => GetPlayerPrefab();
    public Checkpoint CurrentCheckpoint => _currentCheckpoint;
    public Bounds LevelBounds => _levelBounds;
    public BoundsModes BoundsMode => _boundsMode;
    public IReadOnlyList<PointOfEntry> PointsOfEntry => _pointsOfEntry;

    private void Awake()
    {
        Instance = this;
        SpawnPlayer();
    }

    private void OnEnable()
    {
        if (Application.isPlaying)
        {
            _onEnter?.Invoke();
        }
    }

    private void OnDisable()
    {
        if (Application.isPlaying)
        {
            _onExit?.Invoke();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            _currentCheckpoint = _debugSpawn != null ? _debugSpawn : _startCheckpoint;
        }
    }

    /// <summary>
    /// Instantiates the player prefab and places it at the chosen Checkpoint.
    /// </summary>
    public void SpawnPlayer()
    {
        if (Player != null)
        {
            return;
        }

        Checkpoint spawnPoint = ResolveSpawnCheckpoint();
        if (spawnPoint == null)
        {
            Debug.LogError("LevelManager could not find a start Checkpoint.");
            return;
        }

        Character player = ResolvePlayer();
        if (player == null)
        {
            return;
        }

        Player = player;
        _currentCheckpoint = spawnPoint;
        PlacePlayer(Player, spawnPoint.transform.position);
        Player.Face(ResolveFacing(spawnPoint));
        BindCamera();
    }

    /// <summary>
    /// Loads another scene by name.
    /// </summary>
    public void GotoLevel(string levelName)
    {
        if (string.IsNullOrEmpty(levelName))
        {
            Debug.LogWarning("LevelManager cannot load an empty level name.");
            return;
        }

        SceneManager.LoadScene(levelName);
    }

    /// <summary>
    /// Replaces the level bounds used by the camera clamp and the Scene view box.
    /// </summary>
    public void SetLevelBounds(Bounds bounds)
    {
        _levelBounds = bounds;
    }

    private Character ResolvePlayer()
    {
        if (_sceneCharacters != null && _sceneCharacters.Count > 0 && _sceneCharacters[0] != null)
        {
            return _sceneCharacters[0];
        }

        Character prefab = GetPlayerPrefab();
        if (prefab == null)
        {
            prefab = PlayerPrefabFromGameManager();
        }

        if (prefab == null)
        {
            Debug.LogError("LevelManager is missing the player prefab.");
            return null;
        }

        Transform parent = ResolvePlayerParent();
        Character instance = Instantiate(prefab, Vector3.zero, Quaternion.identity, parent);
        instance.name = prefab.name;

        if (_autoAttributePlayerIDs && string.IsNullOrEmpty(instance.PlayerId))
        {
            Debug.LogWarning("LevelManager spawned a player with an empty Player Id.");
        }

        return instance;
    }

    private Character GetPlayerPrefab()
    {
        if (_playerPrefabs == null)
        {
            return null;
        }

        foreach (Character prefab in _playerPrefabs)
        {
            if (prefab != null)
            {
                return prefab;
            }
        }

        return null;
    }

    private static Character PlayerPrefabFromGameManager()
    {
        if (GameManager.Instance == null)
        {
            return null;
        }

        CheckpointEntry entry = GameManager.Instance.GetCheckpointData(SceneManager.GetActiveScene().name);
        if (entry == null || entry.PlayerPrefab == null)
        {
            return null;
        }

        return entry.PlayerPrefab.GetComponent<Character>();
    }

    private Checkpoint ResolveSpawnCheckpoint()
    {
        if (_debugSpawn != null)
        {
            return _debugSpawn;
        }

        Checkpoint stored = FindStoredCheckpoint();
        if (stored != null)
        {
            return stored;
        }

        if (_startCheckpoint != null)
        {
            return _startCheckpoint;
        }

        return FindCheckpoint(_startCheckpointId);
    }

    private Checkpoint FindStoredCheckpoint()
    {
        if (GameManager.Instance == null)
        {
            return null;
        }

        CheckpointEntry entry = GameManager.Instance.GetCheckpointData(SceneManager.GetActiveScene().name);
        if (entry == null || string.IsNullOrEmpty(entry.CheckpointId))
        {
            return null;
        }

        Checkpoint checkpoint = FindCheckpoint(entry.CheckpointId);
        if (checkpoint == null)
        {
            Debug.LogWarning("LevelManager: no Checkpoint with id '" + entry.CheckpointId + "' in scene '" + entry.LevelName + "'. Using the default spawn.");
        }

        return checkpoint;
    }

    private string ResolveFacing(Checkpoint spawnPoint)
    {
        string facing = Player != null ? Player.FacingDirection : Direction.Right;

        if (GameManager.Instance != null && !string.IsNullOrEmpty(GameManager.Instance.PlayerDirection))
        {
            facing = GameManager.Instance.PlayerDirection;
        }

        if (GameManager.Instance != null)
        {
            CheckpointEntry entry = GameManager.Instance.GetCheckpointData(SceneManager.GetActiveScene().name);
            if (entry != null && !string.IsNullOrEmpty(entry.Direction))
            {
                facing = entry.Direction;
            }
        }

        if (spawnPoint != null && spawnPoint.ForceDirection)
        {
            facing = spawnPoint.FacingDirection;
        }

        return Direction.Normalize(facing);
    }

    private Transform ResolvePlayerParent()
    {
        if (_playerParent != null)
        {
            return _playerParent;
        }

        Transform found = transform.parent != null ? transform.parent.Find("Player") : null;
        return found;
    }

    private static void PlacePlayer(Character player, Vector3 position)
    {
        player.transform.position = position;

        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.position = position;
            body.linearVelocity = Vector2.zero;
        }
    }

    private void BindCamera()
    {
        if (Player == null)
        {
            return;
        }

        CameraController cameraController = CameraController.Instance;
        if (cameraController == null)
        {
            cameraController = FindAnyObjectByType<CameraController>();
        }

        if (cameraController != null)
        {
            cameraController.SetTarget(Player.transform);
            cameraController.TeleportCameraToTarget();
        }
    }

    private static Checkpoint FindCheckpoint(string checkpointId)
    {
        if (string.IsNullOrEmpty(checkpointId))
        {
            return null;
        }

        Checkpoint[] checkpoints = FindObjectsByType<Checkpoint>();
        foreach (Checkpoint checkpoint in checkpoints)
        {
            if (checkpoint.Id == checkpointId)
            {
                return checkpoint;
            }
        }

        return null;
    }

    private void OnDrawGizmos()
    {
        if (_levelBounds.size == Vector3.zero)
        {
            return;
        }

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(_levelBounds.center, _levelBounds.size);

#if UNITY_EDITOR
        GUIStyle style = new GUIStyle();
        style.normal.textColor = Color.yellow;
        Vector3 labelPosition = new Vector3(_levelBounds.min.x, _levelBounds.max.y + 1f, _levelBounds.min.z);
        UnityEditor.Handles.Label(labelPosition, "Level Bounds", style);
#endif
    }
}
