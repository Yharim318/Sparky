namespace Sparky;

using System.Net.Sockets;
using System.Timers;

public class Client(AddressFamily family, SocketType socketType, ProtocolType protocolType, ILogger<Worker> logger, CancellationToken stoppingToken)
{
    readonly Socket socket = new(family, socketType, protocolType);
    MessageEncoder encoder = new MessageEncoder();
    Timer timer = new Timer(TimeSpan.FromSeconds(3)) {AutoReset = false};
    public async void Start()
    {
        timer.Elapsed += (_, _) => {MessageHandler.isConnectedToServer = false; MessageHandler.socket?.Close(); };
        timer.Start();
        MessageHandler.clientBeatRecieved += () => {timer.Stop(); timer.Start();};
        await MessageHandler.RecieveClientConnectionAsync(encoder, socket);
    }
}