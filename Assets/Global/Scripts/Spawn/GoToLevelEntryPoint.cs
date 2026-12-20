using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Trigger that loads a scene and tells GameManager which checkpoint to spawn at.
/// The current player facing is saved and kept, unless the destination checkpoint forces a direction.
/// The collider is used as a trigger. The player needs a Character.
/// </summary>
[AddComponentMenu("Spawn/Go To Level Entry Point")]
[RequireComponent(typeof(BoxCollider2D))]
public class GoToLevelEntryPoint : MonoBehaviour
{
    [Tooltip("Checkpoint Id in the destination scene where the player should appear.")]
    [SerializeField] private string _checkpointId;
    [SerializeField] [HideInInspector] private string _levelName;

#if UNITY_EDITOR
    [SerializeField] private UnityEditor.SceneAsset _scene;
#endif

    private bool _loading;

#if UNITY_EDITOR
    private void OnValidate()
    {
        _levelName = _scene != null ? _scene.name : "";

        BoxCollider2D zone = GetComponent<BoxCollider2D>();
        if (zone != null)
        {
            zone.isTrigger = true;
        }
    }
#endif

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_loading || !IsPlayer(other.gameObject))
        {
            return;
        }

        if (string.IsNullOrEmpty(_levelName))
        {
            Debug.LogWarning("GoToLevelEntryPoint on " + name + " has no scene assigned.");
            return;
        }

        _loading = true;
        Character player = other.GetComponentInParent<Character>();
        LockPlayer(player);
        StoreCheckpoint(player);
        LoadLevel();
    }

    private static void LockPlayer(Character character)
    {
        if (character == null)
        {
            return;
        }

        character.Disable();
    }

    private void StoreCheckpoint(Character player)
    {
        GameManager manager = GameManager.Instance;
        if (manager == null)
        {
            Debug.LogWarning("GoToLevelEntryPoint: no persistent GameManager, so checkpoint '" + _checkpointId + "' was not stored.");
            return;
        }

        string direction = player != null ? player.FacingDirection : Direction.Right;
        manager.StorePlayerDirection(player);
        manager.StoreCheckpointData(_levelName, _checkpointId, direction, PlayerPrefabFromLevel());
    }

    private static GameObject PlayerPrefabFromLevel()
    {
        LevelManager levelManager = LevelManager.Instance;
        if (levelManager == null)
        {
            return null;
        }

        Character prefab = levelManager.PlayerPrefab;
        return prefab != null ? prefab.gameObject : null;
    }

    private void LoadLevel()
    {
        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.GotoLevel(_levelName);
            return;
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoadLevel(_levelName);
            return;
        }

        SceneManager.LoadScene(_levelName);
    }

    private static bool IsPlayer(GameObject other)
    {
        return other.GetComponentInParent<Character>() != null;
    }
}
