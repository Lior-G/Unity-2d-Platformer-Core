using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Builds the Phase 2 TemplateCore, TemplateWorld, and DemoLevel assets.
/// </summary>
[InitializeOnLoad]
public static class Phase2SceneBuilder
{
    private const string CameraPrefabPath = "Assets/Global/Prefabs/Camera/Camera.prefab";
    private const string CorePrefabPath = "Assets/Global/Prefabs/Scene/TemplateCore.prefab";
    private const string WorldPrefabPath = "Assets/Global/Prefabs/Scene/TemplateWorld.prefab";
    private const string DemoLevelPath = "Assets/Demo/Scenes/DemoLevel.unity";
    private const string GroundTilePath = "Assets/Demo/Tiles/RetroGroundDark.asset";
    private const string PlatformTilePath = "Assets/Demo/Tiles/RetroYellowPlatforms.asset";
    private const string OneWayBackTilePath = "Assets/Demo/Tiles/RetroTreadmill.asset";
    private const string OneWayFrontTilePath = "Assets/Demo/Tiles/RetroRock.asset";

    static Phase2SceneBuilder()
    {
        EditorApplication.delayCall += TryBuildIfMissing;
    }

    [MenuItem("Tools/Build Phase 2 Scene Shell")]
    public static void BuildFromMenu()
    {
        Build();
    }

    private static void TryBuildIfMissing()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        if (File.Exists(WorldPrefabPath) && File.Exists(DemoLevelPath) && File.Exists(CorePrefabPath))
        {
            return;
        }

        if (!TilesReady())
        {
            EditorApplication.delayCall += TryBuildIfMissing;
            return;
        }

        Build();
    }

    private static bool TilesReady()
    {
        return AssetDatabase.LoadAssetAtPath<TileBase>(GroundTilePath) != null
            && AssetDatabase.LoadAssetAtPath<TileBase>(PlatformTilePath) != null
            && AssetDatabase.LoadAssetAtPath<TileBase>(OneWayBackTilePath) != null
            && AssetDatabase.LoadAssetAtPath<TileBase>(OneWayFrontTilePath) != null
            && AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/Global/Scripts/Spawn/Checkpoint.cs") != null;
    }

    public static void Build()
    {
        EnsureFolders();
        CreateCameraPrefab();
        CreateTemplateCorePrefab();
        CreateTemplateWorldPrefab();
        CreateDemoLevelScene();
        AddDemoLevelToBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Phase 2 scene shell built: TemplateCore, TemplateWorld, DemoLevel.");
    }

    private static void EnsureFolders()
    {
        CreateFolder("Assets/Global/Prefabs");
        CreateFolder("Assets/Global/Prefabs/Camera");
        CreateFolder("Assets/Global/Prefabs/Scene");
        CreateFolder("Assets/Global/Scripts");
        CreateFolder("Assets/Global/Scripts/Spawn");
        CreateFolder("Assets/Demo/Scenes");
        CreateFolder("Assets/Demo/Sprites");
        CreateFolder("Assets/Demo/Sprites/Environment");
        CreateFolder("Assets/Demo/Tiles");
    }

    private static void CreateFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }

        string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
        string name = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
        {
            CreateFolder(parent);
        }

        AssetDatabase.CreateFolder(parent, name);
    }

    private static void CreateCameraPrefab()
    {
        GameObject cameraObject = new GameObject("Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.localPosition = new Vector3(0f, 0f, -10f);

        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.19215687f, 0.3019608f, 0.4745098f, 0.019607844f);
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.nearClipPlane = 0.3f;
        camera.farClipPlane = 1000f;
        camera.depth = -1f;
        cameraObject.AddComponent<AudioListener>();
        cameraObject.AddComponent<UniversalAdditionalCameraData>();

        PrefabUtility.SaveAsPrefabAsset(cameraObject, CameraPrefabPath);
        Object.DestroyImmediate(cameraObject);
    }

    private static void CreateTemplateCorePrefab()
    {
        GameObject root = new GameObject("TemplateCore");
        GameObject starters = CreateChild(root.transform, "Starters");
        GameObject managers = CreateChild(root.transform, "Managers");
        CreateChild(root.transform, "Canvases");

        GameObject cameraPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CameraPrefabPath);
        GameObject cameraInstance = (GameObject)PrefabUtility.InstantiatePrefab(cameraPrefab);
        cameraInstance.transform.SetParent(starters.transform, false);
        cameraInstance.transform.localPosition = new Vector3(0f, 0f, -10f);

        CreateChild(managers.transform, "GameManager");
        CreateChild(managers.transform, "GUIManager");
        CreateChild(managers.transform, "InputSystemManager");
        CreateChild(managers.transform, "MMSoundManager");

        PrefabUtility.SaveAsPrefabAsset(root, CorePrefabPath);
        Object.DestroyImmediate(root);
    }

    private static void CreateTemplateWorldPrefab()
    {
        GameObject root = new GameObject("TemplateWorld");
        GameObject corePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CorePrefabPath);
        GameObject coreInstance = (GameObject)PrefabUtility.InstantiatePrefab(corePrefab);
        coreInstance.transform.SetParent(root.transform, false);

        Transform managers = coreInstance.transform.Find("Managers");
        Transform canvases = coreInstance.transform.Find("Canvases");
        CreateChild(managers, "LevelManager");
        CreateChild(managers, "GameplayInput");
        CreateChild(managers, "TimeManager");
        CreateChild(canvases, "DemoDialog");
        CreateChild(canvases, "Pause Menu");

        GameObject environment = CreateChild(coreInstance.transform, "Environment");
        CreateChild(environment.transform, "Background");
        GameObject gridObject = CreateChild(environment.transform, "Grid");
        Grid grid = gridObject.AddComponent<Grid>();
        grid.cellSize = new Vector3(1f, 1f, 0f);

        CreateColliderTilemap(gridObject.transform, "Ground", 8, "Platforms");
        CreateVisualTilemap(gridObject.transform, "GroundDecoration", 0, "Between");
        CreateColliderTilemap(gridObject.transform, "Platforms", 8, "Platforms");
        CreateColliderTilemap(gridObject.transform, "OneWayPlatformsBack", 11, "Between");
        CreateColliderTilemap(gridObject.transform, "OneWayPlatformsFront", 11, "Foreground");
        CreateColliderTilemap(gridObject.transform, "Ladders", 15, "Between");
        CreateVisualTilemap(gridObject.transform, "Foreground", 19, "Foreground");

        CreateChild(environment.transform, "Freeform Items");
        GameObject checkpoints = CreateChild(environment.transform, "Checkpoints");
        CreateChild(environment.transform, "Enemies");
        CreateChild(environment.transform, "NPCs");
        CreateChild(environment.transform, "Player");

        GameObject checkpointObject = CreateChild(checkpoints.transform, "Checkpoint");
        checkpointObject.transform.localPosition = new Vector3(0f, 1f, 0f);
        Checkpoint checkpoint = checkpointObject.AddComponent<Checkpoint>();
        SerializedObject serializedCheckpoint = new SerializedObject(checkpoint);
        serializedCheckpoint.FindProperty("_id").stringValue = "Start";
        serializedCheckpoint.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, WorldPrefabPath);
        Object.DestroyImmediate(root);
    }

    private static void CreateDemoLevelScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject worldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WorldPrefabPath);
        GameObject worldInstance = (GameObject)PrefabUtility.InstantiatePrefab(worldPrefab);

        PaintDemoLayout(worldInstance);
        CreateEventSystem(worldInstance.transform);

        EditorSceneManager.SaveScene(scene, DemoLevelPath);
    }

    private static void PaintDemoLayout(GameObject worldInstance)
    {
        TileBase groundTile = AssetDatabase.LoadAssetAtPath<TileBase>(GroundTilePath);
        TileBase platformTile = AssetDatabase.LoadAssetAtPath<TileBase>(PlatformTilePath);
        TileBase oneWayBackTile = AssetDatabase.LoadAssetAtPath<TileBase>(OneWayBackTilePath);
        TileBase oneWayFrontTile = AssetDatabase.LoadAssetAtPath<TileBase>(OneWayFrontTilePath);

        Tilemap ground = FindTilemap(worldInstance, "Ground");
        Tilemap platforms = FindTilemap(worldInstance, "Platforms");
        Tilemap oneWayBack = FindTilemap(worldInstance, "OneWayPlatformsBack");
        Tilemap oneWayFront = FindTilemap(worldInstance, "OneWayPlatformsFront");

        for (int x = -13; x <= 13; x++)
        {
            ground.SetTile(new Vector3Int(x, -5, 0), groundTile);
        }

        for (int x = 7; x <= 10; x++)
        {
            platforms.SetTile(new Vector3Int(x, -4, 0), platformTile);
        }

        for (int x = 2; x <= 4; x++)
        {
            platforms.SetTile(new Vector3Int(x, -2, 0), platformTile);
        }

        for (int x = -10; x <= -8; x++)
        {
            oneWayBack.SetTile(new Vector3Int(x, -2, 0), oneWayBackTile);
            oneWayFront.SetTile(new Vector3Int(x, 1, 0), oneWayFrontTile);
        }

        ground.RefreshAllTiles();
        platforms.RefreshAllTiles();
        oneWayBack.RefreshAllTiles();
        oneWayFront.RefreshAllTiles();
        EditorUtility.SetDirty(worldInstance);
    }

    private static void CreateEventSystem(Transform parent)
    {
        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.transform.SetParent(parent, false);
        eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
        eventSystem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
    }

    private static void AddDemoLevelToBuildSettings()
    {
        EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
        foreach (EditorBuildSettingsScene scene in current)
        {
            if (scene.path == DemoLevelPath)
            {
                return;
            }
        }

        EditorBuildSettingsScene[] updated = new EditorBuildSettingsScene[current.Length + 1];
        updated[0] = new EditorBuildSettingsScene(DemoLevelPath, true);
        for (int i = 0; i < current.Length; i++)
        {
            updated[i + 1] = current[i];
        }

        EditorBuildSettings.scenes = updated;
    }

    private static GameObject CreateChild(Transform parent, string name)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        return child;
    }

    private static void CreateVisualTilemap(Transform parent, string name, int layer, string sortingLayer)
    {
        GameObject tilemapObject = CreateChild(parent, name);
        tilemapObject.layer = layer;
        tilemapObject.AddComponent<Tilemap>();
        TilemapRenderer renderer = tilemapObject.AddComponent<TilemapRenderer>();
        renderer.sortingLayerName = sortingLayer;
    }

    private static void CreateColliderTilemap(Transform parent, string name, int layer, string sortingLayer)
    {
        CreateVisualTilemap(parent, name, layer, sortingLayer);
        GameObject tilemapObject = parent.Find(name).gameObject;

        TilemapCollider2D tilemapCollider = tilemapObject.AddComponent<TilemapCollider2D>();
        tilemapCollider.compositeOperation = Collider2D.CompositeOperation.Merge;

        Rigidbody2D body = tilemapObject.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Static;

        tilemapObject.AddComponent<CompositeCollider2D>();
    }

    private static Tilemap FindTilemap(GameObject worldInstance, string name)
    {
        Transform[] transforms = worldInstance.GetComponentsInChildren<Transform>(true);
        foreach (Transform transform in transforms)
        {
            if (transform.name == name)
            {
                return transform.GetComponent<Tilemap>();
            }
        }

        return null;
    }
}
