using JamesFrowen.SimpleWeb;
using System;
using System.Collections.Generic;

namespace Riptide.Transports.WebSockets
{
    public class WebConnection : Connection, IEquatable<WebConnection>
    {
        public readonly WebPeer Peer;
        public readonly int Connection;

        internal WebConnection(int connection, WebPeer peer)
        {
            Connection = connection;
            Peer = peer;
        }

        protected override void Send(byte[] dataBuffer, int amount)
        {
            Peer.Send(dataBuffer, amount, Connection);
        }

        /// <inheritdoc/>
        public override bool Equals(object obj) => Equals(obj as WebConnection);

        /// <inheritdoc/>
        public bool Equals(WebConnection other)
        {
            if (other is null)
                return false;

            if (ReferenceEquals(this, other))
                return true;

            return Connection.Equals(other.Connection);
        }

        public static bool operator ==(WebConnection left, WebConnection right)
        {
            if (left is null)
            {
                if (right is null)
                    return true;

                return false; // Only the left side is null
            }

            // Equals handles case of null on right side
            return left.Equals(right);
        }

        public static bool operator !=(WebConnection left, WebConnection right) => !(left == right);

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            return Connection.GetHashCode();
        }
    }
}
