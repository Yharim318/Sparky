using System.IO.Pipes;
using Sparky;

int msgIndex = Array.IndexOf(args, "--message");
if (msgIndex >= 0 && msgIndex + 1 < args.Length)
{
    using var pipe = new NamedPipeClientStream(".", "sparky", PipeDirection.Out);
    try
    {
        pipe.Connect(2000);
    } 
    catch (Exception)
    {
        Console.Error.WriteLine("Could not connect to Pipe");
        return 1;
    }
    using var writer = new StreamWriter(pipe) { AutoFlush = true};
    writer.WriteLine(args[msgIndex + 1]);
    return 0;
}
var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
return 0;
