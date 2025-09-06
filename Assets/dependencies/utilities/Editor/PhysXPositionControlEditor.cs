using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(PhysXPositionControl))]
public class PhysXPositionControlEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.PropertyField(serializedObject.FindProperty("position"));

        serializedObject.ApplyModifiedProperties();

        var component = target as PhysXPositionControl;

        if(GUILayout.Button("Do FixedUpdate"))
        {
            component.doFixedUpdate = true;
        }
    }
}
