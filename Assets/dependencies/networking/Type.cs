using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace casms.networking
{
    /// <summary>
    /// A message sent over the network. An invalid/empty message is indicated by Message.bytes being equal to null. Message.bytes should *never* be a valid array with a length of 0.
    /// </summary>
    public struct NetMessage
    {
        public int header;
        public byte[] bytes;
    }

    [Serializable]
    public enum ConnectionTypes : int
    {
        tcp_server = 0,
        tcp_client = 1,
        udp_client = 2
    };

    [Serializable]
    public struct ConnectionDefinition
    {
        public int id;
        public string listen_on_ip;
        public string listen_on_port;
        public string send_to_ip;
        public string send_to_port;
        public ConnectionTypes type;

        public override string ToString()
        {
            return "Connection " + id + " (" + type.ToString() + "/" + listen_on_ip + ":" + listen_on_port + ")" + "/"  + "(" + send_to_ip + ":" + send_to_port + ")";
        }
    }
}