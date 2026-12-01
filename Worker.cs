namespace Sparky;

using System.Net.Sockets;
public class Worker(ILogger<Worker> logger, IConfiguration config) : BackgroundService
{
    readonly string mode = config["mode"]?.ToLower() ?? "client";
    Server? server;
    Client? client;
    public static event Action<Message, Socket>? messageRecieved;
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (mode == "server")
        {
            server = new Server(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp, logger, stoppingToken);
            server.Start();
            Subscribe();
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
            server?.msg += (m) =>
            {
                if (logger.IsEnabled(LogLevel.Information))
                    logger.LogInformation("Client said: {message} as {ep}", m?.GetContent(), m?.endPoint);
                foreach (Socket socket in server.sockets)
                {
                    if (socket.RemoteEndPoint?.ToString() != m?.endPoint)
                    {
                        _ = server.SendMessage(m!, socket);
                    }
                }
            };
        }
        else
        {
            
        }
    }
}