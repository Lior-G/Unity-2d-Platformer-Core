using UnityEngine;

/// <summary>
/// Named spawn position. LevelManager moves the player here when a door targets this id.
/// </summary>
[AddComponentMenu("Spawn/Checkpoint")]
public class Checkpoint : MonoBehaviour
{
    [Tooltip("Name used by doors and LevelManager to find this spawn point. The DemoLevel start point uses Start.")]
    [SerializeField] private string _id;

    public string Id => _id;

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.95f, 0.75f, 0.2f, 0.9f);
        Gizmos.DrawWireSphere(transform.position, 0.3f);

#if UNITY_EDITOR
        string label = string.IsNullOrEmpty(_id) ? "Checkpoint" : _id;
        UnityEditor.Handles.Label(transform.position + Vector3.up * 0.45f, label);
#endif
    }
}
