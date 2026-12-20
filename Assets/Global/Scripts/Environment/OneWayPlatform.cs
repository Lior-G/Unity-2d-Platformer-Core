using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// One-way tilemap platform. The player can jump up through it from below,
/// then land and stand on it from above. Front and Back layers share this setup.
/// The player motor ignores physics contacts with this layer and stands only when the feet are on top.
/// </summary>
[AddComponentMenu("Environment/One Way Platform")]
[RequireComponent(typeof(CompositeCollider2D))]
[RequireComponent(typeof(Rigidbody2D))]
[DefaultExecutionOrder(-50)]
public class OneWayPlatform : MonoBehaviour
{
    private void Awake()
    {
        Configure();
    }

    /// <summary>
    /// Turns the tilemap colliders into a one-way surface using PlatformEffector2D.
    /// </summary>
    public void Configure()
    {
        TilemapCollider2D tilemapCollider = GetComponent<TilemapCollider2D>();
        if (tilemapCollider != null)
        {
            tilemapCollider.usedByEffector = true;
        }

        CompositeCollider2D composite = GetComponent<CompositeCollider2D>();
        composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
        composite.generationType = CompositeCollider2D.GenerationType.Synchronous;
        composite.usedByEffector = true;
        composite.GenerateGeometry();

        PlatformEffector2D effector = GetComponent<PlatformEffector2D>();
        if (effector == null)
        {
            effector = gameObject.AddComponent<PlatformEffector2D>();
        }

        effector.useColliderMask = false;
        effector.rotationalOffset = 0f;
        effector.useOneWay = true;
        effector.useOneWayGrouping = false;
        effector.surfaceArc = 180f;
        effector.useSideFriction = false;
        effector.useSideBounce = false;
        effector.sideArc = 1f;
    }
}
