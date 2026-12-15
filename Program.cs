using System.IO.Pipes;
using System.Runtime.InteropServices;
using Sparky;


int msgIndex = Array.IndexOf(args, "--message");
if (msgIndex >= 0 && msgIndex + 1 < args.Length)
{

    #if WINDOWS
        AttachConsole(-1);
    #endif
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
#if WINDOWS
    var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
    var trayThread = new Thread(()=>TrayIcon.Run(lifetime));
    trayThread.SetApartmentState(ApartmentState.STA);
    trayThread.IsBackground = true;
    trayThread.Start();
#endif
host.Run();
return 0;

[DllImport("kernel32.dll")]
static extern bool AttachConsole(int dwProcessId);
