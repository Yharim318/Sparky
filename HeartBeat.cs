using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Text;

namespace Sparky;
public class HeartBeat(Server server)
{
    public readonly TimeSpan timeOut = TimeSpan.FromSeconds(3);
    public readonly PeriodicTimer timer = new(TimeSpan.FromSeconds(2));
    private List<Socket>? sockets;
    private ConcurrentDictionary<Socket, DateTime> keys = new ConcurrentDictionary<Socket, DateTime>();
    public async Task Start(CancellationToken stoppingToken)
    {
        sockets = MessageHandler.serverClients;
        MessageHandler.clientConnected += (s, b) =>
        {
            if (b)
            {
                keys[s] = DateTime.UtcNow;
                _ = MessageHandler.SendMessage(new Message("ba-dump", Type.beat, s.RemoteEndPoint?.ToString()), s);
            }
            else
                keys.TryRemove(s, out _);
        };

        MessageHandler.serverBeatRecieved += async (s) =>
        {
            keys[s] = DateTime.UtcNow;
            await Task.Delay(2000);
            Message m = new Message("ba-dump", Type.beat, MessageHandler.socket?.LocalEndPoint?.ToString());
            _ = MessageHandler.SendMessage(m, s);
        };

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            DateTime now = DateTime.UtcNow;
            foreach (var (socket, beatTime) in keys)
            {
                if (now - beatTime > timeOut)
                {
                    keys.TryRemove(socket, out _);
                    Console.WriteLine($"No heartbeat from {socket.RemoteEndPoint} in too long.");
                }
            }
        }
    }
    async Task RecieveBeat(Socket socket)
    {
        MessageEncoder encoder = new MessageEncoder();
        byte[] buffer = new byte[Worker.bufferSize];
        while (!encoder.GetEndedStatus())
        {
            int bytesRead = await socket.ReceiveAsync(buffer.AsMemory());
            encoder.AddBytes([.. buffer]);
        }

    }
}