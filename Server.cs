namespace Sparky;

using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

public class Server(AddressFamily family, SocketType socketType, ProtocolType protocolType, ILogger<Worker> logger, CancellationToken stoppingToken)
{
    public event Action<Message?>? msg;
    ILogger<Worker> logger = logger;
    readonly Socket socket = new(family, socketType, protocolType);
    public readonly List<Socket> sockets = [];

    async Task AcceptConnectionsAsync()
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            Socket client = await socket.AcceptAsync();
            sockets.Add(client);
            MessageEncoder encoder = new MessageEncoder(stoppingToken);
            _ = HandleConnectionAsync(client, encoder);
        }
    }

    async Task HandleConnectionAsync(Socket client, MessageEncoder encoder)
    {
        byte[] buffer = new byte[4];
        string bufferString = "";
        while (!stoppingToken.IsCancellationRequested)
        {
            int bytesRead = await client.ReceiveAsync(buffer.AsMemory(), stoppingToken);
            if (bytesRead == 0) break;
            encoder.AddBytes([.. buffer.AsSpan(0, bytesRead)]);
            encoder.PurgeBuffer(ref bufferString);
            if (encoder.GetEndedStatus())
            {   
                Message? m = JsonSerializer.Deserialize<Message>(bufferString);
                m?.endPoint = client.RemoteEndPoint?.ToString();
                msg?.Invoke(m);
                bufferString = "";
                encoder.Enabled(true);
            }
        }
        sockets.Remove(client);
        msg?.Invoke(new Message("Client closed", Type.delivery, client.RemoteEndPoint));
        client.Close();
    }

    public async Task SendMessage(Message message, Socket client)
    {
        await socket.SendToAsync(Encoding.UTF32.GetBytes(JsonSerializer.Serialize(message) + "\0"), message.EndPoint);
    }

    public async void Start()
    {
        socket.Bind(new IPEndPoint(IPAddress.Any, 5000));
        socket.Listen();
        await AcceptConnectionsAsync();
    }
}