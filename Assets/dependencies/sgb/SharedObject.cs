using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Profiling;

namespace Casms.Scenegraphbus
{
    /// <summary>
    /// The default interface Component for an object shared over the network. SharedObject implements ISGBEntity.
    /// To enable an object on the network, add this and the appropriate supporting Components, depending on how it should behave.
    /// Explicit components are used to implement different required behaviours, such as publishing or state estimation.
    /// SharedObject is required to recieve messages and dispatch IUpdateMessageHandler calls.
    /// </summary>
    public class SharedObject : MonoBehaviour, ISGBEntity, IClothMessageHandler
    {
        public long id; // for the inspector

        public long ID {
            get {
                return id;
            }
            set {
                id = value;
            }
        }

        public bool is_owner = true; // for the inspector

        public bool IsOwner
        {
            get
            {
                return is_owner;
            }
            set
            {
                is_owner = value;
            }
        }

        [HideInInspector]
        public SceneGraphBusNode m_sgb_node;

        void Reset()
        {
            //if (ID < 0)
            {
                GenerateNewID();
            }
        }

        private void Awake()
        {
            m_sgb_node = GetComponentInParent<SceneGraphBusNode>();
#pragma warning disable 0252 // yes we want it to be a reference comparison       
            handlers = GetComponents<IUpdateMessageHandler>().Where(handler => handler != this).ToList();
#pragma warning restore 0252
            clothHandlers = GetComponents<IClothMessageHandler>()
                        .Where(h => h != this).ToList();
#pragma warning restore 0252
        }

        private List<IUpdateMessageHandler> handlers;
        private List<IClothMessageHandler> clothHandlers;

        void Start()
        {
            // In this SGB implemetnation, entities register themselves, rather than be searched for. This is so multiple sgb clients can be supported in a single scene.
            //if (IsOwner)
            {
                m_sgb_node.RegisterEntity(this);
            }
        }

        public void ProcessMessage(UpdateEntity msg, long from, long msg_id)
        {
            Profiler.BeginSample("SharedObject ProcessMessage");

            // All handlers on this object receive all messages. By convention, each handler used with SharedObject shall determine whether the message is relevant or not, and if not, ignore it.
            foreach (var handler in handlers)
            {
                handler.ProcessMessage(msg, from, msg_id);
            }

            Profiler.EndSample();
        }
        public void ProcessMessage(ClothStateUpdate msg, long from, long msg_id)
        {
            Profiler.BeginSample("SharedObject ProcessMessage");
            //Debug.Log("SharedObject ProcessMessage");
            // All handlers on this object receive all messages. By convention, each handler used with SharedObject shall determine whether the message is relevant or not, and if not, ignore it.
            foreach (var clothhandler in clothHandlers)
            {
                //Debug.Log("开始分发");
                clothhandler.ProcessMessage(msg, from, msg_id);
            }

            Profiler.EndSample();
        }

        // From Unity
        public void OnDestroy()
        {
            // Unregister
            m_sgb_node.UnregisterEntity(this);
        }

        public void GenerateNewID()
        {
            id = (int)(UnityEngine.Random.value * 100000) + 100000;  // To generate IDs above the haptic force emitters

            foreach (var go in FindObjectsOfType<SharedObject>())
            {
                if (go == this)
                {
                    continue;
                }
                if (go.ID == id)
                {
                    id = (int)(UnityEngine.Random.value * 100000);
                }
            }
        }
    }
}