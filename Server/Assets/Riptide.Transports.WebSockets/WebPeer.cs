using JamesFrowen.SimpleWeb;
using UnityEngine;

namespace Riptide.Transports.WebSockets
{
    public abstract class WebPeer
    {
        public bool Secure { get; protected set; }

        protected abstract internal void Send(byte[] dataBuffer, int amount, int connection);

        public string GetScheme() => Secure ? "wss://" : "ws://";
    }
}
