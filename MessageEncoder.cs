using System.Text;

namespace Sparky;
public class MessageEncoder()
{
    bool IsEnded;
    string message = "";
    readonly List<byte> fullBuffer = [];
    string bufferString = "";
        
    /// <summary>
    /// Adds bytes to the buffer to be converted into characters
    /// </summary>
    /// <param name="bytes"></param>
    public void AddBytes(List<byte> bytes)
    {
        fullBuffer.AddRange(bytes);
        while (fullBuffer.Count >= Worker.bufferSize && !IsEnded)
        {
            message = Encoding.UTF32.GetString(fullBuffer.GetRange(0,Worker.bufferSize).ToArray());
            fullBuffer.RemoveRange(0,Worker.bufferSize);
            if (message == "\0")
            {
                IsEnded = true;
                return;
            }
            bufferString += message;
        }
    }
    /// <summary>
    /// Pushes the contents of the string buffer onto the end of the parameter string
    /// </summary>
    /// <param name="text"></param>
    //
    public void PurgeBuffer(ref string text)
    {
        text += bufferString;
        bufferString = "";
    }
    /// <summary>
    /// Enables or disables pushing of bytes into the buffer string
    /// </summary>
    /// <param name="enabled"></param>
    public void Enabled(bool enabled)
    {
        IsEnded = !enabled;
        if (IsEnded)
        {
            while (fullBuffer.Count >= Worker.bufferSize)
            {
                message = Encoding.UTF32.GetString([.. fullBuffer.GetRange(0, Worker.bufferSize)]);
                bufferString += message;
                fullBuffer.RemoveRange(0, Worker.bufferSize);
                if (message == "\0")
                    IsEnded = true;
            }
            
        }
    }
    public bool GetEndedStatus() => IsEnded;

    public byte[] Encode(string message)
    {
        return Encoding.UTF32.GetBytes(message);
    }
}