using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace casms.networking
{
    /// <summary>
    /// Creates a virtual point to point connection within the same application to another Internal component. The connection is threadsafe.
    /// </summary>
    public class Internal : MonoBehaviour, INetworkConnection
    {
        public string Name;
        public Internal Remote;

        private JmBucknall.Structures.LockFreeQueue<NetMessage> messagesreceived = new JmBucknall.Structures.LockFreeQueue<NetMessage>();

        void Start()
        {
        }

        void Reset()
        {
            foreach(var remotes in FindObjectsOfType<Internal>())
            {
                if(remotes != this)
                {
                    Remote = remotes;
                    remotes.Remote = this;
                    return;
                }
            }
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
            NetMessage msg;
            messagesreceived.Dequeue(out msg);
            return msg;
        }

        public void Send(NetMessage m)
        {
            Remote.messagesreceived.Enqueue(m);
        }
    }
}