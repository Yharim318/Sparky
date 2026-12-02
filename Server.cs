namespace Sparky;

using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

public class Server(AddressFamily family, SocketType socketType, ProtocolType protocolType, ILogger<Worker> logger, CancellationToken stoppingToken)
{
    readonly Socket socket = new(family, socketType, protocolType);
    public async void Start()
    {
        socket.Bind(new IPEndPoint(IPAddress.Any, 5000));
        socket.Listen();
        await MessageHandler.AcceptConnectionsAsync(socket);
    }
}