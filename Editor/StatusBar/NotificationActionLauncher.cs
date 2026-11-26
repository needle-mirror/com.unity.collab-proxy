using PlasticGui.WorkspaceWindow.NotificationBar;

namespace Unity.PlasticSCM.Editor.StatusBar
{
    internal class NotificationActionLauncher : NotificationBar.INotificationActionLauncher
    {
        void NotificationBar.INotificationActionLauncher.Launch(
            CloudServerInfo cloudServerInfo,
            string actionUrl,
            bool isContactSupportAction)
        {
            LaunchNotificationAction.For(
                cloudServerInfo,
                actionUrl,
                isContactSupportAction);
        }
    }
}
