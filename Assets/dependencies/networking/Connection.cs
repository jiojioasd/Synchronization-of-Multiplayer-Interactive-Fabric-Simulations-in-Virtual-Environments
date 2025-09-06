using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using System.IO;
using SharpConfig;

namespace casms.networking
{
    /// <summary>
    /// The Connection component is a way of specifying a network connection in the Unity Editor.
    /// Attach this to the same GameObject as the Router, set the parameters, and the conenction
    /// will be made on startup.
    /// </summary>
    [RequireComponent(typeof(casms.networking.Router))]
    public class Connection : MonoBehaviour
    {
        public string Name; // user friendly name
        public int Id;
        public string listen_on_ip;
        public string listen_on_port;
        public string send_to_ip;
        public string send_to_port;
        public casms.networking.ConnectionTypes Type;

        private void Awake()
        {
            foreach (var node in GetComponentsInChildren<Casms.Scenegraphbus.SceneGraphBusNode>())
            {
                node.Id = Id;
            }
        }

        void Start()
        {
            var router = GetComponent<casms.networking.Router>();
            casms.networking.ConnectionDefinition def;
            def.id = Id;
            def.listen_on_ip = listen_on_ip;
            def.listen_on_port = listen_on_port;
            def.send_to_ip = send_to_ip;
            def.send_to_port = send_to_port;
            def.type = Type;
            router.AddConnection(def);
        }
    }
}