using UnityEditor;
using UnityEngine.UIElements;

using PlasticGui;

namespace Unity.PlasticSCM.Editor.UI.UIElements
{
    internal class InlineProgressControls : IProgressControls
    {
        internal VisualElement ProgressArea { get { return mProgressArea; } }
        internal Label ProgressLabel { get { return mProgressLabel; } }
        internal HelpBox NotificationArea { get { return mNotificationArea; } }

        internal InlineProgressControls(VisualElement[] actionControls)
        {
            mActionControls = actionControls;

            BuildComponents();
        }

        internal void HideNotification()
        {
            ShowNotification(string.Empty, MessageType.None);
        }

        void IProgressControls.ShowProgress(string message)
        {
            HideNotification();

            EnableActionControls(false);

            UpdateProgress(message);
        }

        void IProgressControls.HideProgress()
        {
            HideNotification();

            EnableActionControls(true);

            UpdateProgress(string.Empty);
        }

        void IProgressControls.ShowError(string message)
        {
            ShowNotification(message, MessageType.Error);
        }

        void IProgressControls.ShowNotification(string message)
        {
            ShowNotification(message, MessageType.Info);
        }

        void IProgressControls.ShowSuccess(string message)
        {
            ShowNotification(message, MessageType.Info);
        }

        void IProgressControls.ShowWarning(string message)
        {
            ShowNotification(message, MessageType.Warning);
        }

        void EnableActionControls(bool enable)
        {
            foreach (VisualElement control in mActionControls)
                control.SetEnabled(enable);
        }

        void UpdateProgress(string message)
        {
            mProgressLabel.text = message;

            bool isVisible = !string.IsNullOrEmpty(message);

            mProgressArea.SetVisible(isVisible);

            if (isVisible)
                mLoadingSpinner.Start();
            else
                mLoadingSpinner.Stop();
        }

        void ShowNotification(string message, MessageType type)
        {
            ProgressControlsForDialogs.UpdateCompactHelpBox(
                mNotificationArea, message, type);

            mNotificationArea.SetVisible(!string.IsNullOrEmpty(message));
        }

        void BuildComponents()
        {
            mLoadingSpinner = new LoadingSpinner();
            mLoadingSpinner.style.flexShrink = 0;

            mProgressLabel = new Label();
            mProgressLabel.style.fontSize = PROGRESS_LABEL_FONT_SIZE;
            mProgressLabel.style.marginLeft = PROGRESS_LABEL_LEFT_MARGIN;
            mProgressLabel.style.flexShrink = 1;

            mProgressArea = EntriesPacker.CreateHPanel(mLoadingSpinner, mProgressLabel);
            mProgressArea.style.alignItems = Align.Center;
            mProgressArea.SetVisible(false);

            mNotificationArea = new HelpBox();
            ProgressControlsForDialogs.ConfigureCompactHelpBox(mNotificationArea);
            mNotificationArea.style.marginLeft = 0;
            mNotificationArea.style.marginRight = 0;
            mNotificationArea.style.marginTop = 0;
            mNotificationArea.style.marginBottom = 0;
            mNotificationArea.SetVisible(false);
        }

        VisualElement mProgressArea;
        LoadingSpinner mLoadingSpinner;
        Label mProgressLabel;
        HelpBox mNotificationArea;

        readonly VisualElement[] mActionControls;

        const int PROGRESS_LABEL_FONT_SIZE = 10;
        const float PROGRESS_LABEL_LEFT_MARGIN = 2;
    }
}
