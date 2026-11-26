using UnityEditor;
using UnityEngine.UIElements;

using Codice.Client.Common.Authentication;
using PlasticGui;

namespace Unity.PlasticSCM.Editor.UI.UIElements
{
    class ProgressControlsForDialogs :
        VisualElement,
        IProgressControls,
        IAuthenticationProgressControls
    {
        internal class Data
        {
            internal bool IsWaitingAsyncResult;
            internal float ProgressPercent;
            internal string ProgressMessage;

            internal MessageType StatusType;
            internal string StatusMessage;

            internal void CopyInto(Data other)
            {
                other.IsWaitingAsyncResult = IsWaitingAsyncResult;
                other.ProgressPercent = ProgressPercent;
                other.ProgressMessage = ProgressMessage;
                other.StatusType = StatusType;
                other.StatusMessage = StatusMessage;
            }
        }

        internal enum StatusDisplay
        {
            Text,
            HelpBox
        }

        internal Data ProgressData { get { return mData; } }
        internal Label StatusLabel { get { return mStatusLabel; } }
        internal HelpBox StatusHelpBox { get { return mStatusHelpBox; } }
        internal Label PercentageLabel { get { return mPercentageLabel; } }
        internal Label ProgressLabel { get { return mProgressLabel; } }

        internal ProgressControlsForDialogs(
            VisualElement[] actionControls)
            : this(actionControls, StatusDisplay.Text)
        {
        }

        internal ProgressControlsForDialogs(
            VisualElement[] actionControls,
            StatusDisplay statusDisplay)
        {
            mActionControls = actionControls;
            mStatusDisplay = statusDisplay;

            InitializeLayoutAndStyles();

            BuildComponents();
        }

        internal static void ConfigureCompactHelpBox(HelpBox helpBox)
        {
            helpBox.style.minHeight = HELP_BOX_MIN_HEIGHT;
            helpBox.style.paddingTop = HELP_BOX_VERTICAL_PADDING;
            helpBox.style.paddingBottom = HELP_BOX_VERTICAL_PADDING;
        }

        internal static void UpdateCompactHelpBox(
            HelpBox helpBox,
            string message,
            MessageType type)
        {
            helpBox.text = message;
            helpBox.messageType = type.ToHelpBoxMessageType();

            VisualElement icon = helpBox.Q(className: HelpBox.iconUssClassName);

            if (icon != null)
                SetIconSize(icon);
        }

        internal void EnableActionControls(bool enable)
        {
            if (mActionControls != null)
                foreach (var control in mActionControls)
                    if (control != null)
                        control.SetEnabled(enable);
        }

        internal void ClearStatus()
        {
            CleanStatusMessage(mData);
            ForcedUpdateProgress();
        }

        void IProgressControls.HideProgress()
        {
            InternalHideProgress();
        }

        void IAuthenticationProgressControls.HideProgress()
        {
            InternalHideProgress();
        }

        void UpdatePercent()
        {
            if (mData.ProgressPercent >= 0)
                mPercentageLabel.text = string.Format("({0}%)", (int)(mData.ProgressPercent * 100));
            else
                mPercentageLabel.text = "";
        }

        void ForcedUpdateProgress()
        {
            if (mData.IsWaitingAsyncResult)
            {
                mUndefinedProgress.Show();
                mPercentageLabel.Show();
                mLoadingSpinner.Start();
                mUpdatePercentItem.Resume();
            }
            else
            {
                mUndefinedProgress.Collapse();
                mPercentageLabel.Collapse();
                mLoadingSpinner.Stop();
                mUpdatePercentItem.Pause();
            }

            if (mStatusDisplay == StatusDisplay.HelpBox)
                UpdateStatusHelpBox(mStatusHelpBox, mData);
            else
                mStatusLabel.text = mData.StatusMessage;

            mProgressLabel.text = mData.ProgressMessage;

            if (string.IsNullOrEmpty(mData.ProgressMessage))
                mProgressLabel.Collapse();
            else
                mProgressLabel.Show();
        }

        void InternalHideProgress()
        {
            EnableActionControls(true);

            mData.IsWaitingAsyncResult = false;
            mData.ProgressMessage = string.Empty;
            ForcedUpdateProgress();
        }

        void IProgressControls.ShowProgress(string message)
        {
            InternalShowProgress(message);
        }

        void IAuthenticationProgressControls.ShowProgress(string message)
        {
            InternalShowProgress(message);
        }

        void InternalShowProgress(string message)
        {
            EnableActionControls(false);

            CleanStatusMessage(mData);

            mData.IsWaitingAsyncResult = true;
            mData.ProgressPercent = -1f;
            mData.ProgressMessage = message;
            ForcedUpdateProgress();
        }

        void IProgressControls.ShowError(string message)
        {
            mData.StatusMessage = message;
            mData.StatusType = MessageType.Error;
            ForcedUpdateProgress();
        }

        void IProgressControls.ShowNotification(string message)
        {
            mData.StatusMessage = message;
            mData.StatusType = MessageType.Info;
            ForcedUpdateProgress();
        }

        void IProgressControls.ShowSuccess(string message)
        {
            mData.StatusMessage = message;
            mData.StatusType = MessageType.Info;
            ForcedUpdateProgress();
        }

        void IProgressControls.ShowWarning(string message)
        {
            mData.StatusMessage = message;
            mData.StatusType = MessageType.Warning;
            ForcedUpdateProgress();
        }

        void BuildComponents()
        {
            mUndefinedProgress = this.Q<VisualElement>("UndefinedProgress");
            mProgressLabel = this.Q<Label>("Progress");
            mStatusLabel = this.Q<Label>("Status");
            mStatusHelpBox = this.Q<HelpBox>("StatusHelpBox");
            mPercentageLabel = this.Q<Label>("Percentage");

            mLoadingSpinner = new LoadingSpinner();
            mUndefinedProgress.Add(mLoadingSpinner);

            mUpdatePercentItem = schedule.Execute(UpdatePercent).Every(UPDATE_PERCENT_INTERVAL_MS);
            mUpdatePercentItem.Pause();

            if (mStatusDisplay == StatusDisplay.HelpBox)
                mStatusLabel.Collapse();

            ConfigureCompactHelpBox(mStatusHelpBox);
        }

        void InitializeLayoutAndStyles()
        {
            this.LoadLayout(typeof(ProgressControlsForDialogs).Name);

            this.LoadStyle(typeof(ProgressControlsForDialogs).Name);
        }

        static void SetIconSize(VisualElement icon)
        {
            icon.style.width = HELP_BOX_ICON_SIZE;
            icon.style.height = HELP_BOX_ICON_SIZE;
            icon.style.minWidth = HELP_BOX_ICON_SIZE;
            icon.style.minHeight = HELP_BOX_ICON_SIZE;
        }

        static void CleanStatusMessage(Data data)
        {
            data.StatusMessage = string.Empty;
            data.StatusType = MessageType.None;
        }

        static void UpdateStatusHelpBox(HelpBox helpBox, Data data)
        {
            UpdateCompactHelpBox(helpBox, data.StatusMessage, data.StatusType);

            if (string.IsNullOrEmpty(data.StatusMessage))
                helpBox.Collapse();
            else
                helpBox.Show();
        }

        Data mData = new Data();
        VisualElement mUndefinedProgress;
        Label mProgressLabel;
        Label mStatusLabel;
        HelpBox mStatusHelpBox;
        Label mPercentageLabel;
        VisualElement[] mActionControls;
        StatusDisplay mStatusDisplay;

        LoadingSpinner mLoadingSpinner;
        IVisualElementScheduledItem mUpdatePercentItem;

        internal const float HELP_BOX_MIN_HEIGHT = 30f;

        const float HELP_BOX_ICON_SIZE = 20f;
        const float HELP_BOX_VERTICAL_PADDING = 2f;
        const long UPDATE_PERCENT_INTERVAL_MS = 100;
    }
}
