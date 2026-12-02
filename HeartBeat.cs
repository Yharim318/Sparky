using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Text;

namespace Sparky;
public class HeartBeat(Client? client, Server? server) : BackgroundService
{
    public readonly PeriodicTimer timer = new(TimeSpan.FromSeconds(2));
    public readonly Type type = (server == null) ? Type.Client : Type.Server;
    private List<Socket>? sockets;
    private ConcurrentDictionary<Socket, DateTime> keys = new ConcurrentDictionary<Socket, DateTime>();
    protected async override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (type == Type.Server) sockets = MessageHandler.serverClients;
        else sockets = [client!.socket];
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            foreach (Socket socket in sockets!)
            {
                await RecieveBeat(socket);
            }

            foreach (Socket socket in sockets)
            {
                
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
    public enum Type
    {
        Server,
        Client
    }
}