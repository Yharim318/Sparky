namespace Sparky;

using System.Net.Sockets;
public class Worker(ILogger<Worker> logger, IConfiguration config) : BackgroundService
{
    readonly string mode = config["mode"]?.ToLower() ?? "client";
    static string hostName = "wsl-ssh";
    public static readonly int bufferSize = 4;
    Server? server;
    Client? client;
    HeartBeat? heartbeat;
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        MessageHandler.stoppingToken = stoppingToken;
        if (mode == "server")
        {
            server = new Server(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp, logger, stoppingToken);
            server.Start();
            heartbeat = new HeartBeat(server);
            Subscribe();
            _ = heartbeat.Start(stoppingToken);
        }
        else
        {
            client = new Client(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp, logger, stoppingToken);
            client.Start();
        }
    }

    public void Subscribe()
    {
        if (server != null)
        {
            MessageHandler.serverMessageRecieved += (m) =>
            {
                if (logger.IsEnabled(LogLevel.Information))
                    logger.LogInformation("Client said: {message} as {ep}", m?.GetContent(), m?.endPoint);
                foreach (Socket socket in MessageHandler.serverClients!)
                {
                    if (socket.RemoteEndPoint?.ToString() != m?.endPoint)
                    {
                        _ = MessageHandler.SendMessage(m!, socket);
                    }
                }

                if (OperatingSystem.IsWindows())
                {
                    
                }
            };
        }
        else
        {
            
        }
    }
    public static string GetHostName() => hostName;
}