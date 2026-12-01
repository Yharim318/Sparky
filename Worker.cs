namespace Sparky;

using System.Net.Sockets;
public class Worker(ILogger<Worker> logger, IConfiguration config) : BackgroundService
{
    readonly string mode = config["mode"]?.ToLower() ?? "client";
    Server? server;
    Client? client;
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (mode == "server")
        {
            server = new Server(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp, logger);
            server.Start(stoppingToken);
            Subscribe();
        }
        else
        {
            client = new Client(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            client.Start(stoppingToken);
        }
    }

    public void Subscribe()
    {
        server?.msg += (m, sender) =>
        {
            if (logger.IsEnabled(LogLevel.Information))
                logger.LogInformation("Client said: {message} as {ep}", m?.GetContent(), sender.LocalEndPoint);
        };
    }
}
