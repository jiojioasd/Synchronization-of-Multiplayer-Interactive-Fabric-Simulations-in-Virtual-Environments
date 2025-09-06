using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace casms.networking
{
    /// <summary>
    /// A virtual loopback for a Router that makes Sent messages available for Receive. Not threadsafe. Order is not guaranteed.
    /// </summary>
    public class Loopback : MonoBehaviour, INetworkConnection
    {
        void Awake()
        {
            messages = new Stack<NetMessage>();
        }

        public Stack<NetMessage> messages;

        public void Connect()
        {  
        }

        public void Dispose()
        {
        }

        public bool Open()
        {
            return true;
        }

        public NetMessage Receive()
        {
            if(messages.Count > 0)
            {
                return messages.Pop();
            }
            return default;
        }

        public void Send(NetMessage m)
        {
            messages.Push(m);
        }
    }
}