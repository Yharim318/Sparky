namespace Sparky;
public class Notifier()
{
    public static void Show(Message message)
    {
        #if WINDOWS
            new Microsoft.Toolkit.Uwp.Notifications.ToastContentBuilder()
            .AddText("Sparky")
            .AddText(message.content)
            .Show();
        #endif
    }
}