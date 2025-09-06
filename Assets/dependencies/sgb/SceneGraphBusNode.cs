using UnityEngine;
using UnityEngine.Profiling;
using Google.Protobuf;
using System.Threading;
using System.Linq;

namespace Casms.Scenegraphbus
{
    /// <summary>
    /// The SceneGraphBusNode acts as a SceneGraphBus client.
    /// </summary>
    public class SceneGraphBusNode : MonoBehaviour
    {
        /// <summary>
        /// The Universally Unique Id of this client. This can be used to disambiguate where messages come from.
        /// </summary>
        public int Id;

        private long m_next_msg_id = 0;

        public long GetNewMsgId()
        {
            return (++m_next_msg_id);
        }

        private bool m_stopThread;
        private Thread m_sendingThread;

        protected casms.networking.Router router;
        protected casms.networking.Router.Queue messages;

        protected SGBInterface m_sgb_interface;

        public bool filterReflectedMessages = true;

        protected virtual void Awake()
        {
            router = GetComponentInParent<casms.networking.Router>();
            m_sgb_interface = new SGBInterface();
        }

        protected virtual void Start()
        {
            if (Id < 0)
            {
                Debug.LogAssertion("Invalid ID. If this is meant to be set by a connection object ensure it's initialisation methods have run before Start()");
            }

            Application.runInBackground = true;

            m_next_msg_id = 0; // reset

            messages = router.AddRecieptQueue();

            // NOTE: Shared objects publish themselves using their own "SharedObject.Start()"
            m_sendingThread = new Thread(SendingFunc);

        }

        #region Book-keeping

        /// <summary>
        /// Returns a component belonging to a shared entity from which a GameObject can be recovered. 
        /// At the Unity level, all ISGBEntity implementations are subclasses of MonoBehaviour by declaration, so this works.
        /// </summary>
        public MonoBehaviour FindEntity(long id)
        {
            return m_sgb_interface.FindEntity(id) as MonoBehaviour;
        }

        /// <summary>
        /// Adds a shared entity that is created outside the SGB, such as in a shared scene definition, to the interface
        /// </summary>
        /// <param name="entity"></param>
        public void RegisterEntity(ISGBEntity entity)
        {
            m_sgb_interface.RegisterEntity(entity);
        }

        /// <summary>
        /// Alerts the node that the entity is being destroyed externally. This is not called if the destruction originates from the scene graph bus, by convention.
        /// If this is received the object should be removed from the bus and local interface. 
        /// </summary>
        /// <param name="entity"></param>
        public void UnregisterEntity(ISGBEntity entity)
        {
            m_sgb_interface.UnregisterEntity(entity);
        }

        #endregion

        #region Networking

        public void Send(Message msg)
        {
            m_sgb_interface.EnqueueMessage(msg, Id);
            //Debug.Log($"[SGB-SEND] from={Id} type={msg.Type} ");
        }

        private void SendingFunc()
        {
            Message msg_send;
            while (!m_stopThread)
            {
                // Send all                
                while (m_sgb_interface.GetPendingMessage(out msg_send))
                {
                    // Debugging jitter here
                    router.Send(msg_send.ToByteArray());
                    var bytes = msg_send.ToByteArray();
 
                    //Debug.Log($"[SGB-NET-SEND] from={Id} bytes={bytes.Length}");
                    
                }
                Thread.Sleep(1);
            }
        }


        protected virtual void OnApplicationQuit()
        {
            // Send all leave notifications
            Message msg_send;
            while (m_sgb_interface.GetPendingMessage(out msg_send))
            {
                // Debugging jitter here
                router.Send(msg_send.ToByteArray());
            }

            // Wait a bit for thread to stop sending
            Thread.Sleep(100);
            m_stopThread = true;
        }

        protected virtual void FixedUpdate()
        {
            if (!m_sendingThread.IsAlive)
            {
                m_stopThread = false;
                m_sendingThread.Start();
            }

            Profiler.BeginSample("SceneGraphBus Message Processing");

            var parser = Message.Parser;

            // Recv all
            byte[] data;
            while (messages.TryRecievePayload(out data))
            {
                Profiler.BeginSample("Parse Message");

                Message msg_recv = parser.ParseFrom(data);

                Profiler.EndSample();

                if (filterReflectedMessages && msg_recv.From.Value == Id)
                {
                    continue;
                }
                //Debug.Log($"[SGB-RECV] ID={Id} type={msg_recv.Type} bytes={data.Length}");

                // Profiler.BeginSample("Process Message");
                // long entId = -1;
                // if (msg_recv.Type == Message.Types.MESSAGETYPE.UpdateEntity &&
                //     msg_recv.MsgUpdateEntity?.Id != null)
                //     entId = msg_recv.MsgUpdateEntity.Id.Value;

                // var ent = m_sgb_interface.FindEntity(entId) as MonoBehaviour;
                // Debug.Log($"[SGB-ROUTE] recv entId={entId} -> {(ent ? ent.name : "NULL")}");


                m_sgb_interface.ProcessMessage(msg_recv);

                Profiler.EndSample();
            }

            Profiler.EndSample();
        }

        #endregion 
    }
    
}
