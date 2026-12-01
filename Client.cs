namespace Sparky;

using System.Net;
using System.Net.Sockets;
using System.Reflection.Metadata;
using System.Text;
using System.Text.Json;

public class Client(AddressFamily family, SocketType socketType, ProtocolType protocolType)
{
    readonly Socket socket = new(family, socketType, protocolType);
    async Task RecieveConnectionAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            // Socket client = await socket.ConnectAsync();
            // sockets.Add(client);
            DnsEndPoint endPoint = new("wsl-ssh", 5000);

            await socket.ConnectAsync(endPoint, stoppingToken);

            await Task.Run(() => HandleConnectionAsync(socket, stoppingToken), stoppingToken);

            socket.Shutdown(SocketShutdown.Both);
            socket.Close();
        }
    }

    async Task HandleConnectionAsync(Socket client, CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            string message = JsonSerializer.Serialize(new Message(Console.ReadLine(), Type.notification));
            byte[] data;
            if (message != null)
                data = Encoding.UTF32.GetBytes(message + '\0');
            else break;

            int bytesSent = await client.SendAsync(data.AsMemory(), stoppingToken);
        }
    }
    public async void Start(CancellationToken stoppingToken)
    {
        await RecieveConnectionAsync(stoppingToken);
    }
}