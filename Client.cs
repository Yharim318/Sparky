namespace Sparky;

using System.Net;
using System.Net.Sockets;
using System.Text.Json;

public class Client(AddressFamily family, SocketType socketType, ProtocolType protocolType, ILogger<Worker> logger, CancellationToken stoppingToken)
{
    readonly Socket socket = new(family, socketType, protocolType);
    MessageEncoder encoder = new MessageEncoder();
    async Task RecieveConnectionAsync()
    {
        DnsEndPoint endPoint = new("wsl-ssh", 5000);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await socket.ConnectAsync(endPoint, stoppingToken);
                await Task.WhenAll(Task.Run(HandleConnectionAsync), RecieveDataAsync());
            } catch (Exception e)
            {
                if (logger.IsEnabled(LogLevel.Information))
                    logger.LogInformation("Connection lost, attempting reconnection in 5 seconds...");
            }
            await Task.Delay(5000);
        }

        socket.Shutdown(SocketShutdown.Both);
        socket.Close();
    }
    async Task HandleConnectionAsync()
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            string? line = Console.ReadLine();
            if (line == null)
                break;
            string message = JsonSerializer.Serialize(new Message(line, Type.notification, socket.RemoteEndPoint?.ToString()));
            byte[] data;
            data = encoder.Encode(message + '\0');
            int bytesSent = await socket.SendAsync(data.AsMemory(), stoppingToken);
        }
    }
    async Task RecieveDataAsync()
    {
        byte[] buffer = new byte[4];
        string bufferString = "";
        while (!stoppingToken.IsCancellationRequested)
        {
            int bytesRead = await socket.ReceiveAsync(buffer.AsMemory(), stoppingToken);
            if (bytesRead == 0) break;
            encoder.AddBytes([.. buffer.AsSpan(0, bytesRead)]);
            encoder.PurgeBuffer(ref bufferString);
            if (encoder.GetEndedStatus())
            {   
                Message? m = JsonSerializer.Deserialize<Message>(bufferString);
                Console.WriteLine("Client {0} said {1}", m?.endPoint, m?.content);
                bufferString = "";
                encoder.Enabled(true);
            }
        }
    }
    public async void Start()
    {
        await RecieveConnectionAsync();
    }
}