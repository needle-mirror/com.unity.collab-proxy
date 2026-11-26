using System.Threading;

using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Common;
using Codice.Client.Common.EventTracking;
using Codice.CM.Common;
using PlasticGui;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.Views.Welcome;

namespace Unity.PlasticSCM.Editor.Views
{
    internal class DownloadPlasticExeDialog : PlasticDialog, DownloadAndInstallOperation.INotify
    {
        internal interface IDownloadAndInstall
        {
            void Run(
                Edition plasticEdition,
                IProgressControls progressControls,
                CancellationToken downloadCancellationToken,
                DownloadAndInstallOperation.INotify notify);
        }

        internal bool IsPlasticInstalling { get { return mIsPlasticInstalling; } }
        internal Label HeadingLabel { get { return mHeadingLabel; } }
        internal Label MessageLabel { get { return mMessageLabel; } }
        internal ProgressControlsForDialogs ProgressControls { get { return mProgressControls; } }
        internal Label ProgressLabel { get { return mProgressLabel; } }
        internal Button DownloadButton { get { return mDownloadButton; } }
        internal Button CancelButton { get { return mCancelButton; } }

        internal static ProgressControlsForDialogs.Data Show(
            RepositorySpec repSpec,
            bool isGluonMode,
            string installCloudFrom,
            string installEnterpriseFrom,
            string cancelInstallFrom,
            ProgressControlsForDialogs.Data progressData)
        {
            DownloadPlasticExeDialog dialog;

            if (HasOpenInstances<DownloadPlasticExeDialog>())
            {
                dialog = GetWindow<DownloadPlasticExeDialog>(true);
            }
            else
            {
                dialog = Create(
                    repSpec,
                    isGluonMode,
                    installCloudFrom,
                    installEnterpriseFrom,
                    cancelInstallFrom,
                    progressData,
                    EditionToken.IsCloudEdition(),
                    new PlasticExeLauncher.CheckIsExeAvailable(),
                    new DownloadAndInstall());

                dialog.Show(focusedWindow);
            }

            return progressData != null ? progressData : dialog.mProgressControls.ProgressData;
        }

        internal static DownloadPlasticExeDialog Create(
            RepositorySpec repSpec,
            bool isGluonMode,
            string installCloudFrom,
            string installEnterpriseFrom,
            string cancelInstallFrom,
            ProgressControlsForDialogs.Data progressData,
            bool bIsCloudEdition,
            PlasticExeLauncher.ICheckIsExeAvailable checkIsExeAvailable,
            IDownloadAndInstall downloadAndInstall)
        {
            DownloadPlasticExeDialog dialog = CreateInstance<DownloadPlasticExeDialog>();
            dialog.mRepSpec = repSpec;
            dialog.mIsGluonMode = isGluonMode;
            dialog.mInstallCloudFrom = installCloudFrom;
            dialog.mInstallEnterpriseFrom = installEnterpriseFrom;
            dialog.mCancelInstallFrom = cancelInstallFrom;
            dialog.mProgressData = progressData;
            dialog.mIsCloudEdition = bIsCloudEdition;
            dialog.mCheckIsExeAvailable = checkIsExeAvailable;
            dialog.mDownloadAndInstall = downloadAndInstall;
            return dialog;
        }

        protected override float DefaultWidth
        {
            get { return DIALOG_WIDTH; }
        }

        protected override string GetTitle()
        {
            return PlasticLocalization.Name.UnityVersionControl.GetString();
        }

        protected override void BuildComponents()
        {
            mHeadingLabel = CreateParagraph(
                PlasticLocalization.Name.InstallUnityVersionControl.GetString());
            mHeadingLabel.style.unityFontStyleAndWeight = FontStyle.Bold;

            mMessageLabel = CreateParagraph(
                PlasticLocalization.Name.InstallConfirmationMessage.GetString());
            mMessageLabel.style.marginTop = PARAGRAPH_SPACING;

            AddComponents(mHeadingLabel, mMessageLabel);

            mDownloadButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.DownloadAndInstall.GetString(),
                DownloadButton_Clicked);

            mCancelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CancelButton.GetString(),
                CancelButton_Clicked);

            AddButtons(mDownloadButton, mCancelButton);

            mProgressControls = new ProgressControlsForDialogs(
                new VisualElement[] { mDownloadButton });

            if (mProgressData == null)
            {
                AddFillPanelInButtonsArea(mProgressControls);
            }
            else
            {
                mProgressLabel = new Label();
                AddFillPanelInButtonsArea(mProgressLabel);
            }

            mRefreshItem = rootVisualElement.schedule
                .Execute(RefreshState)
                .Every(REFRESH_INTERVAL_MS);

            RefreshState();
        }

        void CancelButton_Clicked()
        {
            if (!mCheckIsExeAvailable.ForMode(mIsGluonMode))
                TrackFeatureUseEvent.For(mRepSpec, mCancelInstallFrom);

            if (mDownloadCancellationTokenSource != null)
            {
                mDownloadCancellationTokenSource.Cancel();
                mDownloadCancellationTokenSource = null;
                return;
            }

            CancelButtonAction();
        }

        void DownloadButton_Clicked()
        {
            mDownloadCancellationTokenSource = new CancellationTokenSource();

            if (mIsCloudEdition)
            {
                TrackFeatureUseEvent.For(mRepSpec, mInstallCloudFrom);

                mDownloadAndInstall.Run(
                    Edition.Cloud,
                    mProgressControls,
                    mDownloadCancellationTokenSource.Token,
                    this);
            }
            else
            {
                TrackFeatureUseEvent.For(mRepSpec, mInstallEnterpriseFrom);

                mDownloadAndInstall.Run(
                    Edition.Enterprise,
                    mProgressControls,
                    mDownloadCancellationTokenSource.Token,
                    this);
            }
        }

        void DownloadAndInstallOperation.INotify.InstallationStarted()
        {
            mCancelButton.SetEnabled(false);
            mIsPlasticInstalling = true;
        }

        void DownloadAndInstallOperation.INotify.InstallationFinished()
        {
            mCancelButton.SetEnabled(true);
            mIsPlasticInstalling = false;
        }

        void DownloadAndInstallOperation.INotify.DownloadStarted()
        {
        }

        void DownloadAndInstallOperation.INotify.DownloadFinished()
        {
            mDownloadCancellationTokenSource = null;
        }

        void RefreshState()
        {
            if (IsInstallationFinished())
            {
                ShowInstallationFinished();
                return;
            }

            if (mProgressData == null)
                return;

            mProgressLabel.text = GetMessageFromProgressData(mProgressData);
            UpdateButtonsStatuses();
        }

        bool IsInstallationFinished()
        {
            return mCancelButton.enabledSelf && mCheckIsExeAvailable.ForMode(mIsGluonMode);
        }

        void ShowInstallationFinished()
        {
            mRefreshItem.Pause();

            mHeadingLabel.text = PlasticLocalization.Name.UnityVersionControlInstalled.GetString();
            mCancelButton.text = PlasticLocalization.Name.CloseButton.GetString();
            mMessageLabel.style.display = DisplayStyle.None;
            mDownloadButton.style.display = DisplayStyle.None;
            mDownloadButton.SetEnabled(false);
        }

        void UpdateButtonsStatuses()
        {
            if (!string.IsNullOrEmpty(mProgressData.StatusMessage))
            {
                mCancelButton.SetEnabled(true);
                mCancelButton.text = PlasticLocalization.Name.CloseButton.GetString();
                mDownloadButton.style.display = DisplayStyle.None;
                mDownloadButton.SetEnabled(false);
                return;
            }

            if (mCheckIsExeAvailable.ForMode(mIsGluonMode))
            {
                mCancelButton.SetEnabled(true);
                return;
            }

            mDownloadButton.SetEnabled(false);
            mCancelButton.SetEnabled(false);
        }

        static string GetMessageFromProgressData(ProgressControlsForDialogs.Data data)
        {
            if (!string.IsNullOrEmpty(data.StatusMessage))
                return data.StatusMessage;

            if (data.ProgressPercent >= 0)
                return string.Format(
                    "{0} ({1}%)", data.ProgressMessage, (int)(data.ProgressPercent * 100));

            return data.ProgressMessage;
        }

        static Label CreateParagraph(string text)
        {
            Label result = new Label(text);
            result.style.whiteSpace = WhiteSpace.Normal;
            result.style.fontSize = PARAGRAPH_FONT_SIZE;
            return result;
        }

        Label mHeadingLabel;
        Label mMessageLabel;
        Label mProgressLabel;
        Button mDownloadButton;
        Button mCancelButton;
        ProgressControlsForDialogs mProgressControls;
        IVisualElementScheduledItem mRefreshItem;

        RepositorySpec mRepSpec;
        string mInstallCloudFrom;
        string mInstallEnterpriseFrom;
        string mCancelInstallFrom;
        bool mIsCloudEdition;
        bool mIsGluonMode;
        bool mIsPlasticInstalling;
        ProgressControlsForDialogs.Data mProgressData;
        CancellationTokenSource mDownloadCancellationTokenSource;

        PlasticExeLauncher.ICheckIsExeAvailable mCheckIsExeAvailable;
        IDownloadAndInstall mDownloadAndInstall;

        const float DIALOG_WIDTH = 500;
        const float PARAGRAPH_FONT_SIZE = 13;
        const float PARAGRAPH_SPACING = 20;
        const long REFRESH_INTERVAL_MS = 500;

        internal class DownloadAndInstall : IDownloadAndInstall
        {
            void IDownloadAndInstall.Run(
                Edition plasticEdition,
                IProgressControls progressControls,
                CancellationToken downloadCancellationToken,
                DownloadAndInstallOperation.INotify notify)
            {
                DownloadAndInstallOperation.Run(
                    plasticEdition,
                    progressControls,
                    downloadCancellationToken,
                    notify);
            }
        }
    }
}
