using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace casms.networking
{
    /// <summary>
    /// Creates a virtual point to point connection within the same application to another Internal component. The connection is threadsafe.
    /// </summary>
    public class InternalEmulator : MonoBehaviour, INetworkConnection
    {
        public string Name;
        public InternalEmulator Remote;

        private TimeManager time;

        public float latency;  // emulated latency in s

        public new bool enabled;

        private JmBucknall.Structures.LockFreeQueue<BufferedMessage> messages = new JmBucknall.Structures.LockFreeQueue<BufferedMessage>();

        struct BufferedMessage
        {
            public NetMessage msg;
            public long timeToRecieveOn;
        }

        private void Awake()
        {
            time = GetComponentInChildren<TimeManager>();

            if (isActiveAndEnabled)
            {
                int i = 0;
                foreach (var item in GetComponentsInChildren<Casms.Scenegraphbus.SceneGraphBusNode>(true))
                {
                    item.Id = i++;

                    if (!item.isActiveAndEnabled && this.enabled)
                    {
                        item.gameObject.SetActive(true);
                    }
                }
            }
        }

        void Start()
        {
        }

        void Reset()
        {
            Remote = this;  //default configuration is a loopback
        }

        public void Connect()
        {
        }

        public void Dispose()
        {
        }

        public bool Open()
        {
            return Remote != null;
        }       

        public NetMessage Receive()
        {
            BufferedMessage b;
            messages.Dequeue(out b);
            if(b.msg.bytes != null)
            {
                if(b.timeToRecieveOn <= time.gameTime)
                {
                    return b.msg;
                }
                else
                {
                    messages.Enqueue(b);
                }
            }

            NetMessage msg;
            msg.bytes = null;
            msg.header = 0;
            return msg; 
        }

        public void Send(NetMessage m)
        {
            if (enabled)
            {
                BufferedMessage b;
                b.msg = m;
                b.timeToRecieveOn = time.gameTime + TimeManager.FromSeconds(latency);
                Remote.messages.Enqueue(b);
            }
        }
    }
}