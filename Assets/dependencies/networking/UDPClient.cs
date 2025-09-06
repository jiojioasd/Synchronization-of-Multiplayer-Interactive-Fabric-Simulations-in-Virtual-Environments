using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Threading;
using System.Net;
using System.Net.Sockets;
//using System.IO;


namespace casms.networking
{
    using MessageFragmentStore = Dictionary<UInt32, Dictionary<byte, byte[]>>;

    /*
     * Creates a non-blocking, reliable, point-to-point connection with a single remote host.
     * 
     * An instance can either wait for a remote connection, or initiate a remote connection. This must be 
     * specified at design time, and an instance cannot do both.
     * 
     * PointToPoint must be disposed of when finished with.
     */
    public class UDPClient : INetworkConnection
    {
        public bool connected;
        private ConnectionDefinition def;
        private Socket socket;
        private Thread recvthread;
        private Thread sendthread;
        private Queue messagestosend = Queue.Synchronized(new Queue());
        private JmBucknall.Structures.LockFreeQueue<NetMessage> messagesreceived = new JmBucknall.Structures.LockFreeQueue<NetMessage>();

        private const int WSAECONNREFUSED = 10061;

        /* The recv thread will block waiting for the remote host, but the send thread needs (for performance
        reasons) to block until there is data to send. 
        The race condition to watch for regardless of what interlock is used, is that a message may be added 
        to the shared queue, then the thread released, but the message is not visible to the second thread in
        time. This is why we use a locking queue, as opposed to the lock free queue used by receive, which is 
        not deterministic. */
        private AutoResetEvent sendsignal = new AutoResetEvent(false);

        public UDPClient(ConnectionDefinition definition)
        {
            def = definition;
            recvthread = new Thread(ReceiveThreadFunction);
            recvthread.Start();
            sendthread = new Thread(SendThreadFunction);
        }

        public void Dispose()
        {
            Debug.Log(def.ToString() + " Going Away");
            sendthread.Interrupt(); // the send thread should shut down gracefully on receiving the ThreadInterruptedException, or OjectDiposedException if it is sending
            if (socket.Connected)
            {
                socket.Shutdown(SocketShutdown.Both);
            }
            socket.Close(); // the threads should shut down gracefully on recieving the OjectDiposedException
        }

        public NetMessage Receive()
        {
            return messagesreceived.Dequeue();
        }

        public void Send(NetMessage m)
        {
            messagestosend.Enqueue(m);
            sendsignal.Set();

            //casms.profiling.TracePoint.execute("UnityPointToPoint" + def.id + "SendRequestReceived(payload->payload)", new profiling.Hash(m.bytes), new profiling.Hash(m.bytes));
        }

        private void receiveBlock(byte[] msgData)
        {
            int msgReceived = 0;
            do
            {
                msgReceived += socket.Receive(msgData, msgReceived, msgData.Length - msgReceived, SocketFlags.None);
            } while ((msgData.Length - msgReceived) > 0);
        }

        byte[] m_recv_buf = new byte[MAX_DATAGRAM_SIZE];

        byte[] WaitForDatagram()
        {
            int num_recv = socket.Receive(m_recv_buf);
            if (num_recv == 0)
            {
                // the socket has been gracefully closed. this function is probably the first to find out about it.
                // signal the other thread, and return.
                throw new Exception("socketclosed");
            }

            // Is there enough for the SDatagram header to make sense
            if (num_recv > HEADER_SIZE)
            {
                return m_recv_buf; // Process this datagram
            }
            else
            {
                return null; // Ignore this datagram
            }
        }
        //    int temp = 0;
        //    pwm_byte = (byte)BitConverter.ToInt32(data, temp); temp += 4;
        //    int num_valves = BitConverter.ToInt32(data, temp); temp += 4;
        //    Array.Copy(data, temp, valve_bytes, 0, num_valves);
        // ONLY CALL AFTER RECV'D DATAGRAM

        MessageFragmentStore m_partial_msgs = new MessageFragmentStore();
        byte[] m_assembly_buf = new byte[1000000];  // FIXME: Dynamically create

        bool ProcessDatagram(byte[] data, ref NetMessage m)
        {
            int temp = 0;
            UInt32 message_id = BitConverter.ToUInt32(data, temp); temp += 4;
            byte num_fragments = data[temp]; temp += 1;
            byte fragment_id = data[temp]; temp += 1;
            UInt16 num_payload_bytes = BitConverter.ToUInt16(data, temp); temp += 2;

            bool is_complete = (num_fragments == 1);
            if (is_complete)
            {
                // Can immediately send this on
                m.header = (int)message_id; // not used
                m.bytes = new byte[num_payload_bytes];
                System.Buffer.BlockCopy(data, temp, m.bytes, 0, num_payload_bytes);
            }
            else
            {
                //// Check if any fragmented data exists
                bool is_last_fragment = false;
                if (m_partial_msgs.ContainsKey(message_id))
                {
                    is_last_fragment = (m_partial_msgs[message_id].Count + 1 == num_fragments);   // If the number of stored fragments plus this one is the same size as the num expected fragments then we have a msg
                }
                else
                {
                    m_partial_msgs.Add(message_id, new Dictionary<byte, byte[]>());
                    is_last_fragment = false;
                }
                //// Check if a complete message can be made for this msg_id
                if (is_last_fragment)
                {
                    // Still not complete... Store last fragment
                    byte[] fragment = new byte[num_payload_bytes];
                    System.Buffer.BlockCopy(data, temp, fragment, 0, num_payload_bytes);
                    m_partial_msgs[message_id][fragment_id] = fragment;

                    // Assemble message (from ordered map)
                    int assembly_pos = 0;                    
                    for (byte frag_id=1; frag_id <= m_partial_msgs[message_id].Count; frag_id++) // frag ids start from 1
                    {
                        fragment = m_partial_msgs[message_id][frag_id];               
                        System.Buffer.BlockCopy(fragment, 0, m_assembly_buf, assembly_pos, fragment.GetLength(0));
                        assembly_pos += fragment.GetLength(0); // Move along
                    }
                    int num_data = assembly_pos; // rename for clarity

                    // Can construct message
                    m.header = (int)message_id; // not used
                    m.bytes = new byte[num_data];
                    System.Buffer.BlockCopy(m_assembly_buf, 0, m.bytes, 0, num_data);

                    // Remove old
                    m_partial_msgs[message_id].Clear();
                    m_partial_msgs.Remove(message_id);

                    is_complete = true;
                }
                else
                {
                    // Still not complete... Store recv fragment
                    byte[] fragment = new byte[num_payload_bytes];
                    System.Buffer.BlockCopy(data, temp, fragment, 0, num_payload_bytes);
                    m_partial_msgs[message_id][fragment_id] = fragment;
                }
            }

            return is_complete;
        }

        /* This member is the entry point for the receive thread. This thread creates (or waits for) the connection 
        to the remote counterpart, and then continually recieves complete messages into inbox until the socket
        is closed. The correct way to terminate this thread is to close the socket, which will end any waiting. */
        private void ReceiveThreadFunction()
        {
            // make sure this block surrounds the entire function, as otherwise exceptions may disappear.
            try
            {
                connect_to();

                // ready to start sending
                sendthread.Start();

                while (true)
                {
                    byte[] data = WaitForDatagram();
                    if (data != null)
                    {
                        NetMessage m = new NetMessage();
                        bool completed_msg = ProcessDatagram(data, ref m);
                        if (completed_msg)
                        {
                            messagesreceived.Enqueue(m);
                            // Log.Debug("Complete message received");
                        }
                    }

                    //casms.profiling.TracePoint.execute("UnityPointToPointReceived(payload)", new profiling.Hash(msgData));
                }
            }
            catch (ObjectDisposedException e)
            {
                Debug.Log(def.ToString() + " Receive Shutdown.");
                Debug.LogException(e);
            }
            catch (SocketException e)
            {
                // promote any unhandled exceptions up to Unity via the Debug Log
                if (e.ErrorCode != 10004) // WSAEINTR - Interrupted blocking call on exit
                {
                    Debug.LogError("SocketException in " + def.ToString() + "(Error code: " + e.ErrorCode + ")");
                    Debug.LogException(e);
                }
                else
                {
                    Debug.Log("Todo: handle WSAEINTR message");
                }
            }
            catch (Exception e)
            {
                // promote any unhandled exceptions up to Unity via the Debug Log
                Debug.LogError("Unhandled Exception in " + def.ToString());
                Debug.LogException(e);
            }
        }

        private void PopulateAndSendDatagram(byte[] payload_buf, int offset, int num_payload_bytes, UInt32 msg_id, int num_fragments, int fragment_id)
        {
            // Conversion to bytes
            List<byte> temp = new List<byte>();
            temp.AddRange(BitConverter.GetBytes(msg_id));
            temp.Add((byte)num_fragments);
            temp.Add((byte)fragment_id);
            temp.AddRange(BitConverter.GetBytes((UInt16)num_payload_bytes));
            byte[] header_buf = temp.ToArray();

            byte[] dgram_buf = new byte[header_buf.Length + num_payload_bytes];
            System.Buffer.BlockCopy(header_buf, 0, dgram_buf, 0, header_buf.Length);
            System.Buffer.BlockCopy(payload_buf, offset, dgram_buf, header_buf.Length, num_payload_bytes);

            int num_sent = socket.Send(dgram_buf, 0, dgram_buf.Length, SocketFlags.None);
        }

        private static int HEADER_SIZE = 8;
        private static int MAX_DATAGRAM_SIZE = 1472;
        private static int MAX_DATAGRAM_PAYLOAD = MAX_DATAGRAM_SIZE - HEADER_SIZE;
        private static int MAX_FRAGMENTS = 255;
        private static int MAX_MSG_SIZE = MAX_FRAGMENTS * MAX_DATAGRAM_PAYLOAD;

        private UInt32 message_id = 0;

        private void SendMessage(NetMessage m)
        {
            int total_length = m.bytes.Length;
            if (total_length == 0)
            {
                // don't send empty messages.
            }
            else if (total_length > MAX_MSG_SIZE)
            {
                throw new Exception("NetMessage to big to send");
            }
            else
            {
                    message_id++;

                    // Slice up message to send MAX_DATAGRAM_PAYLOAD  at a time
                    int num_fragments = (int)Math.Ceiling(total_length / (double)MAX_DATAGRAM_PAYLOAD);

                    int pos_offset = 0;
                    int num_payload_bytes = 0;
                    for (int fragment_id = 1; fragment_id <= num_fragments; fragment_id++)
                    {
                        bool is_partial = (fragment_id == num_fragments);
                        if (is_partial)
                        {
                            num_payload_bytes = total_length - pos_offset;
                        }
                        else
                        {
                            num_payload_bytes = MAX_DATAGRAM_PAYLOAD;
                        }

                        // Populate datagram and send it
                        PopulateAndSendDatagram(m.bytes, pos_offset, num_payload_bytes, message_id, num_fragments, fragment_id);

                        // Move along
                        pos_offset += num_payload_bytes;
                    }
                }
            }

        /* This member is the entry point for the send thread. As this connection may wait for a remote to connect,
        send will accept and queue messages until ready. This thread will block until signalled that a connection is 
        made, or that there are new messages to transmit. */
        private void SendThreadFunction()
        {
            try
            {
                // send all the data
                do
                {
                    // waits until there is some data to send
                    sendsignal.WaitOne();

                    while (messagestosend.Count > 0)
                    {
                        NetMessage m = (NetMessage)messagestosend.Dequeue();

                        SendMessage(m);

                        //casms.profiling.TracePoint.execute("UnityPointToPointMessageSent(payload)",new profiling.Hash(m.bytes));
                    }

                } while (true);
            }
            catch(ThreadInterruptedException)
            {
                Debug.Log(def.ToString() + " Send Shutdown.");
                return;
            }
            catch(ObjectDisposedException)
            {
                Debug.Log(def.ToString() + " Send Shutdown.");
                return;
            }
            catch(Exception e)
            {
                // promote any unhandled exceptions up to Unity via the Debug Log
                Debug.LogError("Unhandled Exception in " + def.ToString());
                Debug.LogException(e);
            }
        }

        private void connect_to()
        {
            uint IOC_IN = 0x80000000;
            uint IOC_VENDOR = 0x18000000;
            uint SIO_UDP_CONNRESET = IOC_IN | IOC_VENDOR | 12;
            
            socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            socket.IOControl((int)SIO_UDP_CONNRESET, new byte[] { Convert.ToByte(false) }, null);
            IPEndPoint local_endpoint = new IPEndPoint(IPAddress.Parse(def.listen_on_ip), int.Parse(def.listen_on_port));
            IPEndPoint remote_endpoint = new IPEndPoint(IPAddress.Parse(def.send_to_ip), int.Parse(def.send_to_port));

            while (!connected)
            {
                try
                {
                    socket.Bind(local_endpoint);

                    socket.Connect(remote_endpoint);

                    connected = true;
                }
                catch (SocketException e)
                {
                    if (e.ErrorCode == WSAECONNREFUSED)
                    {
                        Thread.Sleep(250);                        
                    }
                    else
                    {
                        throw e;
                    }
                }
            }
        }

        public void Connect()
        {
            // connection occurs in constructor
        }

        public bool Open()
        {
            return socket.Connected;
        }
    }

}