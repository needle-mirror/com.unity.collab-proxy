using UnityEditor;
using UnityEngine.UIElements;

using Unity.PlasticSCM.Editor.UI.Progress;

namespace Unity.PlasticSCM.Editor.UI.UIElements
{
    internal class NotificationPanel : VisualElement
    {
        internal HelpBox HelpBox { get { return mHelpBox; } }

        internal NotificationPanel()
        {
            mHelpBox = new HelpBox();

            Add(mHelpBox);

            this.SetVisible(false);
        }

        internal void ShowInfo(string text, MessageType severity)
        {
            mHelpBox.text = text;
            mHelpBox.messageType = severity.ToHelpBoxMessageType();

            this.SetVisible(true);
        }

        internal void Hide()
        {
            this.SetVisible(false);
        }

        internal void Update(ProgressControlsForViews.Data progressData)
        {
            if (string.IsNullOrEmpty(progressData.NotificationMessage))
            {
                Hide();
                return;
            }

            ShowInfo(progressData.NotificationMessage, progressData.NotificationType);
        }

        readonly HelpBox mHelpBox;
    }
}
