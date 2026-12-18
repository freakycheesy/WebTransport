using JamesFrowen.SimpleWeb;
using Riptide.Utils;
using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;

namespace Riptide.Transports.WebSockets
{
    public class WebClient : WebPeer, IClient
    {
        private readonly TcpConfig Config;
        private readonly SimpleWebClient wsClient;
        private WebConnection wsConnection;
        public event EventHandler Connected;
        public event EventHandler ConnectionFailed;
        public event EventHandler<DataReceivedEventArgs> DataReceived;
        public event EventHandler<DisconnectedEventArgs> Disconnected;
        public WebClient(TcpConfig config, bool secure)
        {
            Config = config;
            wsClient = SimpleWebClient.Create(ushort.MaxValue, 5000, Config);
            wsClient.onConnect += OnConnect;
            wsClient.onDisconnect += OnDisconnect;
            wsClient.onData += OnData;
            wsClient.onError += OnError;
            Secure = secure;
        }

        private void OnError(Exception exception)
        {
            RiptideLogger.Log(LogType.Error, $"WSClient Error: {exception}");
        }

        private void OnData(ArraySegment<byte> segment)
        {
            DataReceived?.Invoke(this, new DataReceivedEventArgs(segment.Array, segment.Count, wsConnection));
        }

        private void OnDisconnect()
        {
            Disconnected?.Invoke(this, new DisconnectedEventArgs(wsConnection, DisconnectReason.Disconnected));
        }

        private void OnConnectionFailed()
        {
            ConnectionFailed?.Invoke(this, EventArgs.Empty);
        }

        private void OnConnect()
        {
            Connected?.Invoke(this, EventArgs.Empty);
        }

        public bool Connect(string hostAddress, out Connection connection, out string connectError)
        {
            connectError = $"Invalid host address '{hostAddress}'! IP and port should be separated by a colon, for example: '127.0.0.1:7777'.";

            var builder = new UriBuilder(GetScheme() + hostAddress);
            RiptideLogger.Log(LogType.Info, $"Connecting to {builder.Uri.ToString()}");
            try
            {
                wsClient.Connect(builder.Uri);
            }
            catch (SocketException exception)
            {
                connection = null;
                OnConnectionFailed();
                RiptideLogger.Log(LogType.Error, exception.Message);
                return false;
            }
            connection = wsConnection = new WebConnection(-1, this);
            return true;
        }

        public void Disconnect()
        {
            wsClient.Disconnect();
        }

        public void Poll()
        {
            wsClient.ProcessMessageQueue();
        }

        protected internal override void Send(byte[] dataBuffer, int amount, int connection)
        {
            wsClient.Send(new ArraySegment<byte>(dataBuffer, 0, amount));
        }
    }
}
