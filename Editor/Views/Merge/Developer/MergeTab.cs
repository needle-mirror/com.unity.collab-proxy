using System;
using System.Collections.Generic;
using System.IO;

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.BaseCommands;
using Codice.Client.BaseCommands.CheckIn;
using Codice.Client.BaseCommands.Config;
using Codice.Client.BaseCommands.Merge;
using Codice.Client.Commands;
using Codice.Client.Common;
using Codice.Client.Common.FsNodeReaders;
using Codice.CM.Common;
using Codice.CM.Common.Merge;
using Codice.CM.Common.Mount;
using PlasticGui;
using PlasticGui.WorkspaceWindow;
using PlasticGui.WorkspaceWindow.BranchExplorer;
using PlasticGui.WorkspaceWindow.Topbar;
using PlasticGui.WorkspaceWindow.Diff;
using PlasticGui.WorkspaceWindow.Merge;
using Unity.PlasticSCM.Editor.AssetsOverlays.Cache;
using Unity.PlasticSCM.Editor.AssetUtils;
using Unity.PlasticSCM.Editor.Settings;
using Unity.PlasticSCM.Editor.StatusBar;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Progress;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.UI.UIElements.DataGrid;
using Unity.PlasticSCM.Editor.Views.Merge.Developer.Dialogs;
using Unity.PlasticSCM.Editor.UI.UIElements.Tree;
using Unity.PlasticSCM.Editor.Views.Merge.Developer.DirectoryConflicts;

using ObjectInfo = Codice.CM.Common.ObjectInfo;

namespace Unity.PlasticSCM.Editor.Views.Merge.Developer
{
    internal class MergeTab :
        IIncomingChangesTab,
        IRefreshableView,
        IMergeView,
        IMergeViewMenuOperations,
        MergeViewFileConflictMenu.IMetaMenuOperations
    {
        internal PlasticTree Table { get { return mTreeControl; } }
        internal MergeViewMenu Menu { get { return mMenu; } }
        internal EmptyStateMessagePanel EmptyStatePanel { get { return mEmptyStatePanel; } }
        internal ToolbarSearchField SearchField { get { return mSearchField; } }
        internal Label TitleLabel { get { return mTitleLabel; } }
        internal VisualElement Root { get { return mRoot; } }
        internal IProgressControls ProgressControls { get { return mProgressControls; } }
        internal int DirectoryConflictCount { get { return mDirectoryConflictCount; } }
        internal bool IsProcessingMerge { get { return mMergeViewLogic.IsProcessingMerge; } }
        internal VisualElement ActionToolbar { get { return mActionToolbar; } }
        internal SummaryPanel SummaryPanel { get { return mSummaryPanel; } }
        internal MergeAlreadyProcessedMessagePanel MergeAlreadyProcessedMessagePanel
        {
            get { return mMergeAlreadyProcessedMessagePanel; }
        }
        internal Label MessageLabel { get { return mMessageLabel; } }
        internal Label ErrorMessageLabel { get { return mErrorMessageLabel; } }
        internal Button ProcessMergesButton { get { return mProcessMergesButton; } }
        internal Button DiscardChangesButton { get { return mDiscardChangesButton; } }
        internal Button CancelMergesButton { get { return mCancelMergesButton; } }
        internal NotificationPanel NotificationPanel { get { return mNotificationPanel; } }
        internal Label DirectoryConflictsWarningLabel
        {
            get { return mDirectoryConflictsWarningLabel; }
        }
        internal DirectoryConflictResolutionPanel DirectoryConflictResolutionPanel
        {
            get { return mDirectoryConflictResolutionPanel; }
        }

        internal static MergeTab Build(
            WorkspaceInfo wkInfo,
            RepositorySpec repSpec,
            ObjectInfo objectInfo,
            ObjectInfo ancestorChangesetInfo,
            EnumMergeType mergeType,
            ShowIncomingChangesFrom from,
            IWorkspaceWindow workspaceWindow,
            IViewSwitcher switcher,
            IHistoryViewLauncher historyViewLauncher,
            MergeViewLogic.IMergeController mergeController,
            MergeViewLogic.IGetWorkingBranch getWorkingBranch,
            CheckShelvedChanges.IUpdateShelvedChangesNotification updateShelvedChangesNotification,
            IRefreshView refreshView,
            IAssetStatusCache assetStatusCache,
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor,
            IPendingChangesUpdater pendingChangesUpdater,
            IncomingChangesUpdater incomingChangesUpdater,
            IShelvedChangesUpdater shelvedChangesUpdater,
            PlasticNotifier plasticNotifier,
            WindowStatusBar windowStatusBar,
            IGetUVCSWindow parentWindow,
            bool isIncomingMerge,
            bool isMergeFinished,
            bool showDiscardChangesButton,
            Action closeMergeViewAction)
        {
            MergeTab mergeTab = new MergeTab(
                wkInfo,
                repSpec,
                objectInfo,
                ancestorChangesetInfo,
                mergeType,
                from,
                workspaceWindow,
                switcher,
                historyViewLauncher,
                mergeController,
                getWorkingBranch,
                updateShelvedChangesNotification,
                refreshView,
                assetStatusCache,
                showDownloadPlasticExeWindow,
                processExecutor,
                pendingChangesUpdater,
                incomingChangesUpdater,
                shelvedChangesUpdater,
                plasticNotifier,
                windowStatusBar,
                parentWindow,
                isIncomingMerge,
                isMergeFinished,
                showDiscardChangesButton,
                closeMergeViewAction);

            if (!isMergeFinished)
                ((IRefreshableView)mergeTab).Refresh();

            return mergeTab;
        }

        internal static MergeTab BuildFromCalculatedMerge(
            WorkspaceInfo wkInfo,
            RepositorySpec repSpec,
            ObjectInfo objectInfo,
            ObjectInfo ancestorChangesetInfo,
            EnumMergeType mergeType,
            ShowIncomingChangesFrom from,
            IWorkspaceWindow workspaceWindow,
            IViewSwitcher switcher,
            IHistoryViewLauncher historyViewLauncher,
            MergeViewLogic.IMergeController mergeController,
            MergeViewLogic.IGetWorkingBranch getWorkingBranch,
            CheckShelvedChanges.IUpdateShelvedChangesNotification updateShelvedChangesNotification,
            IRefreshView refreshView,
            IAssetStatusCache assetStatusCache,
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor,
            IPendingChangesUpdater pendingChangesUpdater,
            IncomingChangesUpdater incomingChangesUpdater,
            IShelvedChangesUpdater shelvedChangesUpdater,
            PlasticNotifier plasticNotifier,
            WindowStatusBar windowStatusBar,
            IGetUVCSWindow parentWindow,
            CalculatedMergeResult calculatedMergeResult,
            bool isIncomingMerge,
            bool isMergeFinished,
            bool showDiscardChangesButton,
            Action closeMergeViewAction)
        {
            MergeTab mergeTab = new MergeTab(
                wkInfo,
                repSpec,
                objectInfo,
                ancestorChangesetInfo,
                mergeType,
                from,
                workspaceWindow,
                switcher,
                historyViewLauncher,
                mergeController,
                getWorkingBranch,
                updateShelvedChangesNotification,
                refreshView,
                assetStatusCache,
                showDownloadPlasticExeWindow,
                processExecutor,
                pendingChangesUpdater,
                incomingChangesUpdater,
                shelvedChangesUpdater,
                plasticNotifier,
                windowStatusBar,
                parentWindow,
                isIncomingMerge,
                isMergeFinished,
                showDiscardChangesButton,
                closeMergeViewAction);

            mergeTab.mMergeViewLogic.CalculateMergeFromMergeResult(calculatedMergeResult);

            mergeTab.ProcessAllMerges();

            return mergeTab;
        }

        MergeTab(
            WorkspaceInfo wkInfo,
            RepositorySpec repSpec,
            ObjectInfo objectInfo,
            ObjectInfo ancestorChangesetInfo,
            EnumMergeType mergeType,
            ShowIncomingChangesFrom from,
            IWorkspaceWindow workspaceWindow,
            IViewSwitcher switcher,
            IHistoryViewLauncher historyViewLauncher,
            MergeViewLogic.IMergeController mergeController,
            MergeViewLogic.IGetWorkingBranch getWorkingBranch,
            CheckShelvedChanges.IUpdateShelvedChangesNotification updateShelvedChangesNotification,
            IRefreshView refreshView,
            IAssetStatusCache assetStatusCache,
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor,
            IPendingChangesUpdater pendingChangesUpdater,
            IncomingChangesUpdater incomingChangesUpdater,
            IShelvedChangesUpdater shelvedChangesUpdater,
            PlasticNotifier plasticNotifier,
            WindowStatusBar windowStatusBar,
            IGetUVCSWindow parentWindow,
            bool isIncomingMerge,
            bool isMergeFinished,
            bool showDiscardChangesButton,
            Action closeMergeViewAction)
        {
            mWkInfo = wkInfo;
            mRepSpec = repSpec;
            mObjectInfo = objectInfo;
            mAncestorObjectInfo = ancestorChangesetInfo;
            mMergeType = mergeType;
            mFrom = from;
            mWorkspaceWindow = workspaceWindow;
            mSwitcher = switcher;
            mHistoryViewLauncher = historyViewLauncher;
            mMergeController = mergeController;
            mUpdateShelvedChangesNotification = updateShelvedChangesNotification;
            mShelvedChangesUpdater = shelvedChangesUpdater;
            mRefreshView = refreshView;
            mAssetStatusCache = assetStatusCache;
            mShowDownloadPlasticExeWindow = showDownloadPlasticExeWindow;
            mProcessExecutor = processExecutor;
            mWindowStatusBar = windowStatusBar;
            mParentWindow = parentWindow;
            mIsIncomingMerge = isIncomingMerge;
            mIsMergeFinished = isMergeFinished;
            mShowDiscardChangesButton = showDiscardChangesButton;
            mCloseMergeViewAction = closeMergeViewAction;

            mGuiMessage = new UnityPlasticGuiMessage();

            mEmptyStatePanel = new EmptyStateMessagePanel();

            mIsMergeTo = MergeTypeClassifier.IsMergeTo(mergeType);

            mEnableFiltering = mMergeController.IsShelvesetMerge();

            BuildComponents(
                mWkInfo,
                mIsIncomingMerge,
                mIsMergeTo,
                mMergeController.IsShelvesetMerge());

            mTitleLabel.text = MergeViewTitle.Get(objectInfo, ancestorChangesetInfo, mergeType);

            mMergeDialogParameters = PlasticGui.WorkspaceWindow.Merge.MergeSourceBuilder.
                BuildMergeDialogParameters(mergeType, mRepSpec);

            mMergeController.SetMergeDialogParameters(mMergeDialogParameters);

            mProgressControls = new ProgressControlsForViews();

            mDelayedClearUpdateSuccessAction = new DelayedActionBySecondsRunner(
                DelayedClearUpdateSuccess,
                UnityConstants.NOTIFICATION_CLEAR_INTERVAL);

            mMergeViewLogic = new MergeViewLogic(
                mWkInfo,
                mRepSpec,
                mergeType,
                mIsIncomingMerge,
                mMergeController,
                getWorkingBranch,
                plasticNotifier,
                from,
                mEnableFiltering ? new MergeViewCheckedStateManager() : null,
                pendingChangesUpdater,
                incomingChangesUpdater,
                shelvedChangesUpdater,
                null,
                this,
                NewChangesInWk.Build(mWkInfo, new BuildWorkspacekIsRelevantNewChange()),
                mProgressControls,
                null,
                new ApplyShelveReport(mParentWindow));
        }

        internal void OnEnable()
        {
            mTreeControl.OnEnable();

            RegisterHeaderEvents();
            RegisterTreeEvents();

            if (mDirectoryConflictResolutionPanel != null)
                mDirectoryConflictResolutionPanel.OnEnable();
        }

        internal void OnDisable()
        {
            mTreeControl.OnDisable();

            UnRegisterHeaderEvents();
            UnRegisterTreeEvents();

            if (mDirectoryConflictResolutionPanel != null)
                mDirectoryConflictResolutionPanel.OnDisable();
        }

        internal SerializableMergeTabState GetSerializableState()
        {
            return new SerializableMergeTabState(
                mRepSpec,
                mObjectInfo,
                mAncestorObjectInfo,
                mMergeType,
                mFrom,
                mIsIncomingMerge,
                mIsMergeFinished);
        }

        void RegisterTreeEvents()
        {
            mTreeControl.TreeView.selectionChanged += OnTreeSelectionChanged;
            mTreeControl.RegisterCallback<KeyDownEvent>(OnTreeKeyDown);
            mTreeControl.RegisterCallback<ContextClickEvent>(OnTreeContextClick);
            mTreeControl.RegisterCallback<ContextualMenuPopulateEvent>(
                OnTreePopulateContextMenu);
        }

        void RegisterHeaderEvents()
        {
            mSearchField.RegisterValueChangedCallback(SearchField_OnValueChanged);
            mSearchField.RegisterCallback<KeyDownEvent>(
                SearchField_OnKeyDown, TrickleDown.TrickleDown);
            mRoot.RegisterCallback<KeyDownEvent>(Content_OnKeyDown);
        }

        void UnRegisterTreeEvents()
        {
            mTreeControl.TreeView.selectionChanged -= OnTreeSelectionChanged;
            mTreeControl.UnregisterCallback<KeyDownEvent>(OnTreeKeyDown);
            mTreeControl.UnregisterCallback<ContextClickEvent>(OnTreeContextClick);
            mTreeControl.UnregisterCallback<ContextualMenuPopulateEvent>(
                OnTreePopulateContextMenu);
        }

        void UnRegisterHeaderEvents()
        {
            mSearchField.UnregisterValueChangedCallback(SearchField_OnValueChanged);
            mSearchField.UnregisterCallback<KeyDownEvent>(
                SearchField_OnKeyDown, TrickleDown.TrickleDown);
            mRoot.UnregisterCallback<KeyDownEvent>(Content_OnKeyDown);
        }

        internal void Update()
        {
            mProgressControls.UpdateProgress(mParentWindow.Get());

            bool bIsOperationRunning = mProgressControls.IsOperationRunning();

            UpdateProgressOverlay(bIsOperationRunning);

            mNotificationPanel.Update(mProgressControls.ProgressData);

            UpdateContentVisibility(bIsOperationRunning);
        }

        internal void AutoRefresh()
        {
            mMergeViewLogic.AutoRefresh();
        }

        internal void ProcessMergeForTesting()
        {
            ProcessMerges(
                new List<string>(),
                GetCheckedPaths(mEnableFiltering, mMergeChangesTree),
                null,
                mMergeDialogParameters.Options.Contributor);
        }

        internal void SetLaunchToolForTesting(
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor)
        {
            mShowDownloadPlasticExeWindow = showDownloadPlasticExeWindow;
            mProcessExecutor = processExecutor;
        }

        internal void ResolveDirectoryConflict(MergeChangeInfo conflict)
        {
            ConflictResolutionState state;

            if (!mConflictResolutionStates.TryGetValue(conflict.DirectoryConflict, out state))
                return;

            List<DirectoryConflictResolutionData> conflictResolutions =
                new List<DirectoryConflictResolutionData>();

            AddConflictResolution(
                conflict,
                state.ResolveAction,
                state.RenameValue,
                conflictResolutions);

            MergeChangeInfo metaConflict =
                mMergeTree.GetMetaChange(conflict);

            if (metaConflict != null)
            {
                AddConflictResolution(
                    metaConflict,
                    state.ResolveAction,
                    MetaPath.GetMetaPath(state.RenameValue),
                    conflictResolutions);
            }

            if (state.IsApplyActionsForNextConflictsChecked)
            {
                foreach (MergeChangeInfo otherConflict in
                    MergeSelection.GetSelectedMergeChanges(mTreeControl))
                {
                    AddConflictResolution(
                        otherConflict,
                        state.ResolveAction,
                        state.RenameValue,
                        conflictResolutions);
                }
            }

            mMergeViewLogic.ResolveDirectoryConflicts(conflictResolutions);
        }

        bool IIncomingChangesTab.IsVisible{ get; set; }

        void IIncomingChangesTab.OnEnable()
        {
            OnEnable();
        }

        void IIncomingChangesTab.OnDisable()
        {
            OnDisable();
        }

        void IIncomingChangesTab.Update()
        {
            Update();
        }

        void IIncomingChangesTab.AutoRefresh()
        {
            AutoRefresh();
        }

        void IRefreshableView.Refresh()
        {
            mMergeViewLogic.Refresh();
        }

        void IMergeView.UpdateTitle(string title)
        {
            mTitleLabel.text = title;
        }

        void IMergeView.UpdateData(
            MergeChangesTree mergeChangesTree,
            ExplainMergeData explainMergeData,
            MergeSolvedFileConflicts solvedFileConflicts,
            bool isIncomingMerge,
            bool isMergeTo,
            bool mergeHasFinished)
        {
            HideMessage();

            ShowProcessMergesButton(
                MergeViewTexts.GetProcessMergesButtonText(
                    MergeChangesTreeParser.HasFileConflicts(mergeChangesTree),
                    mIsIncomingMerge,
                    mIsMergeTo));

            mMergeChangesTree = mergeChangesTree;
            mSolvedFileConflicts = solvedFileConflicts;

            mConflictResolutionStates.Clear();

            UpdateFileConflictsTree(mergeChangesTree);

            UpdateOverview(mergeChangesTree, solvedFileConflicts);

            UpdateActionToolbar();
        }

        void IMergeView.UpdateSolvedDirectoryConflicts()
        {
            if (mMergeChangesTree == null)
                return;

            mDirectoryConflictCount = MergeChangesTreeParser.GetUnsolvedDirectoryConflictsCount(
                mMergeChangesTree);

            mTreeControl.RefreshRows();

            UpdateActionToolbar();
        }

        void IMergeView.UpdateSolvedFileConflicts(
            MergeSolvedFileConflicts solvedFileConflicts)
        {
            mSolvedFileConflicts = solvedFileConflicts;

            if (mMergeChangesTree != null)
            {
                mFileConflictCount = MergeChangesTreeParser.GetUnsolvedFileConflictsCount(
                    mMergeChangesTree, solvedFileConflicts);
            }

            mTreeControl.RefreshRows();

            UpdateActionToolbar();
        }

        void IMergeView.ShowMessage(
            string title,
            string message,
            bool isErrorMessage)
        {
            if (isErrorMessage)
            {
                mErrorMessageLabel.text = message;
                mIsErrorMessageLabelVisible = true;
                UpdateActionToolbar();
                return;
            }

            mMessageLabel.text = message;
            mIsMessageLabelVisible = true;
            mIsMergeFinished = MergeViewTexts.IsMergeAlreadyProcessedMessage(message);

            UpdateActionToolbar();
        }

        string IMergeView.GetComments(out bool bCancel)
        {
            bCancel = false;
            return string.Empty;
        }

        ObjectInfo IMergeView.GetObjectInfo()
        {
            return mObjectInfo;
        }

        void IMergeView.DisableProcessMergesButton()
        {
            mIsProcessMergesButtonEnabled = false;

            UpdateActionToolbar();
        }

        void IMergeView.EnableResolveDirectoryConflictsControls()
        {
            UpdateResolveDirectoryConflictsControlsEnablement(true);
        }

        void IMergeView.DisableResolveDirectoryConflictsControls()
        {
            UpdateResolveDirectoryConflictsControlsEnablement(false);
        }

        void IMergeView.ShowCancelButton()
        {
            mCancelMergesButton.SetVisible(true);
            mCancelMergesButton.SetEnabled(true);
        }

        void IMergeView.HideCancelButton()
        {
            mCancelMergesButton.SetVisible(false);
            mCancelMergesButton.SetEnabled(false);
        }

        void IMergeViewMenuOperations.MergeContributors()
        {
            ProcessMerges(
                MergeSelection.GetPathsFromSelectedFileConflictsIncludingMeta(
                    mTreeControl, mMergeTree),
                GetCheckedPaths(mEnableFiltering, mMergeChangesTree),
                PlasticExeLauncher.BuildForMergeSelectedFiles(mWkInfo, false, mShowDownloadPlasticExeWindow),
                MergeContributorType.MergeContributors);
        }

        void IMergeViewMenuOperations.MergeKeepingSourceChanges()
        {
            ProcessMerges(
                MergeSelection.GetPathsFromSelectedFileConflictsIncludingMeta(
                    mTreeControl, mMergeTree),
                GetCheckedPaths(mEnableFiltering, mMergeChangesTree),
                null,
                MergeContributorType.KeepSource);
        }

        void IMergeViewMenuOperations.MergeKeepingWorkspaceChanges()
        {
            ProcessMerges(
                MergeSelection.GetPathsFromSelectedFileConflictsIncludingMeta(
                    mTreeControl, mMergeTree),
                GetCheckedPaths(mEnableFiltering, mMergeChangesTree),
                null,
                MergeContributorType.KeepDestination);
        }

        SelectedMergeChangesGroupInfo IMergeViewMenuOperations.GetSelectedMergeChangesGroupInfo()
        {
            return MergeSelection.GetSelectedGroupInfo(mTreeControl, mIsIncomingMerge);
        }

        void IMergeViewMenuOperations.DiffSourceWithDestination()
        {
            MergeChangeInfo mergeChange = MergeSelection.
                GetSingleSelectedMergeChange(mTreeControl);

            if (mergeChange == null)
                return;

            if (mergeChange.DirectoryConflict != null)
            {
                DiffSourceWithDestinationForDirectoryConflict(
                    mShowDownloadPlasticExeWindow,
                    mergeChange,
                    mWkInfo,
                    mIsIncomingMerge);
                return;
            }

            DiffSourceWithDestinationForFileConflict(
                mShowDownloadPlasticExeWindow,
                mergeChange,
                mWkInfo,
                mIsIncomingMerge);
        }

        void IMergeViewMenuOperations.DiffDestinationWithAncestor()
        {
            MergeChangeInfo mergeChange = MergeSelection.
                GetSingleSelectedMergeChange(mTreeControl);

            if (mergeChange == null)
                return;

            if (mergeChange.DirectoryConflict != null)
            {
                DiffDestinationWithAncestorForDirectoryConflict(
                    mShowDownloadPlasticExeWindow,
                    mergeChange,
                    mWkInfo,
                    mIsIncomingMerge);
                return;
            }

            DiffDestinationWithAncestorForFileConflict(
                mShowDownloadPlasticExeWindow,
                mergeChange,
                mWkInfo);
        }

        void IMergeViewMenuOperations.DiffSourceWithAncestor()
        {
            MergeChangeInfo mergeChange = MergeSelection.
                GetSingleSelectedMergeChange(mTreeControl);

            if (mergeChange == null)
                return;

            if (mergeChange.DirectoryConflict != null)
            {
                DiffSourceWithAncestorForDirectoryConflict(
                    mShowDownloadPlasticExeWindow,
                    mergeChange,
                    mWkInfo,
                    mIsIncomingMerge);
                return;
            }

            DiffSourceWithAncestorForFileConflict(
                mShowDownloadPlasticExeWindow,
                mergeChange,
                mWkInfo);
        }

        void IMergeViewMenuOperations.OpenSrcRevision()
        {
            MergeChangeInfo mergeChange = MergeSelection.
                GetSingleSelectedMergeChange(mTreeControl);

            if (mergeChange == null)
                return;

            OpenRevision.ForDifference(mRepSpec, mergeChange.DirectoryConflict.SrcDiff);
        }

        void IMergeViewMenuOperations.OpenDstRevision()
        {
            MergeChangeInfo mergeChange = MergeSelection.
                GetSingleSelectedMergeChange(mTreeControl);

            if (mergeChange == null)
                return;

            OpenRevision.ForDifference(mRepSpec, mergeChange.DirectoryConflict.DstDiff);
        }

        void IMergeViewMenuOperations.CopyFilePath(bool relativePath)
        {
            EditorGUIUtility.systemCopyBuffer = GetFilePathList.FromMergeChangeInfos(
                MergeSelection.GetSelectedMergeChanges(mTreeControl),
                relativePath,
                mWkInfo.ClientPath);
        }

        void MergeViewFileConflictMenu.IMetaMenuOperations.ShowHistory()
        {
            MergeChangeInfo mergeChangeInfo =
                MergeSelection.GetSingleSelectedMergeChange(mTreeControl);
            MergeChangeInfo metaChangeInfo = mMergeTree.GetMetaChange(mergeChangeInfo);
            RevisionInfo revInfo = mergeChangeInfo.GetRevision();

            mHistoryViewLauncher.ShowHistoryView(
                metaChangeInfo.GetMount().RepSpec,
                revInfo.ItemId,
                metaChangeInfo.GetPath(),
                revInfo.Type == EnumRevisionType.enDirectory);
        }

        void MergeViewFileConflictMenu.IMetaMenuOperations.ShowAnnotate()
        {
            MergeChangeInfo mergeChangeInfo =
                MergeSelection.GetSingleSelectedMergeChange(mTreeControl);
            MergeChangeInfo metaChangeInfo = mMergeTree.GetMetaChange(mergeChangeInfo);
            RevisionInfo revInfo = metaChangeInfo.GetRevision();
            string cmPath = metaChangeInfo.GetPath();

            if (!AnnotateItemCheck.CanBeAnnotated(
                    GlobalConfig.Instance,
                    mWkInfo,
                    string.Empty,
                    Path.GetFileName(cmPath),
                    Path.GetExtension(cmPath),
                    revInfo))
            {
                AnnotateItemCheck.ShowCantAnnotateAlert();
                return;
            }

            LaunchTool.OpenAnnotate(
                mShowDownloadPlasticExeWindow,
                mProcessExecutor,
                mWkInfo,
                metaChangeInfo.GetMount().RepSpec,
                revInfo,
                cmPath);
        }

        void MergeViewFileConflictMenu.IMetaMenuOperations.DiffDestinationWithAncestor()
        {
            MergeChangeInfo mergeChange = MergeSelection.
                GetSingleSelectedMergeChange(mTreeControl);

            if (mergeChange == null)
                return;

            DiffDestinationWithAncestorForFileConflict(
                mShowDownloadPlasticExeWindow,
                mMergeTree.GetMetaChange(mergeChange),
                mWkInfo);
        }

        void IMergeViewMenuOperations.ShowHistory()
        {
            MergeChangeInfo mergeChangeInfo =
                MergeSelection.GetSingleSelectedMergeChange(mTreeControl);
            RevisionInfo revInfo = mergeChangeInfo.GetRevision();

            mHistoryViewLauncher.ShowHistoryView(
                mergeChangeInfo.GetMount().RepSpec,
                revInfo.ItemId,
                mergeChangeInfo.GetPath(),
                revInfo.Type == EnumRevisionType.enDirectory);
        }

        void MergeViewFileConflictMenu.IMetaMenuOperations.DiffSourceWithAncestor()
        {
            MergeChangeInfo mergeChange = MergeSelection.
                GetSingleSelectedMergeChange(mTreeControl);

            if (mergeChange == null)
                return;

            DiffSourceWithAncestorForFileConflict(
                mShowDownloadPlasticExeWindow,
                mMergeTree.GetMetaChange(mergeChange),
                mWkInfo);
        }

        void MergeViewFileConflictMenu.IMetaMenuOperations.DiffSourceWithDestination()
        {
            MergeChangeInfo mergeChange = MergeSelection.
                GetSingleSelectedMergeChange(mTreeControl);

            if (mergeChange == null)
                return;

            DiffSourceWithDestinationForFileConflict(
                mShowDownloadPlasticExeWindow,
                mMergeTree.GetMetaChange(mergeChange),
                mWkInfo,
                mIsIncomingMerge);
        }

        bool MergeViewFileConflictMenu.IMetaMenuOperations.SelectionHasMeta()
        {
            return MergeSelection.SelectionHasMeta(mTreeControl, mMergeTree);
        }

        void OnTreeSelectionChanged(IEnumerable<object> selectedItems)
        {
            UpdateActionToolbar();
        }

        void OnTreeKeyDown(KeyDownEvent evt)
        {
            ProcessDataGridEvent.KeyDown(mMenu.ProcessKeyActionIfNeeded, evt);
        }

        void OnTreeContextClick(ContextClickEvent evt)
        {
            if (!mTreeControl.HasSelectedRows())
                return;

            ProcessDataGridEvent.ContextRequested(mTreeControl, evt);
        }

        void OnTreePopulateContextMenu(ContextualMenuPopulateEvent evt)
        {
            ProcessDataGridEvent.PopulateContextMenu(mMenu, evt);
        }

        void SearchField_OnValueChanged(ChangeEvent<string> evt)
        {
            mSearchText = evt.newValue;
            mDelayedFilterAction.Run();
        }

        void UpdateOverview(
            MergeChangesTree mergeChangesTree,
            MergeSolvedFileConflicts solvedFileConflicts)
        {
            mChangesSummary = MergeChangesTreeParser.
                GetChangesToApplySummary(mergeChangesTree);

            mFileConflictCount = MergeChangesTreeParser.GetUnsolvedFileConflictsCount(
                mergeChangesTree, solvedFileConflicts);

            mDirectoryConflictCount = MergeChangesTreeParser.GetUnsolvedDirectoryConflictsCount(
                mergeChangesTree);
        }

        void SearchField_OnKeyDown(KeyDownEvent evt)
        {
            ToolbarSearchFieldKeys.OnSearchFieldKeyDown(
                evt, mSearchField, SearchField_OnDownOrUpArrowKeyPressed);
        }

        void Content_OnKeyDown(KeyDownEvent evt)
        {
            ToolbarSearchFieldKeys.OnContentKeyDown(evt, mSearchField);
        }

        void SearchField_OnDownOrUpArrowKeyPressed()
        {
            mTreeControl.FocusTree();

            if (mTreeControl.HasSelectedRows() || mMergeTree == null)
                return;

            List<IPlasticTreeNode> nodesToSelect =
                MergeSelection.GetFirstNodeToSelect(mMergeTree, IsMergeChange);

            if (nodesToSelect == null)
                return;

            mTreeControl.SelectNodes(nodesToSelect);
        }

        void DelayedSearchChanged()
        {
            UpdateEmptyStateMessage();

            if (mMergeTree == null)
                return;

            FillTree();
        }

        void HideMessage()
        {
            mMessageLabel.text = string.Empty;
            mIsMessageLabelVisible = false;
            mIsMergeFinished = false;

            mErrorMessageLabel.text = string.Empty;
            mIsErrorMessageLabelVisible = false;
        }

        void DelayedClearUpdateSuccess()
        {
            mIsUpdateSuccessful = false;

            UpdateEmptyStateMessage();
        }

        void IMergeViewMenuOperations.ShowAnnotate()
        {
            MergeChangeInfo mergeChangeInfo =
                MergeSelection.GetSingleSelectedMergeChange(mTreeControl);
            RevisionInfo revInfo = mergeChangeInfo.GetRevision();
            string cmPath = mergeChangeInfo.GetPath();

            if (!AnnotateItemCheck.CanBeAnnotated(
                    GlobalConfig.Instance,
                    mWkInfo,
                    string.Empty,
                    Path.GetFileName(cmPath),
                    Path.GetExtension(cmPath),
                    revInfo))
            {
                AnnotateItemCheck.ShowCantAnnotateAlert();
                return;
            }

            LaunchTool.OpenAnnotate(
                mShowDownloadPlasticExeWindow,
                mProcessExecutor,
                mWkInfo,
                mergeChangeInfo.GetMount().RepSpec,
                revInfo,
                cmPath);
        }

        void AfterProcessMerges(UpdateProgress progress)
        {
            RefreshAsset.AfterLongAssetOperation(
                mAssetStatusCache,
                ProjectPackages.ShouldBeResolvedFromUpdateProgress(mWkInfo, progress));

            if (mMergeController.IsAutomaticShelvesetMerge())
                mWorkspaceWindow.RefreshView(ViewType.ShelvesView);
        }

        void ShowProcessMergesButton(string processMergesButtonText)
        {
            mProcessMergesButton.text = processMergesButtonText;
            mIsProcessMergesButtonEnabled = true;
            mIsProcessMergesButtonVisible = true;
        }

        void ProcessMerges(
            List<string> selectedPaths,
            List<string> checkedPaths,
            IToolLauncher toolLauncher,
            MergeContributorType contributorType)
        {
            ProcessMerges(
                mMergeViewLogic,
                contributorType,
                mWorkspaceWindow,
                mSwitcher,
                toolLauncher,
                mGuiMessage,
                selectedPaths,
                checkedPaths,
                AfterProcessMerges,
                MergeSuccessfullyFinished);
        }

        void MergeSuccessfullyFinished()
        {
            mIsUpdateSuccessful = true;
            UpdateEmptyStateMessage();
        }

        void ProcessAllMerges()
        {
            ProcessMerges(
                new List<string>(),
                null,
                PlasticExeLauncher.BuildForMergeSelectedFiles(mWkInfo, false, mShowDownloadPlasticExeWindow),
                mMergeDialogParameters.Options.Contributor);
        }

        void NotifySuccessInStatusBar()
        {
            mWindowStatusBar.NotifyMessage(
                PlasticLocalization.Name.WorkspaceUpdateCompleted.GetString(),
                Images.GetStatusBarSuccessIcon());
            mIsUpdateSuccessful = false;
        }

        static void DiffSourceWithDestinationForDirectoryConflict(
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            MergeChangeInfo mergeChange,
            WorkspaceInfo wkInfo,
            bool isIncomingMerge)
        {
            DirectoryConflict conflict = mergeChange.DirectoryConflict;
            MountPointWithPath mountPoint = mergeChange.GetMount();

            DiffOperation.DiffRevisions(
                wkInfo,
                mountPoint.RepSpec,
                conflict.SrcDiff.RevInfo,
                conflict.DstDiff.RevInfo,
                mountPoint.GetFullCmPath(conflict.SrcDiff.Path),
                mountPoint.GetFullCmPath(conflict.DstDiff.Path),
                isIncomingMerge,
                PlasticExeLauncher.BuildForDiffContributors(wkInfo, false, showDownloadPlasticExeWindow),
                imageDiffLauncher: null);
        }

        void UpdateContentVisibility(bool bIsOperationRunning)
        {
            bool bShouldShowEmptyState =
                !bIsOperationRunning && GetTotalItemCount(mMergeTree) == 0;

            mEmptyStatePanel.SetVisible(bShouldShowEmptyState);

            if (!mIsUpdateSuccessful || bIsOperationRunning)
                return;

            if (bShouldShowEmptyState)
            {
                if (!mDelayedClearUpdateSuccessAction.IsRunning)
                    mDelayedClearUpdateSuccessAction.Run();
                return;
            }

            NotifySuccessInStatusBar();
        }

        void UpdateProgressOverlay(bool bIsOperationRunning)
        {
            mTreeControl.SetEnabled(!bIsOperationRunning);

            mProgressOverlay.Update(bIsOperationRunning, mProgressControls.ProgressData);
        }

        void UpdateActionToolbar()
        {
            bool hasPendingDirectoryConflicts = mMergeChangesTree != null &&
                MergeChangesTreeParser.GetUnsolvedDirectoryConflictsCount(
                    mMergeChangesTree) > 0;

            bool isMergeButtonsVisible = mIsProcessMergesButtonVisible && !mIsMergeFinished;

            mMergeAlreadyProcessedMessagePanel.SetVisible(mIsMergeFinished);
            mMessageLabel.SetVisible(!mIsMergeFinished && mIsMessageLabelVisible);
            mErrorMessageLabel.SetVisible(!mIsMergeFinished && mIsErrorMessageLabelVisible);
            mSummaryPanel.SetVisible(
                !mIsMergeFinished && !mIsMessageLabelVisible && !mIsErrorMessageLabelVisible);

            mSummaryPanel.UpdateData(
                mDirectoryConflictCount,
                mFileConflictCount,
                mChangesSummary);

            mProcessMergesButton.SetVisible(isMergeButtonsVisible);
            mProcessMergesButton.SetEnabled(
                mIsProcessMergesButtonEnabled && !hasPendingDirectoryConflicts);

            if (mDiscardChangesButton != null)
                mDiscardChangesButton.SetVisible(isMergeButtonsVisible);

            mDirectoryConflictsWarningRow.SetVisible(hasPendingDirectoryConflicts);

            UpdateDirectoryConflictResolutionPanel();
        }

        void UpdateDirectoryConflictResolutionPanel()
        {
            if (mDirectoryConflictResolutionPanel != null)
                mDirectoryConflictResolutionPanel.OnDisable();

            mDirectoryConflictsContainer.Clear();
            mDirectoryConflictResolutionPanel = null;

            if (!IsDirectoryConflictResolutionPanelVisible())
                return;

            List<MergeChangeInfo> selectedConflicts =
                MergeSelection.GetSelectedMergeChanges(mTreeControl);

            mDirectoryConflictResolutionPanel = BuildDirectoryConflictResolutionPanel(
                selectedConflicts[0],
                GetPendingConflictsCount(selectedConflicts),
                mMergeDialogParameters.CherryPicking,
                mConflictResolutionStates,
                ResolveDirectoryConflict);
            mDirectoryConflictResolutionPanel.UpdateControlsEnablement(
                mIsDirectoryResolutionPanelEnabled);

            mDirectoryConflictsContainer.Add(mDirectoryConflictResolutionPanel);
        }

        void UpdateResolveDirectoryConflictsControlsEnablement(bool isEnabled)
        {
            mIsDirectoryResolutionPanelEnabled = isEnabled;

            if (mDirectoryConflictResolutionPanel == null)
                return;

            mDirectoryConflictResolutionPanel.UpdateControlsEnablement(isEnabled);
        }

        bool IsDirectoryConflictResolutionPanelVisible()
        {
            if (!IsDirectoryConflictsSelection())
                return false;

            return !MergeSelection.GetSelectedMergeChanges(mTreeControl)[0]
                .DirectoryConflict.IsResolved();
        }

        bool IsDirectoryConflictsSelection()
        {
            return MergeSelection.GetSelectedGroupInfo(
                mTreeControl, mIsIncomingMerge).IsDirectoryConflictsSelection;
        }

        void ProcessMergesButton_OnClick()
        {
            ProcessMerges(
                new List<string>(),
                GetCheckedPaths(mEnableFiltering, mMergeChangesTree),
                PlasticExeLauncher.BuildForResolveConflicts(
                    mWkInfo, false, mShowDownloadPlasticExeWindow),
                mMergeDialogParameters.Options.Contributor);
        }

        void DiscardChangesButton_OnClick()
        {
            ShelvedChangesNotificationPanelOperations.DiscardShelvedChanges(
                mWkInfo,
                (ChangesetInfo)mObjectInfo,
                mUpdateShelvedChangesNotification,
                mShelvedChangesUpdater,
                mSwitcher,
                mRefreshView);
        }

        void CancelMergesButton_OnClick()
        {
            mMergeViewLogic.Cancel();

            mCancelMergesButton.SetEnabled(false);
        }

        static void DiffDestinationWithAncestorForDirectoryConflict(
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            MergeChangeInfo mergeChange,
            WorkspaceInfo wkInfo,
            bool isIncomingMerge)
        {
            DirectoryConflict conflict = mergeChange.DirectoryConflict;
            MountPointWithPath mountPoint = mergeChange.GetMount();

            DiffOperation.DiffRevisions(
                wkInfo,
                mountPoint.RepSpec,
                conflict.DstDiff.Base,
                conflict.DstDiff.RevInfo,
                mountPoint.GetFullCmPath(conflict.DstDiff.Path),
                mountPoint.GetFullCmPath(conflict.DstDiff.Path),
                isIncomingMerge,
                PlasticExeLauncher.BuildForDiffContributors(wkInfo, false, showDownloadPlasticExeWindow),
                imageDiffLauncher: null);
        }

        static void DiffSourceWithAncestorForDirectoryConflict(
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            MergeChangeInfo mergeChange,
            WorkspaceInfo wkInfo,
            bool isIncomingMerge)
        {
            DirectoryConflict conflict = mergeChange.DirectoryConflict;
            MountPointWithPath mountPoint = mergeChange.GetMount();

            DiffOperation.DiffRevisions(
                wkInfo,
                mountPoint.RepSpec,
                conflict.SrcDiff.Base,
                conflict.SrcDiff.RevInfo,
                mountPoint.GetFullCmPath(conflict.SrcDiff.Path),
                mountPoint.GetFullCmPath(conflict.SrcDiff.Path),
                isIncomingMerge,
                PlasticExeLauncher.BuildForDiffContributors(wkInfo, false, showDownloadPlasticExeWindow),
                imageDiffLauncher: null);
        }

        static void DiffDestinationWithAncestorForFileConflict(
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            MergeChangeInfo mergeChange,
            WorkspaceInfo wkInfo)
        {
            FileConflict conflict = mergeChange.FileConflict;
            MountPointWithPath mountPoint = mergeChange.GetMount();

            string path = mountPoint.GetFullCmPath(mergeChange.GetPath());

            DiffOperation.DiffRevisions(
                wkInfo,
                mountPoint.RepSpec,
                conflict.Base,
                conflict.DstDiff.RevInfo,
                path,
                path,
                false,
                PlasticExeLauncher.BuildForDiffContributors(wkInfo, false, showDownloadPlasticExeWindow),
                imageDiffLauncher: null);
        }

        static void DiffSourceWithDestinationForFileConflict(
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            MergeChangeInfo mergeChange,
            WorkspaceInfo wkInfo,
            bool isIncomingMerge)
        {
            PlasticExeLauncher plasticExeLauncher =
                PlasticExeLauncher.BuildForDiffContributors(wkInfo, false, showDownloadPlasticExeWindow);

            if (isIncomingMerge)
            {
                DiffOperation.DiffYoursWithIncoming(
                    wkInfo,
                    mergeChange.GetMount(),
                    mergeChange.GetRevision(),
                    mergeChange.GetPath(),
                    plasticExeLauncher,
                    imageDiffLauncher: null);
                return;
            }

            FileConflict conflict = mergeChange.FileConflict;
            MountPointWithPath mountPoint = mergeChange.GetMount();

            string path = mountPoint.GetFullCmPath(mergeChange.GetPath());

            DiffOperation.DiffRevisions(
                wkInfo,
                mountPoint.RepSpec,
                conflict.SrcDiff.RevInfo,
                conflict.DstDiff.RevInfo,
                path,
                path,
                false,
                plasticExeLauncher,
                imageDiffLauncher: null);
        }

        void UpdateFileConflictsTree(MergeChangesTree mergeChangesTree)
        {
            mMergeTree = UnityMergeTree.BuildMergeCategories(mergeChangesTree);

            FillTree();

            List<IPlasticTreeNode> nodesToSelect =
                MergeSelection.GetFirstNodeToSelect(mMergeTree, mDefaultSelectionFunc);

            if (nodesToSelect == null)
                return;

            mTreeControl.SelectNodes(nodesToSelect);
        }

        static void DiffSourceWithAncestorForFileConflict(
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            MergeChangeInfo mergeChange,
            WorkspaceInfo wkInfo)
        {
            FileConflict conflict = mergeChange.FileConflict;
            MountPointWithPath mountPoint = mergeChange.GetMount();

            string path = mountPoint.GetFullCmPath(mergeChange.GetPath());

            DiffOperation.DiffRevisions(
                wkInfo,
                mountPoint.RepSpec,
                conflict.Base,
                conflict.SrcDiff.RevInfo,
                path,
                path,
                false,
                PlasticExeLauncher.BuildForDiffContributors(wkInfo, false, showDownloadPlasticExeWindow),
                imageDiffLauncher: null);
        }

        static void ProcessMerges(
            MergeViewLogic mergeViewLogic,
            MergeContributorType contributorType,
            IWorkspaceWindow workspaceWindow,
            IViewSwitcher switcher,
            IToolLauncher toolLauncher,
            GuiMessage.IGuiMessage guiMessage,
            List<string> selectedPaths,
            List<string> checkedPaths,
            EndOperationDelegateForUpdateProgress afterProcessMergesAction,
            Action successOperationDelegate)
        {
            mergeViewLogic.ProcessMerges(
                workspaceWindow,
                switcher,
                guiMessage,
                selectedPaths,
                checkedPaths,
                contributorType,
                toolLauncher,
                false,
                RefreshAsset.BeforeLongAssetOperation,
                afterProcessMergesAction,
                successOperationDelegate);
        }

        void FillTree()
        {
            mTreeControl.FillItemsAndSelectRows(
                mMergeTree.InnerTree,
                null,
                new Filter(mSearchText));
        }

        static void AddConflictResolution(
            MergeChangeInfo conflict,
            DirectoryConflictResolveActions resolveAction,
            string renameValue,
            List<DirectoryConflictResolutionData> conflictResolutions)
        {
            conflictResolutions.Add(new DirectoryConflictResolutionData(
                conflict.DirectoryConflict,
                conflict.Xlink,
                conflict.GetMount().Mount,
                resolveAction,
                renameValue));
        }

        static List<string> GetCheckedPaths(bool enableFiltering, MergeChangesTree mergeChangesTree)
        {
            if (!enableFiltering)
                return null;

            return mergeChangesTree.GetCheckedPaths();
        }

        static DirectoryConflictResolutionPanel BuildDirectoryConflictResolutionPanel(
            MergeChangeInfo conflict,
            int pendingSelectedConflictsCount,
            bool isCherrypickMerge,
            Dictionary<DirectoryConflict, ConflictResolutionState> conflictResolutionStates,
            Action<MergeChangeInfo> resolveDirectoryConflictAction)
        {
            DirectoryConflictUserInfo conflictUserInfo;
            DirectoryConflictAction[] conflictActions;

            DirectoryConflictResolutionInfo.FromDirectoryConflict(
                conflict.GetMount(),
                conflict.DirectoryConflict,
                isCherrypickMerge,
                out conflictUserInfo,
                out conflictActions);

            ConflictResolutionState conflictResolutionState = GetConflictResolutionState(
                conflict.DirectoryConflict,
                conflictActions,
                conflictResolutionStates);

            return new DirectoryConflictResolutionPanel(
                conflict,
                conflictUserInfo,
                conflictActions,
                (pendingSelectedConflictsCount <= 1) ? 0 : pendingSelectedConflictsCount - 1,
                conflictResolutionState,
                resolveDirectoryConflictAction);
        }

        static void ShowMergeOptions(
            EditorWindow parentWindow,
            MergeDialogParameters mergeDialogParameters,
            MergeViewLogic mergeViewLogic)
        {
            bool previousMergeTrackingValue =
                mergeDialogParameters.Options.IgnoreMergeTracking;

            ChangesetSpec previousAncestor = mergeDialogParameters.AncestorSpec;
            bool bIsPrevManualStrategy = mergeDialogParameters.Strategy == MergeStrategy.Manual;

            if (!MergeOptionsDialog.MergeOptions(parentWindow, mergeDialogParameters))
                return;

            if (!MergeDialogParameters.AreParametersChanged(
                    previousMergeTrackingValue,
                    previousAncestor,
                    bIsPrevManualStrategy,
                    mergeDialogParameters))
                return;

            mergeViewLogic.Refresh();
        }

        static string GetEmptyStateMessage(
            bool isUpdateSuccessful,
            bool isIncomingMerge,
            string searchString)
        {
            if (isUpdateSuccessful)
                return PlasticLocalization.Name.WorkspaceUpdateCompleted.GetString();

            if (isIncomingMerge)
            {
                if (!string.IsNullOrEmpty(searchString))
                    return PlasticLocalization.Name.NoIncomingChangesMatchingFilters.GetString();

                return PlasticLocalization.Name.NoIncomingChangesFound.GetString();
            }

            if (!string.IsNullOrEmpty(searchString))
                return PlasticLocalization.Name.NoMergeChangesMatchingFilters.GetString();

            return PlasticLocalization.Name.NoMergeChanges.GetString();
        }

        void BuildComponents(
            WorkspaceInfo wkInfo,
            bool isIncomingMerge,
            bool isMergeTo,
            bool isShelvesetMerge)
        {
            mMenu = new MergeViewMenu(this, this, isIncomingMerge, isMergeTo, isShelvesetMerge);

            mDefaultSelectionFunc =
                MergeTreeDefinition.BuildDefaultSelectionFunction(mEnableFiltering);

            mTreeControl = new PlasticTree(
                MergeTreeDefinition.BuildColumns(mEnableFiltering),
                MergeTreeDefinition.BuildCellRenderFunction(
                    wkInfo.ClientPath,
                    () => mMergeTree,
                    () => mSolvedFileConflicts,
                    () => mTreeControl.RefreshRows()),
                MergeTreeDefinition.BuildExpandFunction(),
                SelectionType.Multiple,
                isIncomingMerge ?
                    UnityConstants.INCOMING_CHANGES_TREE_NAME :
                    UnityConstants.MERGE_TREE_NAME,
                legacySettingsName: isIncomingMerge ?
                    UnityConstants.DEVELOPER_INCOMING_CHANGES_TABLE_SETTINGS_NAME :
                    UnityConstants.DEVELOPER_MERGE_TABLE_SETTINGS_NAME,
                legacySettingsColumnNamesByIndex:
                    MergeTreeDefinition.LEGACY_COLUMN_NAMES_BY_INDEX,
                defaultSelectionFunc: mDefaultSelectionFunc,
                defaultSortColumnName: MergeTreeDefinition.PATH_COLUMN_NAME,
                checkedStatesChangedAction: UpdateProcessMergesButtonText);

            RegisterTreeEvents();

            mDelayedFilterAction = new DelayedActionBySecondsRunner(
                DelayedSearchChanged, UnityConstants.SEARCH_DELAYED_INPUT_ACTION_INTERVAL);

            UpdateEmptyStateMessage();

            mRoot = BuildContent();

            UpdateActionToolbar();

            RegisterHeaderEvents();
        }

        void UpdateProcessMergesButtonText()
        {
            mProcessMergesButton.text = MergeViewTexts.GetProcessMergesButtonText(
                MergeChangesTreeParser.HasFileConflicts(mMergeChangesTree),
                mIsIncomingMerge,
                mIsMergeTo);

            UpdateActionToolbar();
        }

        void UpdateEmptyStateMessage()
        {
            string message = GetEmptyStateMessage(
                mIsUpdateSuccessful, mIsIncomingMerge, mSearchText);
            mEmptyStatePanel.UpdateContent(message, bDrawOkIcon: mIsUpdateSuccessful);
        }

        VisualElement BuildContent()
        {
            mEmptyStatePanel.SetVisible(false);

            VisualElement treeArea = new VisualElement();
            treeArea.style.flexGrow = 1;
            treeArea.Add(mTreeControl);
            treeArea.Add(mEmptyStatePanel);

            mProgressOverlay = new ViewProgressOverlay();

            VisualElement treeContent = EntriesPacker.CreateVPanel(
                treeArea,
                mProgressOverlay.Element);
            treeContent.style.flexGrow = 1;
            treeContent.style.flexBasis = 0;

            mDirectoryConflictsContainer = new VisualElement();
            mDirectoryConflictsContainer.style.flexShrink = 0;

            mNotificationPanel = new NotificationPanel();

            VisualElement result = EntriesPacker.CreateVPanel(
                BuildHeader(),
                treeContent,
                mDirectoryConflictsContainer,
                BuildActionToolbar(),
                mNotificationPanel);
            result.style.flexGrow = 1;

            return result;
        }

        static ConflictResolutionState GetConflictResolutionState(
            DirectoryConflict directoryConflict,
            DirectoryConflictAction[] conflictActions,
            Dictionary<DirectoryConflict, ConflictResolutionState> conflictResoltionStates)
        {
            ConflictResolutionState result;

            if (conflictResoltionStates.TryGetValue(directoryConflict, out result))
                return result;

            result = ConflictResolutionState.Build(directoryConflict, conflictActions);

            conflictResoltionStates.Add(directoryConflict, result);
            return result;
        }

        VisualElement BuildActionToolbar()
        {
            mSummaryPanel = new SummaryPanel();

            mMergeAlreadyProcessedMessagePanel = new MergeAlreadyProcessedMessagePanel(
                mSwitcher, OpenUVCSProjectSettings.InDiffAndMergeFoldout);

            mMessageLabel = BuildMessageLabel(false);
            mMessageLabel.SetVisible(false);
            mErrorMessageLabel = BuildMessageLabel(true);
            mErrorMessageLabel.SetVisible(false);

            VisualElement messageSlot = EntriesPacker.CreateHPanel(
                mSummaryPanel,
                mMergeAlreadyProcessedMessagePanel,
                mMessageLabel,
                mErrorMessageLabel);
            messageSlot.style.alignItems = Align.Center;
            messageSlot.style.flexShrink = 1;
            messageSlot.style.minWidth = MESSAGE_SLOT_MIN_WIDTH;
            messageSlot.style.overflow = Overflow.Hidden;

            mProcessMergesButton = BuildActionButton(
                string.Empty, ProcessMergesButton_OnClick);
            mProcessMergesButton.SetVisible(false);

            mCancelMergesButton = BuildActionButton(
                PlasticLocalization.Name.CancelButton.GetString(),
                CancelMergesButton_OnClick);
            mCancelMergesButton.SetVisible(false);
            mCancelMergesButton.SetEnabled(false);

            VisualElement row = EntriesPacker.CreateHPanel(
                messageSlot,
                mProcessMergesButton);
            row.style.alignItems = Align.Center;

            if (mShowDiscardChangesButton)
            {
                mDiscardChangesButton = BuildActionButton(
                    PlasticLocalization.Name.DiscardChangesButton.GetString(),
                    DiscardChangesButton_OnClick);
                mDiscardChangesButton.SetVisible(false);

                row.Add(mDiscardChangesButton);
            }

            row.Add(mCancelMergesButton);
            row.Add(BuildDirectoryConflictsWarning());

            mActionToolbar = EntriesPacker.CreateVPanel(row);
            mActionToolbar.style.borderTopWidth = ACTION_TOOLBAR_BORDER_WIDTH;
            mActionToolbar.style.borderTopColor = UnityStyles.Colors.BarBorder;
            mActionToolbar.style.paddingLeft = ACTION_TOOLBAR_PADDING;
            mActionToolbar.style.paddingRight = ACTION_TOOLBAR_PADDING;
            mActionToolbar.style.paddingTop = ACTION_TOOLBAR_PADDING;
            mActionToolbar.style.paddingBottom = ACTION_TOOLBAR_PADDING;
            mActionToolbar.style.flexShrink = 0;

            return mActionToolbar;
        }

        VisualElement BuildDirectoryConflictsWarning()
        {
            Image icon = new Image();
            icon.image = Images.GetWarnIcon();
            icon.scaleMode = ScaleMode.ScaleToFit;
            icon.style.width = WARNING_ICON_SIZE;
            icon.style.height = WARNING_ICON_SIZE;
            icon.style.flexShrink = 0;

            mDirectoryConflictsWarningLabel = BuildMessageLabel(false);
            mDirectoryConflictsWarningLabel.text =
                PlasticLocalization.Name.SolveConflictsInLable.GetString();
            mDirectoryConflictsWarningLabel.style.marginLeft = WARNING_ICON_TEXT_GAP;
            mDirectoryConflictsWarningLabel.style.paddingTop = WARNING_TEXT_TOP_PADDING;

            mDirectoryConflictsWarningRow = EntriesPacker.CreateHPanel(
                icon, mDirectoryConflictsWarningLabel);
            mDirectoryConflictsWarningRow.style.alignItems = Align.FlexStart;
            mDirectoryConflictsWarningRow.style.alignSelf = Align.FlexStart;
            mDirectoryConflictsWarningRow.style.flexShrink = 0;
            mDirectoryConflictsWarningRow.style.marginLeft = WARNING_LEFT_MARGIN;
            mDirectoryConflictsWarningRow.SetVisible(false);

            return mDirectoryConflictsWarningRow;
        }

        static Button BuildActionButton(string text, Action clickAction)
        {
            Button result = ControlBuilder.Button.CreateButton(text, clickAction);

            Styles.Button.ApplyActionButtonStyle(result);

            result.style.height = ACTION_BUTTON_HEIGHT;
            result.style.minWidth = ACTION_BUTTON_MIN_WIDTH;
            result.style.flexShrink = 0;
            result.style.marginLeft = ACTION_BUTTON_LEFT_MARGIN;
            result.style.marginRight = 0;
            result.style.marginTop = 0;
            result.style.marginBottom = 0;

            return result;
        }

        static Label BuildMessageLabel(bool isErrorMessage)
        {
            Label result = new Label();
            result.style.fontSize = MESSAGE_FONT_SIZE;
            result.style.whiteSpace = WhiteSpace.NoWrap;
            result.style.color = UnityStyles.Colors.SidebarLabel;
            result.style.marginLeft = 0;
            result.style.marginRight = 0;
            result.style.marginTop = 0;
            result.style.marginBottom = 0;
            result.style.paddingLeft = 0;
            result.style.paddingRight = 0;
            result.style.paddingTop = MESSAGE_TOP_PADDING;
            result.style.paddingBottom = 0;

            if (!isErrorMessage)
                return result;

            result.style.unityFontStyleAndWeight = FontStyle.Bold;
            result.style.color = UnityStyles.Colors.Red;

            return result;
        }

        VisualElement BuildHeader()
        {
            ToolbarButton refreshButton = ControlBuilder.Toolbar.CreateImageButtonLeft(
                Images.GetRefreshIcon(),
                PlasticLocalization.Name.RefreshButton.GetString(),
                () => ((IRefreshableView)this).Refresh());

            mTitleLabel = new Label();
            mTitleLabel.style.fontSize = TITLE_FONT_SIZE;
            mTitleLabel.style.marginLeft = TITLE_MARGIN_LEFT;
            mTitleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            mTitleLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
            mTitleLabel.style.overflow = Overflow.Hidden;
            mTitleLabel.style.textOverflow = TextOverflow.Ellipsis;

            ToolbarSpacer spacer = new ToolbarSpacer();
            spacer.style.flexGrow = 1;

            ToolbarButton mergeOptionsButton = ControlBuilder.Toolbar.CreateButton(
                PlasticLocalization.Name.MergeOptionsButton.GetString(),
                () => ShowMergeOptions(
                    mParentWindow.Get(), mMergeDialogParameters, mMergeViewLogic));

            mSearchField = ControlBuilder.Toolbar.CreateSearchField();
            mSearchField.style.width = UnityConstants.TOOLBAR_SEARCH_FIELD_WIDTH;
            mSearchField.style.flexShrink = 0;

            UnityEditor.UIElements.Toolbar toolbar = ControlBuilder.Toolbar.Create();
            toolbar.Add(refreshButton);
            toolbar.Add(mTitleLabel);
            toolbar.Add(spacer);
            toolbar.Add(mergeOptionsButton);
            toolbar.Add(mSearchField);

            if (mCloseMergeViewAction != null)
            {
                toolbar.Add(ControlBuilder.Toolbar.CreateImageButton(
                    Images.GetCloseIcon(), null, mCloseMergeViewAction));
            }

            return toolbar;
        }

        static int GetPendingConflictsCount(
            List<MergeChangeInfo> selectedChangeInfos)
        {
            int result = 0;
            foreach (MergeChangeInfo changeInfo in selectedChangeInfos)
            {
                if (changeInfo.DirectoryConflict.IsResolved())
                    continue;

                result++;
            }

            return result;
        }

        static bool IsMergeChange(IPlasticTreeNode node)
        {
            return node is MergeChangeInfo;
        }

        static int GetTotalItemCount(UnityMergeTree mergeTree)
        {
            if (mergeTree == null)
                return 0;

            int result = 0;

            foreach (MergeChangesCategory category in mergeTree.GetNodes())
                result += category.GetChildrenCount();

            return result;
        }

        bool mIsProcessMergesButtonVisible;
        bool mIsMessageLabelVisible;
        bool mIsErrorMessageLabelVisible;
        bool mIsMergeFinished;
        bool mIsProcessMergesButtonEnabled;
        bool mIsDirectoryResolutionPanelEnabled = true;
        bool mIsUpdateSuccessful;
        string mSearchText = string.Empty;

        int mDirectoryConflictCount;
        int mFileConflictCount;
        MergeViewTexts.ChangesToApplySummary mChangesSummary;
        Dictionary<DirectoryConflict, ConflictResolutionState> mConflictResolutionStates =
            new Dictionary<DirectoryConflict, ConflictResolutionState>();

        PlasticTree mTreeControl;
        UnityMergeTree mMergeTree;
        MergeChangesTree mMergeChangesTree;
        MergeSolvedFileConflicts mSolvedFileConflicts;
        Func<IPlasticTreeNode, bool> mDefaultSelectionFunc;
        MergeViewMenu mMenu;
        MergeDialogParameters mMergeDialogParameters;
        DelayedActionBySecondsRunner mDelayedFilterAction;

        VisualElement mRoot;
        Label mTitleLabel;
        ToolbarSearchField mSearchField;
        ViewProgressOverlay mProgressOverlay;
        VisualElement mDirectoryConflictsContainer;
        DirectoryConflictResolutionPanel mDirectoryConflictResolutionPanel;
        VisualElement mActionToolbar;
        SummaryPanel mSummaryPanel;
        MergeAlreadyProcessedMessagePanel mMergeAlreadyProcessedMessagePanel;
        Label mMessageLabel;
        Label mErrorMessageLabel;
        Button mProcessMergesButton;
        Button mDiscardChangesButton;
        Button mCancelMergesButton;
        VisualElement mDirectoryConflictsWarningRow;
        Label mDirectoryConflictsWarningLabel;
        NotificationPanel mNotificationPanel;

        readonly MergeViewLogic mMergeViewLogic;
        readonly DelayedActionBySecondsRunner mDelayedClearUpdateSuccessAction;
        readonly ProgressControlsForViews mProgressControls;
        readonly EmptyStateMessagePanel mEmptyStatePanel;
        readonly GuiMessage.IGuiMessage mGuiMessage;
        readonly bool mIsMergeTo;
        readonly bool mShowDiscardChangesButton;
        readonly bool mIsIncomingMerge;
        readonly bool mEnableFiltering;
        readonly Action mCloseMergeViewAction;
        readonly IGetUVCSWindow mParentWindow;
        readonly WindowStatusBar mWindowStatusBar;
        LaunchTool.IShowDownloadPlasticExeWindow mShowDownloadPlasticExeWindow;
        LaunchTool.IProcessExecutor mProcessExecutor;
        readonly IAssetStatusCache mAssetStatusCache;
        readonly IRefreshView mRefreshView;
        readonly IShelvedChangesUpdater mShelvedChangesUpdater;
        readonly CheckShelvedChanges.IUpdateShelvedChangesNotification mUpdateShelvedChangesNotification;
        readonly MergeViewLogic.IMergeController mMergeController;
        readonly IHistoryViewLauncher mHistoryViewLauncher;
        readonly IViewSwitcher mSwitcher;
        readonly IWorkspaceWindow mWorkspaceWindow;
        readonly ShowIncomingChangesFrom mFrom;
        readonly EnumMergeType mMergeType;
        readonly ObjectInfo mAncestorObjectInfo;
        readonly ObjectInfo mObjectInfo;
        readonly RepositorySpec mRepSpec;
        readonly WorkspaceInfo mWkInfo;

        const int TITLE_FONT_SIZE = 12;
        const int TITLE_MARGIN_LEFT = 4;
        const int ACTION_TOOLBAR_BORDER_WIDTH = 1;
        const int ACTION_TOOLBAR_PADDING = 5;
        const int ACTION_BUTTON_HEIGHT = 20;
        const int ACTION_BUTTON_MIN_WIDTH = 60;
        const int ACTION_BUTTON_LEFT_MARGIN = 3;
        const int MESSAGE_FONT_SIZE = 11;
        const int MESSAGE_TOP_PADDING = 2;
        const int MESSAGE_SLOT_MIN_WIDTH = 1;
        const int WARNING_LEFT_MARGIN = 10;
        const int WARNING_ICON_SIZE = 16;
        const int WARNING_ICON_TEXT_GAP = 1;
        const int WARNING_TEXT_TOP_PADDING = 1;
    }
}
