using System;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace AlarmSharp.Managers;

public class NotificationManager
{
    public void ShowToast(string title, string content)
    {
        try
        {
            var template = ToastNotificationManager.GetTemplateContent(ToastTemplateType.ToastText02);
            var textNodes = template.GetElementsByTagName("text");
            textNodes[0].AppendChild(template.CreateTextNode(title));
            textNodes[1].AppendChild(template.CreateTextNode(content));

            var notifier = ToastNotificationManager.CreateToastNotifier("AlarmSharp");
            var notification = new ToastNotification(template);
            notification.ExpirationTime = DateTimeOffset.Now.AddMinutes(10);
            notifier.Show(notification);
        }
        catch (Exception ex)
        {
            // Fallback or log if notifications fail (e.g. not supported on this platform/context)
            // For a console app, we might just print to console, but we are in a TUI loop.
            // We'll ignore for now or let the caller handle it, but to avoid crashing the loop:
            System.Diagnostics.Debug.WriteLine($"Failed to show toast: {ex.Message}");
        }
    }
}
