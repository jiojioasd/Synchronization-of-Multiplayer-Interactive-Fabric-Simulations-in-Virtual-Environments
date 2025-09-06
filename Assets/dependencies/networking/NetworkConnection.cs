using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace casms.networking {

    public interface INetworkConnection : IDisposable
    {
        void Connect();
        NetMessage Receive();
        void Send(NetMessage m);
        bool Open();
    }

}
