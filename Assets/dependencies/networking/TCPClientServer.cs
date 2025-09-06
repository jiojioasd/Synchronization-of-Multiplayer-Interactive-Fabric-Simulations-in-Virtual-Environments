using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Threading;
using System.Net;
using System.Net.Sockets;
using System.IO;


namespace casms.networking
{
    /*
     * Creates a non-blocking, reliable, point-to-point connection with a single remote host.
     * 
     * An instance can either wait for a remote connection, or initiate a remote connection. This must be 
     * specified at design time, and an instance cannot do both.
     * 
     * PointToPoint must be disposed of when finished with.
     */
    public class TCPClient : INetworkConnection
    {
        private TCPClientServer impl;

        public TCPClient(ConnectionDefinition definition)
        {
            impl = new TCPClientServer(false, definition);
        }

        public void Connect()
        {
            impl.Connect();
        }
        public NetMessage Receive()
        {
            return impl.Receive();
        }
        public void Send(NetMessage m)
        {
            impl.Send(m);
        }
        public bool Open()
        {
            return impl.Open();
        }
        public void Dispose()
        {
            impl.Dispose();
        }
    }

    public class TCPServer : INetworkConnection
    {
        private TCPClientServer impl;

        public TCPServer(ConnectionDefinition definition)
        {
            impl = new TCPClientServer(true, definition);
        }

        public void Connect()
        {
            impl.Connect();
        }
        public NetMessage Receive()
        {
            return impl.Receive();
        }
        public void Send(NetMessage m)
        {
            impl.Send(m);
        }
        public bool Open()
        {
            return impl.Open();
        }
        public void Dispose()
        {
            impl.Dispose();
        }
    }

    public class TCPClientServer
    {
        private bool m_is_server;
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

        public TCPClientServer(bool is_server, ConnectionDefinition definition)
        {
            m_is_server = is_server;
            def = definition;
            recvthread = new Thread(ReceiveThreadFunction);
            recvthread.Start();
            sendthread = new Thread(SendThreadFunction);
            Debug.Log(def.ToString() + " Created.");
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

        private void ReceiveBlock(byte[] msgData)
        {
            int msgReceived = 0;
            do
            {
                msgReceived += socket.Receive(msgData, msgReceived, msgData.Length - msgReceived, SocketFlags.None);
            } while ((msgData.Length - msgReceived) > 0);
        }

        private void RecoverRecv()
        {
            NetMessage m;
            m.header = 0;
            m.bytes = null;
            Send(m); // Wake up sending thread so it can close
            sendthread.Join(2000); // Wait for sending thread to exit
            sendthread = new Thread(SendThreadFunction);
            ReceiveThreadFunction(); // retry - wait for new connection
        }

        /* This member is the entry point for the receive thread. This thread creates (or waits for) the connection 
        to the remote counterpart, and then continually recieves complete messages into inbox until the socket
        is closed. The correct way to terminate this thread is to close the socket, which will end any waiting. */
        private void ReceiveThreadFunction()
        {
            // make sure this block surrounds the entire function, as otherwise exceptions may disappear.
            try
            {
                if (m_is_server)
                {
                    ConnectAsServer();
                }
                else
                {
                    ConnectAsClient();
                }

                // ready to start sending
                sendthread.Start();

                while (true)
                {
                    var msgData = new byte[4];

                    ReceiveBlock(msgData);
                    int msgHeader = BitConverter.ToInt32(msgData, 0);

                    ReceiveBlock(msgData);
                    int msgLen = BitConverter.ToInt32(msgData, 0);

                    msgData = new byte[msgLen];
                    ReceiveBlock(msgData);

                    messagesreceived.Enqueue(new NetMessage() { header = msgHeader, bytes = msgData });

                    //casms.profiling.TracePoint.execute("UnityPointToPointReceived(payload)", new profiling.Hash(msgData));
                }
            }
            catch (ThreadInterruptedException)
            {
                Debug.Log(def.ToString() + " Receive Shutdown.");
                return;
            }
            catch (ThreadAbortException)
            {
                Debug.Log(def.ToString() + " Receive Shutdown.");
                return;
            }
            catch (ObjectDisposedException)
            {
                Debug.Log(def.ToString() + " Receive Shutdown.");
                return;
            }
            catch (SocketException)
            {
                Debug.Log(def.ToString() + " (SocketException)");
                return;
            }
            catch (Exception e)
            {
                // promote any unhandled exceptions up to Unity via the Debug Log
                Debug.LogError("Unhandled Exception in " + def.ToString());
                Debug.LogException(e);

                RecoverRecv();
            }
        }

        private void SendBytesBlocking(byte[] m)
        {
            Debug.Assert(m.Length > 0);

            int msgSent = 0;
            do
            {
                msgSent += socket.Send(m, msgSent, (m.Length - msgSent), SocketFlags.None);
            } while ((m.Length - msgSent) > 0);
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

                    while (messagestosend.Count > 0) {
                        NetMessage m = (NetMessage)messagestosend.Dequeue();
                        if (m.bytes == null)
                        {
                            throw new ThreadInterruptedException("resetting send thread");  // exit thread if sent a null payload
                        }
                        SendBytesBlocking(BitConverter.GetBytes(m.header));
                        SendBytesBlocking(BitConverter.GetBytes(m.bytes.Length));
                        SendBytesBlocking(m.bytes);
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
                //Debug.LogError("Unhandled Exception in " + def.ToString());
                Debug.LogException(e);
                return;
            }
        }

        private void ConnectAsClient()
        {
            socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            var ipendpoint = new IPEndPoint(IPAddress.Parse(def.send_to_ip), int.Parse(def.send_to_port));
            while (!socket.Connected)
            {
                try
                {
                    socket.Connect(ipendpoint);
                }
                catch(SocketException e)
                {
                    if(e.ErrorCode == WSAECONNREFUSED)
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

        private void ConnectAsServer()
        {
            var server = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            var ipendpoint = new IPEndPoint(IPAddress.Parse(def.listen_on_ip), int.Parse(def.listen_on_port));
            server.Bind(ipendpoint);
            server.Listen(10);
            socket = server.Accept();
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