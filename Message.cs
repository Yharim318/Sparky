namespace Sparky;

using System.Net;
using System.Net.Sockets;
using System.Text.Json.Serialization;

public class Message(string content, Type type, string? endPoint)
{
    public Type type {get; set;} = type;
    public string content {get; set;} = content;
    public DateTime time {get; set;} = DateTime.UtcNow;
    public string? endPoint {get; set;} = endPoint;
    
    [JsonIgnore]
    public IPEndPoint? EndPoint => endPoint is null ? null : IPEndPoint.Parse(endPoint);

    public string GetContent()
    {
        return content;
    }
}
public enum Type
{
        notification,
        delivery,
        beat
        
}