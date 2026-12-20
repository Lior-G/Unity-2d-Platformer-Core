using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Checkpoint, facing, and player prefab remembered for a scene load.
/// </summary>
public class CheckpointEntry
{
    public string LevelName;
    public string CheckpointId;
    public string Direction;
    public GameObject PlayerPrefab;
}

/// <summary>
/// Persistent game manager. Survives scene loads, remembers the player's facing,
/// and stores which checkpoint a door asked the next room to use.
/// </summary>
[AddComponentMenu("Managers/Game Manager")]
[DefaultExecutionOrder(-200)]
public class GameManager : MonoBehaviour
{
    [Tooltip("Level loaded when the game boots from a scene that has no LevelManager. Demo uses DemoLevel.")]
    [SerializeField] private string _startLevelName = "DemoLevel";

    public static GameManager Instance { get; private set; }

    /// <summary>
    /// Last facing saved from the player. Left or Right.
    /// </summary>
    public string PlayerDirection { get; private set; }

    private List<CheckpointEntry> _checkpointEntries;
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
        _checkpointEntries = new List<CheckpointEntry>();
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        if (_duplicate || Instance != this)
        {
            return;
        }

        LoadStartLevelIfNeeded();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>
    /// Remembers the checkpoint, facing, and player prefab for a scene. Replaces any previous entry for that scene.
    /// </summary>
    public void StoreCheckpointData(string levelName, string checkpointId, string direction, GameObject playerPrefab)
    {
        if (_checkpointEntries == null)
        {
            _checkpointEntries = new List<CheckpointEntry>();
        }

        direction = Direction.Normalize(direction);
        PlayerDirection = direction;

        foreach (CheckpointEntry entry in _checkpointEntries)
        {
            if (entry.LevelName != levelName)
            {
                continue;
            }

            entry.CheckpointId = checkpointId;
            entry.Direction = direction;
            entry.PlayerPrefab = playerPrefab;
            return;
        }

        _checkpointEntries.Add(new CheckpointEntry
        {
            LevelName = levelName,
            CheckpointId = checkpointId,
            Direction = direction,
            PlayerPrefab = playerPrefab
        });
    }

    /// <summary>
    /// Returns the checkpoint entry stored for a scene, or null if that scene has none.
    /// </summary>
    public CheckpointEntry GetCheckpointData(string levelName)
    {
        if (_checkpointEntries == null)
        {
            return null;
        }

        foreach (CheckpointEntry entry in _checkpointEntries)
        {
            if (entry.LevelName == levelName)
            {
                return entry;
            }
        }

        return null;
    }

    /// <summary>
    /// Saves the live player's facing so the next room can keep it.
    /// </summary>
    public void StorePlayerDirection(Character player)
    {
        if (player == null)
        {
            return;
        }

        PlayerDirection = Direction.Normalize(player.FacingDirection);
    }

    /// <summary>
    /// Loads a scene by name.
    /// </summary>
    public void LoadLevel(string levelName)
    {
        if (string.IsNullOrEmpty(levelName))
        {
            Debug.LogWarning("GameManager cannot load an empty level name.");
            return;
        }

        SceneManager.LoadScene(levelName);
    }

    private void LoadStartLevelIfNeeded()
    {
        if (LevelManager.Instance != null || FindAnyObjectByType<LevelManager>() != null)
        {
            return;
        }

        if (string.IsNullOrEmpty(_startLevelName))
        {
            return;
        }

        if (SceneManager.GetActiveScene().name == _startLevelName)
        {
            return;
        }

        LoadLevel(_startLevelName);
    }
}
