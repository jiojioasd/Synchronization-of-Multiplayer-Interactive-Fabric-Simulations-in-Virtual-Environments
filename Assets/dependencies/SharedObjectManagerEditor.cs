using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Casms.ConsensusBasedNetworking;

[CustomEditor(typeof(SharedObjectManager))]
public class SharedObjectManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var component = target as SharedObjectManager;

        if (GUILayout.Button("Initialise"))
        {
            Undo.RecordObject(component.gameObject, "Initialise Items");

            int i = 1;
            foreach (Transform child in component.transform)
            {
                if (child.GetComponent<Rigidbody>() != null)
                {
                    if (child.GetComponent<Casms.Scenegraphbus.SharedObject>() == null)
                    {
                        child.gameObject.AddComponent<Casms.Scenegraphbus.SharedObject>();
                    }

                    child.GetComponent<Casms.Scenegraphbus.SharedObject>().ID = i++;

                    if (child.GetComponent<ConsensusBasedSolver>() == null)
                    {
                        child.gameObject.AddComponent<ConsensusBasedSolver>();
                    }

                    if (child.GetComponent<ConsensusBasedConstraintsHandler>() == null)
                    {
                        child.gameObject.AddComponent<ConsensusBasedConstraintsHandler>();
                    }
                }
            }

            EditorUtility.SetDirty(component.gameObject);
        }

        if (GUILayout.Button("Clean"))
        {
            Undo.RecordObject(component.gameObject, "Clean PBN Items");

            foreach (Transform child in component.transform)
            {
                FixComponents<Casms.Scenegraphbus.SharedObject>(child);
                FixComponents<ConsensusBasedSolver>(child);
                FixComponents<ConsensusBasedConstraintsHandler>(child);
            }
        }
    }

    private void FixComponents<T>(Transform child) where T : UnityEngine.Object
    {
        var components = child.GetComponents<T>().ToList();
        foreach (var item in components)
        {
            DestroyImmediate(item);
        }
    }

}
