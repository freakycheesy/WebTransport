using Riptide;
using Riptide.Transports.WebSockets;
using Riptide.Utils;
using System.Security.Authentication;
using UnityEngine;

public enum ServerToClientId : ushort
{
    sync = 1,
    activeScene,
    playerSpawned,
    playerMovement,
    playerHealthChanged,
    playerActiveWeaponUpdated,
    playerAmmoChanged,
    playerDied,
    playerRespawned,
    projectileSpawned,
    projectileMovement,
    projectileCollided,
    projectileHitmarker,
}

public enum ClientToServerId : ushort
{
    name = 1,
    input,
    switchActiveWeapon,
    primaryUse,
    reload,
}

public class NetworkManager : MonoBehaviour
{
    private static NetworkManager _singleton;
    public static NetworkManager Singleton
    {
        get => _singleton;
        private set
        {
            if (_singleton == null)
                _singleton = value;
            else if (_singleton != value)
            {
                Debug.Log($"{nameof(NetworkManager)} instance already exists, destroying duplicate!");
                Destroy(value);
            }
        }
    }

    public Server Server { get; private set; }
    public ushort CurrentTick { get; private set; } = 0;

    [SerializeField] private ushort port;
    [SerializeField] private ushort maxClientCount;

    JamesFrowen.SimpleWeb.TcpConfig TcpConfig => new JamesFrowen.SimpleWeb.TcpConfig(noDelay, sendTimeout, receiveTimeout);

    [Tooltip("disables nagle algorithm. lowers CPU% and latency but increases bandwidth")]
    [SerializeField] private bool noDelay = true;

    [Tooltip("Send would stall forever if the network is cut off during a send, so we need a timeout (in milliseconds)")]
    [SerializeField] private int sendTimeout = 5000;

    [Tooltip("How long without a message before disconnecting (in milliseconds)")]
    [SerializeField] private int receiveTimeout = 20000;

    [Header("Ssl Settings")]
    [Tooltip("Requires wss connections on webServer, only to be used with SSL cert.json, never with reverse proxy.\nNOTE: if sslEnabled is true clientUseWss is also true")]
    [SerializeField] private bool sslEnabled;

    [Tooltip("Path to json file that contains path to cert and its password\nUse Json file so that cert password is not included in client builds\nSee Assets/Mirror/Transports/.cert.example.Json")]
    [SerializeField] private string sslCertJson = "./cert.json";

    [Tooltip("Protocols that SSL certificate is created to support.")]
    [SerializeField] private SslProtocols sslProtocols = SslProtocols.Tls12;

    private void Awake()
    {
        Singleton = this;
    }

    private void Start()
    {
        Application.targetFrameRate = 60;

#if UNITY_EDITOR
        RiptideLogger.Initialize(Debug.Log, Debug.Log, Debug.LogWarning, Debug.LogError, false);
#else
        System.Console.Title = "Server";
        System.Console.Clear();
        Application.SetStackTraceLogType(UnityEngine.LogType.Log, StackTraceLogType.None);
        RiptideLogger.Initialize(Debug.Log, true);
#endif

        JamesFrowen.SimpleWeb.SslConfig config = JamesFrowen.SimpleWeb.SslConfigLoader.Load(sslEnabled, sslCertJson, sslProtocols);
        WebServer webServer = new WebServer(TcpConfig, config);
        Server = new Server(webServer);
        Server.ClientConnected += NewPlayerConnected;
        Server.ClientDisconnected += PlayerLeft;

        Server.Start(port, maxClientCount);

        GameLogic.Singleton.LoadScene(1);
    }

    private void FixedUpdate()
    {
        Server.Update();

        if (CurrentTick % 200 == 0)
            SendSync();

        CurrentTick++;
    }

    private void OnApplicationQuit()
    {
        Server.Stop();
    }

    private void NewPlayerConnected(object sender, ServerConnectedEventArgs e)
    {
        GameLogic.Singleton.PlayerCountChanged(e.Client.Id);
    }

    private void PlayerLeft(object sender, ServerDisconnectedEventArgs e)
    {
        if (Player.list.TryGetValue(e.Client.Id, out Player player))
            Destroy(player.gameObject);
    }

    private void SendSync()
    {
        Message message = Message.Create(MessageSendMode.Unreliable, (ushort)ServerToClientId.sync);
        message.AddUShort(CurrentTick);

        Server.SendToAll(message);
    }
}