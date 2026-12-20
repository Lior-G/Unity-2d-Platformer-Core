using UnityEngine;

/// <summary>
/// Named spawn position. LevelManager moves the player here when a door targets this id.
/// Force Direction makes the player face Facing Direction on spawn.
/// </summary>
[AddComponentMenu("Spawn/Checkpoint")]
public class Checkpoint : MonoBehaviour
{
    [Tooltip("Name used by doors and LevelManager to find this spawn point. The DemoLevel start point uses Start.")]
    [SerializeField] private string _id;
    [Tooltip("The direction the player faces when Force Direction is on.")]
    [Direction]
    [SerializeField] private string _facingDirection = Direction.Right;
    [Tooltip("If true, spawn uses Facing Direction. If false, the player keeps the facing saved by GameManager.")]
    [SerializeField] private bool _forceDirection;

    public string Id => _id;
    public string FacingDirection => Direction.Normalize(_facingDirection);
    public bool ForceDirection => _forceDirection;

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.95f, 0.75f, 0.2f, 0.9f);
        Gizmos.DrawWireSphere(transform.position, 0.3f);

        Vector3 facing = Direction.IsLeft(_facingDirection) ? Vector3.left : Vector3.right;
        Gizmos.DrawLine(transform.position, transform.position + facing * 0.6f);

#if UNITY_EDITOR
        string label = string.IsNullOrEmpty(_id) ? "Checkpoint" : _id;
        if (_forceDirection)
        {
            label += " (" + FacingDirection + ")";
        }

        UnityEditor.Handles.Label(transform.position + Vector3.up * 0.45f, label);
#endif
    }
}
