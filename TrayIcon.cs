#if WINDOWS
using System.Drawing;
using System.Windows.Forms;

namespace Sparky;
public static class TrayIcon
{
    public static void Run(IHostApplicationLifetime lifetime)
    {
        using var stream = typeof(TrayIcon).Assembly.GetManifestResourceStream("Sparky.sparky.ico")!;
        var sync = new WindowsFormsSynchronizationContext();
        var context = new ApplicationContext();
        var menu = new ContextMenuStrip();
        menu.Items.Add("Exit", null, (_, _) => lifetime.StopApplication());

        var icon = new NotifyIcon
        {
            // Icon = SystemIcons.Application,
            Icon = new Icon(stream, SystemInformation.SmallIconSize),
            Text = "Sparky",
            ContextMenuStrip = menu,
            Visible = true,
        };
        lifetime.ApplicationStopping.Register(() =>
            sync.Post(_ => context.ExitThread(), null)
        );
        Application.Run(context);
        icon.Visible = false;

        icon.Dispose();
    }
}
#endif