using UnityEditor;
using UnityEngine;
 
/// <summary>
/// Based on: https://forum.unity.com/threads/draw-a-field-only-if-a-condition-is-met.448855/
/// </summary>
[CustomPropertyDrawer(typeof(DrawIfAttribute))]
[CustomPropertyDrawer(typeof(DrawIfNotInHierarchyAttribute))]
public class ConditionalPropertyDrawer : PropertyDrawer
{
    /// <summary>
    /// Errors default to showing the property.
    /// </summary>
    private ShowType ShowMe(SerializedProperty property)
    {
        var drawIf = attribute as DrawIfAttribute;
        if (drawIf != null)
        {
            // Replace propertyname to the value from the parameter
            string path = property.propertyPath.Contains(".") ? System.IO.Path.ChangeExtension(property.propertyPath, drawIf.comparedPropertyName) : drawIf.comparedPropertyName;

            var comparedField = property.serializedObject.FindProperty(path);
            if (comparedField == null)
            {
                Debug.LogError("Cannot find property with name: " + path);
                return ShowType.Show;
            }

            // get the value & compare based on types
            switch (comparedField.type)
            { 
                // Possible extend cases to support your own type
                case "bool":
                    if( comparedField.boolValue.Equals(drawIf.comparedValue))
                    {
                        return ShowType.Show;
                    }
                    break;
                case "Enum":
                    if( comparedField.enumValueIndex.Equals((int)drawIf.comparedValue))
                    {
                        return ShowType.Show;
                    }
                    break;
                default:
                    Debug.LogError("Error: " + comparedField.type + " is not supported of " + path);
                    return ShowType.Show;
            }

            return drawIf.disablingType;
        }

        var drawIfNotInHierarchy = attribute as DrawIfNotInHierarchyAttribute;
        if(drawIfNotInHierarchy != null)
        {
            if(property.serializedObject.targetObject is MonoBehaviour)
            {
                var component = property.serializedObject.targetObject as MonoBehaviour;
                if (component.GetComponentsInParent(drawIfNotInHierarchy.expectedParent,true).Length > 0) // use the plural version because only it has the includeinactive override
                {
                    return drawIfNotInHierarchy.disablingType;
                }
                else
                {
                    return ShowType.Show;
                }
            }
        }

        return ShowType.Show;
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        switch (ShowMe(property))
        {
            case ShowType.DontDraw:
                return 0f;
            default:
                return base.GetPropertyHeight(property, label);
        }
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        switch (ShowMe(property))
        {
            case ShowType.ReadOnly:
                {
                    GUI.enabled = false;
                    EditorGUI.PropertyField(position, property);
                    GUI.enabled = true;
                }
                break;
            case ShowType.DontDraw:
                break;
            default:
                EditorGUI.PropertyField(position, property);
                break;
        }
    }

}
