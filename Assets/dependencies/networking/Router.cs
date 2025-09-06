using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Threading;
using System.Text;
using System;

namespace casms.networking
{
    /// <summary>
    /// The Router object connects SceneGraphBusNodes to NetworkConnections. 
    /// A single Router instance can have many SceneGraphBusNodes and INetworkConnections attached to it. 
    /// The Router will fan-in and fan-out messages between the nodes and connections in a many-to-many arrangement.
    /// </summary>
    public class Router : MonoBehaviour, IDisposable
    {
        List<INetworkConnection> connections = new List<INetworkConnection>();
        List<Queue> queues = new List<Queue>();

        /// <summary>
        /// The Queue class is how nodes receive messages from a Router. Nodes create Queues, and the Router performs a fan-out
        /// of received messages to each registered Queue.
        /// Nodes may pass subclasses of Queue to perform filtering, e.g. on a message header. By default there is no filtering, 
        /// other than for empty messages.
        /// </summary>
        public class Queue
        {
            JmBucknall.Structures.LockFreeQueue<NetMessage> messages = new JmBucknall.Structures.LockFreeQueue<NetMessage>();

            public virtual void Push(NetMessage m)
            {
                if (m.bytes != null)
                {
                    messages.Enqueue(m);
                }
            }

            public virtual NetMessage Receive()
            {
                NetMessage m;
                messages.Dequeue(out m);
                return m;
            }

            public virtual bool TryRecievePayload(out byte[] bytes)
            {
                var m = Receive();
                bytes = m.bytes;
                return bytes != null;
            }
        }

        void Start()
        {
            foreach (var connection in GetComponents<INetworkConnection>())
            {
                AddConnection(connection);
            }
        }

        public Queue AddRecieptQueue()
        {
            var q = new Queue();
            return AddRecieptQueue(q);
        }

        public Queue AddRecieptQueue(Queue q)
        {
            queues.Add(q);
            return q;
        }

        public void AddConnection(ConnectionDefinition def)
        {
            INetworkConnection connection;

            switch (def.type)
            {
                case ConnectionTypes.tcp_client:
                    connection = new TCPClient(def);
                    break;
                case ConnectionTypes.tcp_server:
                    connection = new TCPServer(def);
                    break;
                case ConnectionTypes.udp_client:
                    connection = new UDPClient(def);
                    break;
                default:
                    throw new NotImplementedException();
            }

            AddConnection(connection);
        }

        public void AddConnection(INetworkConnection connection)
        {
            connection.Connect();
            connections.Add(connection);
        }

        private void Update()
        {
            DoReceiveAll();
        }

        /// <summary>
        /// This checks all connections for messages and fans them out into the individual recieve queues
        /// </summary>
        public void DoReceiveAll()
        {
            NetMessage m;
            foreach(var c in connections)
            {
                do
                {
                    m = c.Receive();
                    foreach (var q in queues)
                    {
                        q.Push(m);
                    }
                } while (m.bytes != null);
            }
        }

        public void Send(byte[] data)
        {
            if (data != null)
            {
                Debug.Assert(data.Length != 0);

                NetMessage m;
                m.bytes = data;
                m.header = 0;
                foreach (var c in connections)
                {
                    c.Send(m);
                }
            }
        }

        private void OnDestroy()
        {
            Dispose();
        }

        public void Dispose()
        {
            foreach(var c in connections)
            {
                try
                {
                    c.Dispose();
                }catch
                {
                    
                }
            }
            connections.Clear();
        }
    }
}