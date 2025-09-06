using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(ConfiguredConnection))]
public class ConfiguredConnectionEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("Filename"));
        serializedObject.ApplyModifiedProperties();

        try
        {
            var cfg = (target as ConfiguredConnection).Definition;

            EditorGUILayout.LabelField(cfg.ToString());
        }
        catch
        {
            EditorGUILayout.LabelField("Configuration Name Invalid");
        }
    }
}
