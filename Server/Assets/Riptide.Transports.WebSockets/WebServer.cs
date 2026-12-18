using JamesFrowen.SimpleWeb;
using Riptide.Utils;
using System;
using System.Collections.Generic;
using System.Security.Authentication;

namespace Riptide.Transports.WebSockets
{
    public class WebServer : WebPeer, IServer
    {
        private readonly TcpConfig Config;
        private readonly SimpleWebServer wsServer;
        private readonly Dictionary<int, WebConnection> connections = new Dictionary<int, WebConnection>();
        public ushort Port => port;
        private ushort port;

        public event EventHandler<ConnectedEventArgs> Connected;
        public event EventHandler<DataReceivedEventArgs> DataReceived;
        public event EventHandler<DisconnectedEventArgs> Disconnected;


        public WebServer(TcpConfig config, SslConfig sslConfig)
        {
            Config = config;
            Secure = sslConfig.enabled;
            //SslConfig sslConfig = SslConfigLoader.Load(Secure, sslCertJson, sslProtocols);
            wsServer = new SimpleWebServer(ushort.MaxValue, Config, ushort.MaxValue, 5000, sslConfig);
            wsServer.onConnect += OnConnect;
            wsServer.onDisconnect += OnDisconnect;
            wsServer.onData += OnData;
            wsServer.onError += OnError;
        }

        private void OnError(int connection, Exception exception)
        {
            RiptideLogger.Log(LogType.Error, $"WSServer Error: from {connection} error: {exception.Message}");
        }

        private void OnData(int connection, ArraySegment<byte> data)
        {
            DataReceived?.Invoke(this, new DataReceivedEventArgs(data.Array, data.Count, connections[connection]));
        }

        private void OnDisconnect(int connection)
        {
            var disconnectedConnection = connections[connection];
            Disconnected?.Invoke(this, new DisconnectedEventArgs(disconnectedConnection, DisconnectReason.Disconnected));
            connections.Remove(connection);
        }

        private void OnConnect(int connection)
        {
            var newConnection = new WebConnection(connection, this);
            Connected?.Invoke(this, new ConnectedEventArgs(newConnection));
            connections.Add(connection, newConnection);
        }

        public void Close(Connection connection)
        {
            var wsConnection = connection as WebConnection;
            wsServer.KickClient(wsConnection.Connection);
        }

        public void Poll()
        {
            wsServer.ProcessMessageQueue();
        }

        public void Shutdown()
        {
            connections.Clear();
            wsServer.Stop();
        }

        public void Start(ushort port)
        {
            connections.Clear();
            wsServer.Start(port);
            this.port = port;
        }

        protected internal override void Send(byte[] dataBuffer, int amount, int connection)
        {
            wsServer.SendOne(connection, new ArraySegment<byte>(dataBuffer, 0, amount));
        }
    }
}
