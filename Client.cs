namespace Sparky;

using System.Net;
using System.Net.Sockets;
using System.Text.Json;

public class Client(AddressFamily family, SocketType socketType, ProtocolType protocolType, ILogger<Worker> logger, CancellationToken stoppingToken)
{
    readonly Socket socket = new(family, socketType, protocolType);
    MessageEncoder encoder = new MessageEncoder();
    public async void Start()
    {
        await MessageHandler.RecieveClientConnectionAsync(encoder, socket);
    }
}