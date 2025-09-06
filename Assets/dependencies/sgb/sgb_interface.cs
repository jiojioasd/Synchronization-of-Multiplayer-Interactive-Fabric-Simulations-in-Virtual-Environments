using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


namespace Casms.Scenegraphbus
{
    #region Local Types

    using TTimeStampedMessage = Pair<SGBTimeStamp, Message>;

    public class Pair<T, U>
    {
        public Pair()
        {
        }

        public Pair(T first, U second)
        {
            this.First = first;
            this.Second = second;
        }

        public T First { get; set; }
        public U Second { get; set; }
    };

    public class TimestampedMessageQueue
    {
        JmBucknall.Structures.LockFreeQueue<TTimeStampedMessage> messages = new JmBucknall.Structures.LockFreeQueue<TTimeStampedMessage>();

        public virtual void Push(TTimeStampedMessage tsmsg)
        {
            messages.Enqueue(tsmsg);
        }

        public virtual bool Pop(out TTimeStampedMessage tsmsg)
        {
            return messages.Dequeue(out tsmsg);
        }

        public virtual void Push(Message m, SGBTimeStamp ts)
        {
            TTimeStampedMessage tsmsg = new TTimeStampedMessage(ts, m);
            Push(tsmsg);
        }

        public virtual bool Pop(out Message m, out SGBTimeStamp ts)
        {
            TTimeStampedMessage tsmsg;
            bool msgPresent = Pop(out tsmsg);
            if (msgPresent)
            {
                m = tsmsg.Second;
                ts = tsmsg.First;
            }
            else
            {
                m = null;
                ts = null;
            }
            return msgPresent;
        }
    }

    #endregion

    /// <summary>
    /// Helper class maintaining an interface to an SGB. This class keeps a record of shared entities and constructor callbacks, and performs some basic message handling.
    /// </summary>
    public class SGBInterface
    {
        #region Registration Methods

        /// <summary>
        /// Adds an existing ISGBEntity, such as one defined in a pre-shared scene definition, to the ledger.
        /// It is assumed the ISGBEntity is set up entirely correctly already, with no conflicts.
        /// </summary>
        /// <param name="entity"></param>
        public void RegisterEntity(ISGBEntity entity)
        {
            if (!m_entities.ContainsKey(entity.ID))
            {
                m_entities.Add(entity.ID, entity);
            }
        }

        public void UnregisterEntity(ISGBEntity entity)
        {
            if (m_entities.ContainsKey(entity.ID))
            {
                m_entities.Remove(entity.ID);
            }
        }

        #endregion

        #region Book-keeping Methods

        public ISGBEntity FindEntity(long id)
        {
            if (id > 0)
            {
                return m_entities[id];
            }
            else
            {
                return null;
            }
        }

        #endregion

        #region Network

        public void ProcessMessage(Message recv_msg)
        {
            // Add timestamp just as it enters client
            SGBTimeStamp recv_time = SGBTimeStamp.GenerateTimestampObj();
            ProcessMessage(recv_msg, recv_time); // Process immediately
        }

        public bool GetPendingMessage(out Message send_msg)
        {
            SGBTimeStamp ts;
            return m_outgoing.Pop(out send_msg, out ts); // Not using timestamp
        }

        public void EnqueueMessage(Message send_msg, int from, int to = 0)
        {
            send_msg.To = new Identifier();
            send_msg.To.Value = to; // Broadcast to everyone TODO: router to check
            send_msg.From = new Identifier();
            send_msg.From.Value = from; // From haptic/node 1 TODO: set properly "m_owner_id"?
            m_outgoing.Push(send_msg, null); // Not using timestamp
        }

        #endregion


        //-------------------------------
        // MEMBERS
        //-------------------------------
        private Dictionary<long, ISGBEntity> m_entities = new Dictionary<long, ISGBEntity>();
    

        protected TimestampedMessageQueue m_outgoing = new TimestampedMessageQueue();
        protected TimestampedMessageQueue m_incoming = new TimestampedMessageQueue();
        //-------------------------------

        //--------------------
        // RECV MSG HANDLERS
        //--------------------
        // Main entry
        void ProcessMessage(Message msg, SGBTimeStamp recv_at) // recv_at is timestamped at out side on receipt
        {
            SGBTimeStamp sent_at = null; // new SGBTimeStamp(msg.SentAt.TimeUs); // Not used

            SGBTimeStamp valid_at = null;
            if (msg.ValidAt != null)
            {
                valid_at = new SGBTimeStamp(msg.ValidAt.TimeUs);
            }

            switch (msg.Type)
            {
                case Message.Types.MESSAGETYPE.UpdateEntity:
                    ProcessMessage(msg.MsgUpdateEntity, recv_at, sent_at, valid_at, msg.From.Value, msg.MsgId.Value);
                    break;
                case Message.Types.MESSAGETYPE.UpdateCloth:
                    ProcessMessage(msg.MsgClothUpdate, recv_at, sent_at, valid_at, msg.From.Value, msg.MsgId.Value);
                    break;
                default:
                    throw new System.Exception("Unknown message type");
            }
        }

        void ProcessMessage(UpdateEntity msg, SGBTimeStamp recv_at, SGBTimeStamp sent_at, SGBTimeStamp valid_at, long from, long msg_id)
        {
            try
            {
                m_entities[msg.Id.Value].ProcessMessage(msg, from, msg_id);
            }
            catch (KeyNotFoundException)
            {
                // this just means the object doesn't exist on this system, which is a supported case
            }
        }
        void ProcessMessage(ClothStateUpdate msg, SGBTimeStamp recv_at, SGBTimeStamp sent_at, SGBTimeStamp valid_at, long from, long msg_id)
        {

            try
            {
                //Debug.Log("处理ClothStateUpdate消息");

                var keys = string.Join(",", m_entities.Keys.Select(k => k.ToString()).ToArray());
                //Debug.Log($"[SGB] ClothUpdate id={msg.Id.Value} | 实体数={m_entities.Count} | keys=[{keys}]");
                m_entities[msg.Id.Value].ProcessMessage(msg, from, msg_id);
               // m_entities[msg.Id.Value].ProcessMessage(msg, from, msg_id);
            }
            catch (KeyNotFoundException)
            {
                // this just means the object doesn't exist on this system, which is a supported case
            }
        }
    };
}
