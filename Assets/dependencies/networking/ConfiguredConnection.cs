using casms.networking;
using SharpConfig;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class ConfiguredConnection : MonoBehaviour
{
    public string Filename;

    private void Awake()
    {
        foreach (var node in GetComponentsInChildren<Casms.Scenegraphbus.SceneGraphBusNode>())
        {
            node.Id = Definition.id;
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        var router = GetComponent<casms.networking.Router>();
        router.AddConnection(Definition);
    }

    public casms.networking.ConnectionDefinition Definition
    {
        get
        {
            var filename = Application.dataPath + "/" + Filename + ".ini";
            Configuration cfg = Configuration.LoadFromFile(filename);

            casms.networking.ConnectionDefinition def;

            def.id = cfg["CONNECTION"]["ID"].IntValue;
            def.listen_on_ip = cfg["CONNECTION"]["LISTEN_IP"].StringValue;
            def.listen_on_port = cfg["CONNECTION"]["LISTEN_PORT"].StringValue;
            def.send_to_ip = cfg["CONNECTION"]["REMOTE_IP"].StringValue;
            def.send_to_port = cfg["CONNECTION"]["REMOTE_PORT"].StringValue;
            def.type = cfg["CONNECTION"]["TYPE"].GetValue<ConnectionTypes>();

            return def;
        }
    }
}
