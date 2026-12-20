using UnityEditor;
using UnityEngine;

/// <summary>
/// Inspector for GoToLevelEntryPoint. Picks a scene asset and warns when that scene is not in Build Settings.
/// </summary>
[CustomEditor(typeof(GoToLevelEntryPoint))]
public class GoToLevelEntryPointEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        SerializedProperty scene = serializedObject.FindProperty("_scene");
        SerializedProperty levelName = serializedObject.FindProperty("_levelName");
        SerializedProperty checkpointId = serializedObject.FindProperty("_checkpointId");

        EditorGUI.BeginChangeCheck();
        EditorGUILayout.PropertyField(scene, new GUIContent("Scene"));
        if (EditorGUI.EndChangeCheck())
        {
            levelName.stringValue = scene.objectReferenceValue != null ? scene.objectReferenceValue.name : "";
        }

        EditorGUILayout.PropertyField(checkpointId, new GUIContent("Checkpoint Id"));
        EditorGUILayout.HelpBox("The player's current facing is kept in the next room, unless that Checkpoint has Force Direction on.", MessageType.Info);

        if (scene.objectReferenceValue != null && !SceneIsInBuild(scene.objectReferenceValue))
        {
            EditorGUILayout.HelpBox("This scene is not enabled in Build Settings, so loading it will fail.", MessageType.Warning);
        }

        serializedObject.ApplyModifiedProperties();
    }

    private static bool SceneIsInBuild(Object scene)
    {
        string path = AssetDatabase.GetAssetPath(scene);
        foreach (EditorBuildSettingsScene buildScene in EditorBuildSettings.scenes)
        {
            if (buildScene.enabled && buildScene.path == path)
            {
                return true;
            }
        }

        return false;
    }
}
