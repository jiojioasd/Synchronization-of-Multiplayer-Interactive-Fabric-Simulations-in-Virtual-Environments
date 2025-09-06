using casms.networking;
using System.Linq;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SavedConnection))]
public class SavedConnectionEditor : Editor
{
    private SavedConnection.Settings settings;

    public override void OnInspectorGUI()
    {
        if(settings == null)
        {
            if(PlayerPrefs.HasKey(SavedConnection.key))
            {
                settings = JsonUtility.FromJson<SavedConnection.Settings>(PlayerPrefs.GetString(SavedConnection.key));
            }
            else
            {
                settings = new SavedConnection.Settings();
            }
        }

        bool shouldSerialise = false;

        if(settings.selected < 0)
        {
            settings.selected = 0;
        }

        EditorGUI.BeginChangeCheck();
        settings.selected = EditorGUILayout.Popup(settings.selected, settings.saved.Select(x => x.name).ToArray());
        if (EditorGUI.EndChangeCheck())
        {
            shouldSerialise = true;
        }

        if (settings.selectionValid)
        {
            var saved = settings.selectedConnection;

            EditorGUI.BeginChangeCheck();
            var newname = EditorGUILayout.TextField("Name", saved.name);
            if (EditorGUI.EndChangeCheck())
            {
                if (!string.IsNullOrWhiteSpace(newname)) // no whitespace names because popup wont allow them to be selected
                {
                    if (!settings.saved.Select(x => x.name).Contains(newname)) // no duplicate names because popup tries to be clever
                    {
                        saved.name = newname;
                        shouldSerialise = true;
                    }
                }
            }

            EditorGUI.BeginChangeCheck();

            saved.definition.id = EditorGUILayout.IntField("Id", saved.definition.id);
            saved.definition.listen_on_ip = EditorGUILayout.TextField("Listen on IP", saved.definition.listen_on_ip);
            saved.definition.listen_on_port = EditorGUILayout.TextField("Listen on Port", saved.definition.listen_on_port);
            saved.definition.send_to_ip = EditorGUILayout.TextField("Send to IP", saved.definition.send_to_ip);
            saved.definition.send_to_port = EditorGUILayout.TextField("Send to Port", saved.definition.send_to_port);
            saved.definition.type = (ConnectionTypes)EditorGUILayout.EnumPopup("Type", saved.definition.type);

            if (EditorGUI.EndChangeCheck())
            {
                shouldSerialise = true;
            }

        }

        if (GUILayout.Button("New"))
        {
            int i = 1;
            while (settings.saved.Select(x => x.name).Contains("new" + i))   // because popup doesn't allow duplicate names
            {
                i++;
            }
            settings.saved.Add(new SavedConnection.Connection() { name = "new" + i });
            settings.selected = settings.saved.Count - 1;
            shouldSerialise = true;
        }

        if (GUILayout.Button("Delete"))
        {
            if (settings.selected < settings.saved.Count)
            {
                settings.saved.RemoveAt(settings.selected);
            }
            settings.selected = Mathf.Clamp(settings.selected, 0, settings.saved.Count - 1);
            shouldSerialise = true;
        }

        if(shouldSerialise)
        {
            PlayerPrefs.SetString(SavedConnection.key, JsonUtility.ToJson(settings));
            shouldSerialise = false;
        }
    }
}
