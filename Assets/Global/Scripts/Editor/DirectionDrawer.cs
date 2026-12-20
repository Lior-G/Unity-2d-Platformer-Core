using UnityEditor;
using UnityEngine;

/// <summary>
/// Draws a Left / Right popup for string fields marked with DirectionAttribute.
/// </summary>
[CustomPropertyDrawer(typeof(DirectionAttribute))]
public class DirectionDrawer : PropertyDrawer
{
    private static readonly string[] Directions =
    {
        Direction.Left,
        Direction.Right
    };

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        if (property.propertyType != SerializedPropertyType.String)
        {
            EditorGUI.PropertyField(position, property, label);
            return;
        }

        int index = property.stringValue == Direction.Left ? 0 : 1;
        int selected = EditorGUI.Popup(position, label.text, index, Directions);
        property.stringValue = Directions[selected];
    }
}
