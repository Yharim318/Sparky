using System.IO.Pipes;
using System.Net;
using System.Net.Sockets;
using System.Security.Principal;
using System.Text;
using System.Text.Json;

namespace Sparky;
class MessageHandler()
{
    public static bool isConnectedToServer;
    public static CancellationToken stoppingToken;
    public static Socket? socket;
    public static readonly List<Socket>? serverClients = [];
    public static event Action<Message?>? serverMessageRecieved;
    public static event Action<Socket>? serverBeatRecieved;
    public static event Action? clientBeatRecieved;
    public static event Action<Socket, bool>? clientConnected;

    public static async Task AcceptConnectionsAsync(Socket socket)
    {
        MessageHandler.socket = socket;
        while (!stoppingToken.IsCancellationRequested)
        {
            Socket client = await MessageHandler.socket.AcceptAsync();
            serverClients!.Add(client);
            clientConnected?.Invoke(client, true);
            MessageEncoder encoder = new MessageEncoder();
            _ = HandleServerConnectionAsync(client, encoder);
        }
    }

    static async Task HandleServerConnectionAsync(Socket client, MessageEncoder encoder)
    {
        byte[] buffer = new byte[Worker.bufferSize];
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
                switch (m?.type)
                {
                    case Type.beat:
                        serverBeatRecieved?.Invoke(client);
                        break;
                    default:
                        serverMessageRecieved?.Invoke(m);
                        break;
                }
                bufferString = "";
                encoder.Enabled(true);
            }
        }
        serverClients!.Remove(client);
        serverMessageRecieved?.Invoke(new Message("Client closed", Type.delivery, client.RemoteEndPoint?.ToString()));
        client.Close();
        clientConnected?.Invoke(client, false);
    }

    public static async Task SendMessage(Message message, Socket client)
    {
        await client.SendAsync(Encoding.UTF32.GetBytes(JsonSerializer.Serialize(message) + "\0"));
    }
    /// <summary>
    /// Start the client side connection reception.
    /// DO NOT USE ON SERVER CODE
    /// </summary>
    /// <returns></returns>
    public static async Task RecieveClientConnectionAsync(MessageEncoder encoder, Socket _socket)
    {
        socket = _socket;
        DnsEndPoint endPoint = new(Worker.GetHostName(), 5000);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await socket!.ConnectAsync(endPoint, stoppingToken);
                Console.WriteLine("Connected to Server");
                isConnectedToServer = true;
                using var token = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                await Task.WhenAny(HandleConnectionAsync(encoder, token.Token), RecieveDataAsync(encoder));
                token.Cancel();
            } catch (Exception)
            {
            }
            if (!isConnectedToServer)
            {
                socket = new Socket(socket.AddressFamily, socket.SocketType, socket.ProtocolType);
            }
            await Task.Delay(50);
            
        }

        socket!.Shutdown(SocketShutdown.Both);
        socket.Close();
    }

    public static async Task HandleConnectionAsync(MessageEncoder encoder, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            using var pipe = new NamedPipeServerStream
                (
                    "sparky", 
                    PipeDirection.In, 
                    1, 
                    PipeTransmissionMode.Byte, 
                    PipeOptions.Asynchronous
                );
            await pipe.WaitForConnectionAsync(token);
            using var reader = new StreamReader(pipe);
            string? line;
            while ((line = await reader.ReadLineAsync(token)) != null)
            {
                string message = JsonSerializer.Serialize(new Message(line, Type.notification, socket!.RemoteEndPoint?.ToString()));
                byte[] data;
                data = encoder.Encode(message + '\0');
                int bytesSent = await socket.SendAsync(data.AsMemory(), token);
                
            }
        }
    }

    public static async Task RecieveDataAsync(MessageEncoder encoder)
    {
        byte[] buffer = new byte[Worker.bufferSize];
        string bufferString = "";
        while (!stoppingToken.IsCancellationRequested)
        {
            int bytesRead = await socket!.ReceiveAsync(buffer.AsMemory(), stoppingToken);
            if (bytesRead == 0) break;
            encoder.AddBytes([.. buffer.AsSpan(0, bytesRead)]);
            encoder.PurgeBuffer(ref bufferString);
            if (encoder.GetEndedStatus())
            {   
                Message m = JsonSerializer.Deserialize<Message>(bufferString)!;
                switch (m.type)
                {
                    case Type.beat:
                        clientBeatRecieved!.Invoke();
                        await SendMessage(new Message("ba-dump", Type.beat, socket.LocalEndPoint!.ToString()), socket);
                        break;
                    default:
                        Console.WriteLine("Client {0} said {1}", m?.endPoint, m?.content);
                        Notifier.Show(m!);
                        break;
                }
                bufferString = "";
                encoder.Enabled(true);
            }
        }
    }
}