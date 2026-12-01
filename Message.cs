public class Message(string content, Type type)
{
    public Type type {get; set;} = type;
    public string content {get; set;} = content ;
    public DateTime time {get; set;} = DateTime.UtcNow;

    public string GetContent()
    {
        return content;
    }
}
public enum Type
{
        notification,
        delivery,
        
}