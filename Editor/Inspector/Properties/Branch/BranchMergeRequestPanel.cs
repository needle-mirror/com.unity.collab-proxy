using System.Collections.Generic;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Common;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow;
using PlasticGui.WorkspaceWindow.MergeRequest;
using PlasticGui.WorkspaceWindow.QueryViews.Branches;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.Views.Branches.Dialogs;
using Unity.PlasticSCM.Editor.Views.MergeRequests;

namespace Unity.PlasticSCM.Editor.Inspector.Properties.Branch
{
    internal class BranchMergeRequestPanel :
        VisualElement,
        ILaunchCodeReviewWindow
    {
        internal Foldout Foldout { get { return mFoldout; } }
        internal MergeRequestInfoView InfoView { get { return mInfoView; } }
        internal VisualElement EmptyStatePanel { get { return mEmptyStatePanel; } }
        internal UnityEngine.UIElements.Label EmptyStateMessage
        {
            get { return mEmptyStateMessage; }
        }
        internal Button NewMergeRequestButton { get { return mNewMergeRequestButton; } }
        internal LoadingSpinner LoadingSpinner { get { return mLoadingSpinner; } }
        internal UnityEngine.UIElements.Label StatusLabel { get { return mStatusLabel; } }
        internal InlineProgressControls ProgressControls { get { return mProgressControls; } }

        internal BranchMergeRequestPanel(
            WorkspaceInfo wkInfo,
            IWorkspaceWindow workspaceWindow,
            EditorWindow parentWindow,
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor,
            AsyncMergeRequestLoader mergeRequestLoader)
        {
            mWkInfo = wkInfo;
            mWorkspaceWindow = workspaceWindow;
            mParentWindow = parentWindow;
            mShowDownloadPlasticExeWindow = showDownloadPlasticExeWindow;
            mProcessExecutor = processExecutor;

            mMergeRequestLoader = mergeRequestLoader;

            BuildComponents(
                out mFoldout,
                out mInfoView,
                out mEmptyStatePanel,
                out mEmptyStateMessage,
                out mNewMergeRequestButton,
                out mNewMergeRequestButtonArea,
                out mLoadingSpinner,
                out mStatusLabel,
                out mProgressControls);

            RegisterEvents();
        }

        internal void SetBranchResolverForTesting(IBranchResolver branchResolver)
        {
            mBranchResolverForTesting = branchResolver;
        }

        internal void OnEnable()
        {
            RegisterEvents();
            RefreshVisualState();
        }

        internal void OnDisable()
        {
            UnRegisterEvents();
        }

        internal void UpdateInfo(RepositorySpec repSpec, BranchInfo branchInfo)
        {
            if (BranchOperations.IsTopLevelBranch(branchInfo))
            {
                ClearInfo();
                return;
            }

            mRepSpec = repSpec;
            mCurrentBranch = branchInfo;

            mProgressControls.HideNotification();
            RefreshVisualState();
        }

        internal void ClearInfo()
        {
            mCurrentBranch = null;

            mProgressControls.HideNotification();
            RefreshVisualState();
        }

        void ILaunchCodeReviewWindow.Show(
            WorkspaceInfo wkInfo,
            RepositorySpec repSpec,
            ReviewInfo reviewInfo,
            RepObjectInfo repObjectInfo,
            bool bShowReviewChangesTab)
        {
            LaunchTool.OpenCodeReview(
                mShowDownloadPlasticExeWindow,
                mProcessExecutor,
                repSpec,
                reviewInfo.Id,
                bShowReviewChangesTab,
                isGluonMode: false);

            mMergeRequestLoader.Clean();
            RefreshVisualState();
        }

        void RegisterEvents()
        {
            mFoldout.RegisterValueChangedCallback(Foldout_ValueChanged);
            mNewMergeRequestButton.clicked += NewMergeRequestButton_Clicked;
            mMergeRequestLoader.MergeRequestsLoaded += MergeRequestLoader_LoadFinished;
            mMergeRequestLoader.MergeRequestsLoadFailed += MergeRequestLoader_LoadFinished;
        }

        void UnRegisterEvents()
        {
            mFoldout.UnregisterValueChangedCallback(Foldout_ValueChanged);
            mNewMergeRequestButton.clicked -= NewMergeRequestButton_Clicked;
            mMergeRequestLoader.MergeRequestsLoaded -= MergeRequestLoader_LoadFinished;
            mMergeRequestLoader.MergeRequestsLoadFailed -= MergeRequestLoader_LoadFinished;
        }

        void MergeRequestLoader_LoadFinished()
        {
            EditorDispatcher.Dispatch(RefreshVisualState);
        }

        void RefreshVisualState()
        {
            if (mCurrentBranch == null)
            {
                mDisplayedBranchId = -1;
                HideLoading();
                SetEmptyState(bShowEmptyStateMessage: false);
                return;
            }

            if (mMergeRequestLoader.IsLoaded(mCurrentBranch.Id))
            {
                mDisplayedBranchId = mCurrentBranch.Id;
                HideLoading();
                ShowMergeRequests(mMergeRequestLoader.GetMergeRequests(mCurrentBranch.Id));
                return;
            }

            if (mDisplayedBranchId != mCurrentBranch.Id)
            {
                mDisplayedBranchId = -1;
                SetEmptyState(bShowEmptyStateMessage: false);
            }

            string loadErrorMessage = mMergeRequestLoader.LoadErrorMessage;

            if (loadErrorMessage != null)
            {
                ShowLoadError(loadErrorMessage);
                return;
            }

            ShowLoading();

            mMergeRequestLoader.RequestMergeRequestsForBranch(mCurrentBranch.Id);
        }

        void ShowMergeRequests(List<MergeRequestData> mergeRequests)
        {
            if (mergeRequests.Count == 0)
            {
                SetEmptyState(bShowEmptyStateMessage: true);
                return;
            }

            mEmptyStatePanel.SetVisible(false);
            mInfoView.SetVisible(true);
            mInfoView.SetInfo(mRepSpec, mCurrentBranch.Name, mergeRequests);
        }

        void SetEmptyState(bool bShowEmptyStateMessage)
        {
            mInfoView.SetVisible(false);
            mEmptyStatePanel.SetVisible(true);
            mEmptyStateMessage.style.visibility = bShowEmptyStateMessage ?
                Visibility.Visible : Visibility.Hidden;
        }

        void ShowLoading()
        {
            mNewMergeRequestButtonArea.SetEnabled(false);
            mLoadingSpinner.SetVisible(true);
            mLoadingSpinner.Start();
            ShowStatusMessage(
                PlasticLocalization.Name.LoadingMergeRequests.GetString(),
                UnityStyles.Colors.SecondaryLabel);
        }

        void ShowLoadError(string message)
        {
            mNewMergeRequestButtonArea.SetEnabled(true);
            mLoadingSpinner.Stop();
            mLoadingSpinner.SetVisible(false);
            ShowStatusMessage(message, UnityStyles.Colors.RedText);
        }

        void HideLoading()
        {
            mNewMergeRequestButtonArea.SetEnabled(true);
            mLoadingSpinner.Stop();
            mLoadingSpinner.SetVisible(false);
            mStatusLabel.SetVisible(false);
        }

        void ShowStatusMessage(string message, Color color)
        {
            mStatusLabel.text = message;
            mStatusLabel.style.color = color;
            mStatusLabel.SetVisible(true);
        }

        void OpenMergeRequest(ReviewInfo mergeRequest)
        {
            LaunchTool.OpenCodeReview(
                mShowDownloadPlasticExeWindow,
                mProcessExecutor,
                mRepSpec,
                mergeRequest.Id,
                bShowReviewChangesTab: false,
                isGluonMode: false);
        }

        void NewMergeRequestButton_Clicked()
        {
            if (mCurrentBranch == null)
                return;

            CreateMergeRequestDialog.CreateMergeRequest(
                mParentWindow,
                mWkInfo,
                mRepSpec,
                mCurrentBranch,
                mWorkspaceWindow,
                this,
                mBranchResolverForTesting ?? new BranchResolver(),
                data => CreateMergeRequest.Run(
                    mWkInfo,
                    mRepSpec,
                    data,
                    mWorkspaceWindow,
                    mProgressControls,
                    this));
        }

        void Foldout_ValueChanged(ChangeEvent<bool> e)
        {
            SessionState.SetBool(FOLDOUT_KEY, e.newValue);

            UpdatePaddingBottom(e.newValue);
        }

        void UpdatePaddingBottom(bool bIsExpanded)
        {
            style.paddingBottom = bIsExpanded ?
                PADDING_BOTTOM : COLLAPSED_PADDING_BOTTOM;
        }

        void BuildComponents(
            out Foldout foldout,
            out MergeRequestInfoView infoView,
            out VisualElement emptyStatePanel,
            out UnityEngine.UIElements.Label emptyStateMessage,
            out Button newMergeRequestButton,
            out VisualElement newMergeRequestButtonArea,
            out LoadingSpinner loadingSpinner,
            out UnityEngine.UIElements.Label statusLabel,
            out InlineProgressControls progressControls)
        {
            style.flexShrink = 0;
            style.backgroundColor = UnityStyles.Colors.InspectorHeaderBackground;
            style.paddingTop = PADDING_TOP;

            infoView = new MergeRequestInfoView(OpenMergeRequest, () => { });
            infoView.style.marginRight = CONTENT_MARGIN_RIGHT;
            infoView.SetVisible(false);

            emptyStatePanel = BuildEmptyStatePanel(
                out emptyStateMessage,
                out newMergeRequestButton,
                out newMergeRequestButtonArea,
                out loadingSpinner,
                out statusLabel,
                out progressControls);

            HelpBox notificationArea = progressControls.NotificationArea;
            notificationArea.style.marginLeft = NOTIFICATION_AREA_MARGIN_LEFT;
            notificationArea.style.marginRight = CONTENT_MARGIN_RIGHT;
            notificationArea.style.marginTop = StyleKeyword.Null;
            notificationArea.style.marginBottom = StyleKeyword.Null;

            foldout = new Foldout();
            foldout.text = PlasticLocalization.Name.MergeRequestSectionTitle.GetString();
            foldout.value = SessionState.GetBool(FOLDOUT_KEY, defaultValue: true);
            AlignWithInspectorFoldouts(foldout);
            UpdatePaddingBottom(foldout.value);
            foldout.Add(infoView);
            foldout.Add(emptyStatePanel);
            foldout.Add(notificationArea);

            Add(foldout);
        }

        static void AlignWithInspectorFoldouts(Foldout foldout)
        {
            foldout.Q<Toggle>().style.marginLeft = FOLDOUT_TOGGLE_MARGIN_LEFT;
            foldout.Q(className: Foldout.checkmarkUssClassName).style.marginRight =
                FOLDOUT_CHECKMARK_MARGIN_RIGHT;
            foldout.Q(className: Foldout.textUssClassName).style.paddingTop = 0;
            foldout.contentContainer.style.marginLeft = 0;
        }

        static VisualElement BuildEmptyStatePanel(
            out UnityEngine.UIElements.Label emptyStateMessage,
            out Button newMergeRequestButton,
            out VisualElement newMergeRequestButtonArea,
            out LoadingSpinner loadingSpinner,
            out UnityEngine.UIElements.Label statusLabel,
            out InlineProgressControls progressControls)
        {
            emptyStateMessage = new UnityEngine.UIElements.Label(
                PlasticLocalization.Name.NoMergeRequestsCreatedYet.GetString());
            emptyStateMessage.style.color = UnityStyles.Colors.SecondaryLabel;
            emptyStateMessage.style.whiteSpace = WhiteSpace.Normal;
            emptyStateMessage.style.visibility = Visibility.Hidden;
            ApplyAttributesPanelEmptyStateLayout(emptyStateMessage);

            newMergeRequestButton = new Button();
            newMergeRequestButton.text =
                PlasticLocalization.Name.NewMergeRequestButton.GetString();
            ApplyAttributesPanelButtonLayout(newMergeRequestButton);

            newMergeRequestButtonArea = EntriesPacker.CreateVPanel(newMergeRequestButton);
            newMergeRequestButtonArea.style.flexShrink = 0;

            loadingSpinner = new LoadingSpinner();
            loadingSpinner.SetVisible(false);

            statusLabel = new UnityEngine.UIElements.Label();
            statusLabel.style.whiteSpace = WhiteSpace.Normal;
            statusLabel.style.flexShrink = 1;
            statusLabel.SetVisible(false);

            progressControls = new InlineProgressControls(
                new VisualElement[] { newMergeRequestButton });
            ApplyProgressLabelLayout(progressControls.ProgressLabel);

            VisualElement buttonRow = EntriesPacker.CreateHPanel(
                newMergeRequestButtonArea,
                loadingSpinner,
                statusLabel,
                progressControls.ProgressArea);
            buttonRow.style.alignItems = Align.Center;

            VisualElement result = new VisualElement();
            result.Add(emptyStateMessage);
            result.Add(buttonRow);

            return result;
        }

        static void ApplyAttributesPanelEmptyStateLayout(
            UnityEngine.UIElements.Label emptyStateMessage)
        {
            emptyStateMessage.style.minHeight = EMPTY_STATE_MIN_HEIGHT;
            emptyStateMessage.style.marginLeft = EMPTY_STATE_MARGIN_LEFT;
            emptyStateMessage.style.marginTop = EMPTY_STATE_MARGIN_TOP;
            emptyStateMessage.style.marginRight = EMPTY_STATE_MARGIN_RIGHT;
            emptyStateMessage.style.paddingLeft = EMPTY_STATE_PADDING_LEFT;
            emptyStateMessage.style.paddingTop = EMPTY_STATE_PADDING_TOP;
            emptyStateMessage.style.paddingRight = EMPTY_STATE_PADDING_RIGHT;
            emptyStateMessage.style.paddingBottom = EMPTY_STATE_PADDING_BOTTOM;
            emptyStateMessage.style.unityTextAlign = TextAnchor.MiddleLeft;
        }

        static void ApplyProgressLabelLayout(UnityEngine.UIElements.Label progressLabel)
        {
            progressLabel.style.fontSize = StyleKeyword.Null;
            progressLabel.style.marginLeft = StyleKeyword.Null;
            progressLabel.style.color = UnityStyles.Colors.SecondaryLabel;
            progressLabel.style.whiteSpace = WhiteSpace.Normal;
        }

        static void ApplyAttributesPanelButtonLayout(Button newMergeRequestButton)
        {
            newMergeRequestButton.style.height = BUTTON_HEIGHT;
            newMergeRequestButton.style.marginLeft = BUTTON_MARGIN_LEFT;
            newMergeRequestButton.style.marginTop = BUTTON_MARGIN_TOP;
            newMergeRequestButton.style.marginRight = BUTTON_MARGIN_RIGHT;
            newMergeRequestButton.style.marginBottom = BUTTON_MARGIN_BOTTOM;
            newMergeRequestButton.style.paddingLeft = BUTTON_PADDING_HORIZONTAL;
            newMergeRequestButton.style.paddingRight = BUTTON_PADDING_HORIZONTAL;
        }

        long mDisplayedBranchId = -1;
        BranchInfo mCurrentBranch;
        RepositorySpec mRepSpec;
        IBranchResolver mBranchResolverForTesting;

        readonly Foldout mFoldout;
        readonly MergeRequestInfoView mInfoView;
        readonly VisualElement mEmptyStatePanel;
        readonly UnityEngine.UIElements.Label mEmptyStateMessage;
        readonly Button mNewMergeRequestButton;
        readonly VisualElement mNewMergeRequestButtonArea;
        readonly LoadingSpinner mLoadingSpinner;
        readonly UnityEngine.UIElements.Label mStatusLabel;
        readonly InlineProgressControls mProgressControls;
        readonly AsyncMergeRequestLoader mMergeRequestLoader;
        readonly WorkspaceInfo mWkInfo;
        readonly IWorkspaceWindow mWorkspaceWindow;
        readonly EditorWindow mParentWindow;
        readonly LaunchTool.IShowDownloadPlasticExeWindow mShowDownloadPlasticExeWindow;
        readonly LaunchTool.IProcessExecutor mProcessExecutor;

        internal const string FOLDOUT_KEY = "BranchMergeRequestPanel.Foldout";

        const float PADDING_TOP = 4;
        const float PADDING_BOTTOM = 5;
        const float COLLAPSED_PADDING_BOTTOM = 9;
        const float NOTIFICATION_AREA_MARGIN_LEFT = 3;
        const float FOLDOUT_TOGGLE_MARGIN_LEFT = -1;
        const float FOLDOUT_CHECKMARK_MARGIN_RIGHT = 3;
        const float CONTENT_MARGIN_RIGHT = 4;
        const float EMPTY_STATE_MIN_HEIGHT = 28;
        const float EMPTY_STATE_MARGIN_LEFT = 4;
        const float EMPTY_STATE_MARGIN_TOP = 1;
        const float EMPTY_STATE_MARGIN_RIGHT = 4;
        const float EMPTY_STATE_PADDING_LEFT = 2;
        const float EMPTY_STATE_PADDING_TOP = 1;
        const float EMPTY_STATE_PADDING_RIGHT = 2;
        const float EMPTY_STATE_PADDING_BOTTOM = 6;
        const float BUTTON_HEIGHT = 24;
        const float BUTTON_MARGIN_LEFT = 2;
        const float BUTTON_MARGIN_TOP = 6;
        const float BUTTON_MARGIN_BOTTOM = 4;
        const float BUTTON_MARGIN_RIGHT = 4;
        const float BUTTON_PADDING_HORIZONTAL = 6;
    }
}
