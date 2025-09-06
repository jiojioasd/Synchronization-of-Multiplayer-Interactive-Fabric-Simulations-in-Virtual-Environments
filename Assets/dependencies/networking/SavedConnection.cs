using casms.networking;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SavedConnection : MonoBehaviour
{
    public static string key = "SavedConnections";

    [Serializable]
    public class Settings
    {
        public int selected;
        public List<Connection> saved = new List<Connection>();

        public bool selectionValid
        {
            get { return selected >= 0 && selected < saved.Count; }
        }

        public Connection selectedConnection
        {
            get { return saved[selected]; }
        }
    }

    [Serializable]
    public class Connection
    {
        public string name;
        public ConnectionDefinition definition;
    }

    private ConnectionDefinition? SelectedDefinition
    {
        get
        {
            try
            {
                var settings = JsonUtility.FromJson<Settings>(PlayerPrefs.GetString(key));
                return settings.selectedConnection.definition;
            }
            catch(Exception)
            {
                return null;
            }
        }
    }

    private void Awake()
    {
        if (enabled)
        {
            if (SelectedDefinition.HasValue)
            {
                foreach (var node in GetComponentsInChildren<Casms.Scenegraphbus.SceneGraphBusNode>())
                {
                    node.Id = SelectedDefinition.Value.id;
                }
            }
        }
    }

    private void Start()
    {
        if(SelectedDefinition.HasValue)
        {
            var router = GetComponent<casms.networking.Router>();
            router.AddConnection(SelectedDefinition.Value);
        }
    }
}
