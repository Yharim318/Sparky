namespace Sparky;

using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

public class Server(AddressFamily family, SocketType socketType, ProtocolType protocolType, ILogger<Worker> logger)
{
    public event Action<Message?, Socket>? msg;
    ILogger<Worker> logger = logger;
    readonly Socket socket = new(family, socketType, protocolType);
    static readonly List<Socket> sockets = [];

    async Task AcceptConnectionsAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            Socket client = await socket.AcceptAsync(stoppingToken);
            sockets.Add(client);

            _ = HandleConnectionAsync(client, stoppingToken);
        }
    }

    async Task HandleConnectionAsync(Socket client, CancellationToken stoppingToken)
    {
        string message = "";
        List<byte> fullBuffer = [];
        byte[] buffer = new byte[4];
        string bufferString = "";
        while (!stoppingToken.IsCancellationRequested)
        {
            int bytesRead = await client.ReceiveAsync(buffer.AsMemory(), stoppingToken);
            if(bytesRead == 0) break;
            fullBuffer.AddRange(buffer.AsSpan(0, bytesRead));
            if (fullBuffer.Count >= 4)
            {
                message = Encoding.UTF32.GetString(fullBuffer.GetRange(0,4).ToArray());
                fullBuffer.RemoveRange(0,4);
                if (message.Equals("\0"))
                {
                    msg?.Invoke(JsonSerializer.Deserialize<Message>(bufferString), client);
                    bufferString = "";
                }
                else 
                    bufferString += message;
            }  
        }
        sockets.Remove(client);
        msg?.Invoke(new Message("Client closed", Type.delivery), client);
        client.Close();
    }

    public async void Start(CancellationToken stoppingToken)
    {
        socket.Bind(new IPEndPoint(IPAddress.Any, 5000));
        socket.Listen();
        await AcceptConnectionsAsync(stoppingToken);
    }
}