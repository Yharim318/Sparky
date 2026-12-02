using Microsoft.Toolkit.Uwp.Notifications;

namespace Sparky;
public class Notifier()
{
    public static void Show(Message message)
    {
        new ToastContentBuilder()
        .AddText("Sparky")
        .AddText(message.content)
        .Show();
    }
}