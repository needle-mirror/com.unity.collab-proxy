using System;
using System.Collections.Generic;
using System.IO;

using UnityEditor;
using UnityEngine.UIElements;

using Codice.Client.BaseCommands.Config;
using Codice.Client.Commands;
using Codice.Client.Common;
using Codice.Client.Common.EventTracking;
using Codice.Client.Common.Threading;
using Codice.CM.Common;
using Codice.CM.Common.Mount;
using PlasticGui;
using PlasticGui.Diff;
using PlasticGui.WorkspaceWindow;
using PlasticGui.WorkspaceWindow.BrowseRepository;
using PlasticGui.WorkspaceWindow.Diff;
using PlasticGui.WorkspaceWindow.Diff.Type;
using Unity.PlasticSCM.Editor.AssetsOverlays.Cache;
using Unity.PlasticSCM.Editor.AssetUtils;
using Unity.PlasticSCM.Editor.Diff;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Progress;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.UI.UIElements.DataGrid;
using Unity.PlasticSCM.Editor.UI.UIElements.Tree;
using Unity.PlasticSCM.Editor.Views.Diff;
using Unity.PlasticSCM.Editor.Views.Diff.Dialogs;
using Unity.PlasticSCM.Editor.Views.History;

namespace Unity.PlasticSCM.Editor.Inspector.Properties
{
    internal class DiffPanel :
        VisualElement,
        IShowDiffs,
        IDiffTreeViewMenuOperations,
        DiffTreeViewMenu.IMetaMenuOperations,
        UndeleteClientDiffsOperation.IGetRestorePathDialog
    {
        internal PlasticTree Table { get { return mTree; } }
        internal DiffTreeViewMenu Menu { get { return mMenu; } }
        internal string EmptyStateMessage { get { return mEmptyStatePanel.Text; } }
        internal DiffToolbarArea ToolbarArea { get { return mToolbarArea; } }
        internal CalculateDiffsMessagePanel CalculateDiffsMessagePanel
        {
            get { return mCalculateDiffsMessagePanel; }
        }
        internal EmptyStateMessagePanel EmptyStatePanel { get { return mEmptyStatePanel; } }
        internal NotificationPanel NotificationPanel { get { return mNotificationPanel; } }

        internal DiffPanel(
            WorkspaceInfo wkInfo,
            IWorkspaceWindow workspaceWindow,
            IViewSwitcher viewSwitcher,
            IHistoryViewLauncher historyViewLauncher,
            IRefreshView refreshView,
            IAssetStatusCache assetStatusCache,
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor,
            IPendingChangesUpdater pendingChangesUpdater,
            IIncomingChangesUpdater developerIncomingChangesUpdater,
            IIncomingChangesUpdater gluonIncomingChangesUpdater,
            EditorWindow parentWindow,
            bool isGluonMode)
        {
            mWkInfo = wkInfo;
            mWorkspaceWindow = workspaceWindow;
            mViewSwitcher = viewSwitcher;
            mHistoryViewLauncher = historyViewLauncher;
            mRefreshView = refreshView;
            mAssetStatusCache = assetStatusCache;
            mShowDownloadPlasticExeWindow = showDownloadPlasticExeWindow;
            mProcessExecutor = processExecutor;
            mPendingChangesUpdater = pendingChangesUpdater;
            mDeveloperIncomingChangesUpdater = developerIncomingChangesUpdater;
            mGluonIncomingChangesUpdater = gluonIncomingChangesUpdater;
            mParentWindow = parentWindow;
            mIsGluonMode = isGluonMode;

            mGuiMessage = new UnityPlasticGuiMessage();
            mProgressControls = new ProgressControlsForViews();
            mDiffTree = new UnityDiffTree();

            BuildComponents();

            RegisterEvents();
        }

        internal void SetLaunchToolForTesting(
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor)
        {
            mShowDownloadPlasticExeWindow = showDownloadPlasticExeWindow;
            mProcessExecutor = processExecutor;
        }

        internal void ClearInfo()
        {
            ClearData();
        }

        internal void UpdateInfo(
            MountPointWithPath mountWithPath,
            RepObjectInfo repObjectInfo)
        {
            if (mSelectedRepObjectInfo != null &&
                mSelectedRepObjectInfo.Equals(repObjectInfo))
                return;

            mSelectedMountWithPath = mountWithPath;
            mSelectedRepObjectInfo = repObjectInfo;

            FillData(mountWithPath, repObjectInfo);
        }

        internal void OnEnable()
        {
            mTree.OnEnable();

            RegisterEvents();
        }

        internal void OnDisable()
        {
            mTree.OnDisable();

            UnRegisterEvents();
        }

        internal void Update()
        {
            mProgressControls.UpdateProgress(MarkDirtyRepaint);

            bool bIsOperationRunning = mProgressControls.IsOperationRunning();

            mTreeArea.SetEnabled(!bIsOperationRunning);

            mProgressOverlay.Update(bIsOperationRunning, mProgressControls.ProgressData);

            mNotificationPanel.Update(mProgressControls.ProgressData);
        }

        void IShowDiffs.ShowWaitingAnimation()
        {
            ((IProgressControls)mProgressControls).ShowProgress(
                PlasticLocalization.Name.Loading.GetString());
        }

        void IShowDiffs.HideWaitingAnimation()
        {
            ((IProgressControls)mProgressControls).HideProgress();
        }

        void IShowDiffs.For(
            ShowDiffsData showDiffsData,
            DiffViewEntryDescriptor selectedItem,
            bool selectItem,
            Action afterUpdateDiffs)
        {
            mDiffs = showDiffsData.Diffs;
            mDiffsBranchResolver = showDiffsData.BranchResolver;

            ShowDiffsData();
        }

        void IDiffTreeViewMenuOperations.SaveRevisionAs()
        {
            TrackFeatureUseEvent.For(
                PlasticGui.Plastic.API.GetRepositorySpec(mWkInfo),
                TrackFeatureUseEvent.Features.UnityPackage.SaveRevisionFromDiff);

            ClientDiffInfo clientDiffInfo =
                DiffTreeSelection.GetSelectedDiff(mTree);
            RepositorySpec repSpec = clientDiffInfo.DiffWithMount.Mount.RepSpec;
            RevisionInfo revision = clientDiffInfo.DiffWithMount.Difference.RevInfo;

            string defaultFileName = DefaultRevisionName.Get(
                Path.GetFileName(clientDiffInfo.DiffWithMount.Difference.Path), revision.Changeset);
            string destinationPath = SaveAction.GetDestinationPath(
                mWkInfo.ClientPath,
                clientDiffInfo.DiffWithMount.Difference.Path,
                defaultFileName);

            if (string.IsNullOrEmpty(destinationPath))
                return;

            SaveRevisionOperation.SaveRevision(
                repSpec,
                destinationPath,
                revision,
                mProgressControls);
        }

        SelectedDiffsGroupInfo IDiffTreeViewMenuOperations.GetSelectedDiffsGroupInfo()
        {
            return SelectedDiffsGroupInfo.BuildFromSelectedNodes(
                DiffTreeSelection.GetSelectedDiffsWithoutMeta(mTree),
                mWkInfo != null);
        }

        void IDiffTreeViewMenuOperations.Diff()
        {
            ShowDiff();
        }

        void IDiffTreeViewMenuOperations.DiffInNewWindow()
        {
            ShowDiff();
        }

        void IDiffTreeViewMenuOperations.History()
        {
            ClientDiffInfo clientDiffInfo =
                DiffTreeSelection.GetSelectedDiff(mTree);

            mHistoryViewLauncher.ShowHistoryView(
                clientDiffInfo.DiffWithMount.Mount.RepSpec,
                clientDiffInfo.DiffWithMount.Difference.RevInfo.ItemId,
                clientDiffInfo.DiffWithMount.Difference.Path,
                clientDiffInfo.DiffWithMount.Difference.IsDirectory);
        }

        void IDiffTreeViewMenuOperations.RevertChanges()
        {
            RevertClientDiffsOperation.RevertChanges(
                mWkInfo,
                DiffTreeSelection.GetSelectedDiffs(mTree, mDiffTree),
                mWorkspaceWindow,
                mProgressControls,
                mGuiMessage,
                mPendingChangesUpdater,
                mIsGluonMode ?
                    mGluonIncomingChangesUpdater :
                    mDeveloperIncomingChangesUpdater,
                AfterRevertOrUndeleteOperation);
        }

        void IDiffTreeViewMenuOperations.Undelete()
        {
            UndeleteClientDiffsOperation.Undelete(
                mWkInfo,
                DiffTreeSelection.GetSelectedDiffs(mTree, mDiffTree),
                mRefreshView,
                mProgressControls,
                this,
                mGuiMessage,
                mPendingChangesUpdater,
                mIsGluonMode ?
                    mGluonIncomingChangesUpdater :
                    mDeveloperIncomingChangesUpdater,
                AfterRevertOrUndeleteOperation);
        }

        void IDiffTreeViewMenuOperations.UndeleteToSpecifiedPaths()
        {
            UndeleteClientDiffsOperation.UndeleteToSpecifiedPaths(
                mWkInfo,
                DiffTreeSelection.GetSelectedDiffs(mTree, mDiffTree),
                mRefreshView,
                mProgressControls,
                this,
                mGuiMessage,
                mPendingChangesUpdater,
                mIsGluonMode ?
                    mGluonIncomingChangesUpdater :
                    mDeveloperIncomingChangesUpdater,
                AfterRevertOrUndeleteOperation);
        }

        void IDiffTreeViewMenuOperations.Annotate()
        {
            ClientDiffInfo clientDiffInfo = DiffTreeSelection.GetSelectedDiff(mTree);

            string cmPath = clientDiffInfo.DiffWithMount.Difference.Path;
            RevisionInfo revInfo = clientDiffInfo.DiffWithMount.Difference.RevInfo;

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
                clientDiffInfo.DiffWithMount.Mount.RepSpec,
                revInfo,
                cmPath);
        }

        void IDiffTreeViewMenuOperations.CopyFilePath(bool relativePath)
        {
            EditorGUIUtility.systemCopyBuffer = GetFilePathList.FromClientDiffInfos(
                DiffTreeSelection.GetSelectedDiffsWithoutMeta(mTree),
                relativePath,
                mWkInfo.ClientPath);
        }

        bool DiffTreeViewMenu.IMetaMenuOperations.SelectionHasMeta()
        {
            ClientDiffInfo clientDiffInfo = DiffTreeSelection.GetSelectedDiff(mTree);

            if (clientDiffInfo == null)
                return false;

            return mDiffTree.HasMeta(clientDiffInfo);
        }

        void DiffTreeViewMenu.IMetaMenuOperations.DiffMeta()
        {
            ClientDiffInfo clientDiffInfo =
                DiffTreeSelection.GetSelectedDiff(mTree);

            ClientDiffInfo clientDiffInfoMeta =
                mDiffTree.GetMetaDiff(clientDiffInfo);

            IUnityDiffWindow diffWindow = ShowWindow.Diff();
            diffWindow.ShowDiffFromDiff(
                clientDiffInfoMeta.DiffWithMount.Mount.Mount,
                clientDiffInfoMeta.DiffWithMount.Difference,
                showDiffInDesktopApp: () => DiffInDesktopApp(clientDiffInfoMeta));
        }

        void DiffTreeViewMenu.IMetaMenuOperations.HistoryMeta()
        {
            ClientDiffInfo clientDiffInfo = DiffTreeSelection.GetSelectedDiff(mTree);
            ClientDiffInfo clientDiffInfoMeta = mDiffTree.GetMetaDiff(clientDiffInfo);

            mHistoryViewLauncher.ShowHistoryView(
                clientDiffInfoMeta.DiffWithMount.Mount.RepSpec,
                clientDiffInfoMeta.DiffWithMount.Difference.RevInfo.ItemId,
                clientDiffInfoMeta.DiffWithMount.Difference.Path,
                clientDiffInfoMeta.DiffWithMount.Difference.IsDirectory);
        }

        void DiffTreeViewMenu.IMetaMenuOperations.AnnotateMeta()
        {
            ClientDiffInfo clientDiffInfo = DiffTreeSelection.GetSelectedDiff(mTree);
            ClientDiffInfo clientDiffInfoMeta = mDiffTree.GetMetaDiff(clientDiffInfo);

            string cmPath = clientDiffInfoMeta.DiffWithMount.Difference.Path;
            RevisionInfo revInfo = clientDiffInfoMeta.DiffWithMount.Difference.RevInfo;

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
                clientDiffInfoMeta.DiffWithMount.Mount.RepSpec,
                revInfo,
                cmPath);
        }

        GetRestorePathData
            UndeleteClientDiffsOperation.IGetRestorePathDialog.GetRestorePath(
                string wkPath, string restorePath, string explanation,
                bool isDirectory, bool showSkipButton)
        {
            return GetRestorePathDialog.GetRestorePath(
                wkPath, restorePath, explanation, isDirectory,
                showSkipButton, mParentWindow);
        }

        void DiffInDesktopApp(ClientDiffInfo clientDiffInfo)
        {
            DiffOperation.DiffClientDiff(
                mWkInfo,
                clientDiffInfo.DiffWithMount.Mount.Mount,
                clientDiffInfo.DiffWithMount.Difference,
                PlasticExeLauncher.BuildForDiffRevision(
                    mWkInfo, mIsGluonMode, mShowDownloadPlasticExeWindow),
                imageDiffLauncher: null);
        }

        void RegisterEvents()
        {
            mToolbarArea.SkipMergeTrackingButton.RegisterValueChangedCallback(
                SkipMergeTrackingButton_OnValueChanged);
            mToolbarArea.SearchField.RegisterValueChangedCallback(
                SearchField_OnValueChanged);
            mToolbarArea.SearchField.RegisterCallback<KeyDownEvent>(
                SearchField_OnKeyDown, TrickleDown.TrickleDown);

            mTree.TreeView.selectionChanged += OnTreeSelectionChanged;
            mTree.TreeView.itemsChosen += OnTreeItemsChosen;
            mTree.RegisterCallback<KeyDownEvent>(OnTreeKeyDown);
            mTree.RegisterCallback<ContextClickEvent>(OnTreeContextClick);
            mTree.RegisterCallback<ContextualMenuPopulateEvent>(
                OnTreePopulateContextMenu);
            mTree.RegisterCallback<FocusInEvent>(OnTreeFocusIn);
        }

        void UnRegisterEvents()
        {
            mToolbarArea.SkipMergeTrackingButton.UnregisterValueChangedCallback(
                SkipMergeTrackingButton_OnValueChanged);
            mToolbarArea.SearchField.UnregisterValueChangedCallback(
                SearchField_OnValueChanged);
            mToolbarArea.SearchField.UnregisterCallback<KeyDownEvent>(
                SearchField_OnKeyDown, TrickleDown.TrickleDown);

            mTree.TreeView.selectionChanged -= OnTreeSelectionChanged;
            mTree.TreeView.itemsChosen -= OnTreeItemsChosen;
            mTree.UnregisterCallback<KeyDownEvent>(OnTreeKeyDown);
            mTree.UnregisterCallback<ContextClickEvent>(OnTreeContextClick);
            mTree.UnregisterCallback<ContextualMenuPopulateEvent>(
                OnTreePopulateContextMenu);
            mTree.UnregisterCallback<FocusInEvent>(OnTreeFocusIn);
        }

        void SkipMergeTrackingButton_OnValueChanged(ChangeEvent<bool> evt)
        {
            if (evt.newValue)
            {
                TrackFeatureUseEvent.For(
                    PlasticGui.Plastic.API.GetRepositorySpec(mWkInfo),
                    TrackFeatureUseEvent.Features.UnityPackage.
                        ChangesetViewSkipMergeTrackingButton);
            }

            FillTree(mDiffs, mDiffsBranchResolver, evt.newValue);

            UpdateEmptyState();
        }

        void SearchField_OnValueChanged(ChangeEvent<string> evt)
        {
            mSearchText = evt.newValue;
            mDelayedFilterAction.Run();
        }

        void SearchField_OnKeyDown(KeyDownEvent evt)
        {
            ToolbarSearchFieldKeys.OnSearchFieldKeyDown(
                evt, mToolbarArea.SearchField, SearchField_OnDownOrUpArrowKeyPressed);
        }

        void SearchField_OnDownOrUpArrowKeyPressed()
        {
            mTree.FocusTree();

            if (mTree.HasSelectedRows())
                return;

            DiffTreeSelection.SelectFirstDiff(mTree);
        }

        void AfterRevertOrUndeleteOperation()
        {
            RefreshAsset.UnityAssetDatabase(mAssetStatusCache);

            mViewSwitcher.ShowPendingChanges();
        }

        void ClearData()
        {
            mSelectedMountWithPath = null;
            mSelectedRepObjectInfo = null;

            mDiffs = null;
            mIsDiffDeferred = false;

            ResetSearch();

            ClearDiffs();
        }

        void FillData(
            MountPointWithPath mountWithPath,
            RepObjectInfo repObjectInfo)
        {
            if (repObjectInfo.Id == -1)
            {
                ClearDiffs();
                return;
            }

            if (ShouldDeferDiffCalculation(repObjectInfo))
            {
                mIsDiffDeferred = true;
                ClearDiffs();
                return;
            }

            mIsDiffDeferred = false;
            CalculateDiffs(mountWithPath, repObjectInfo);
        }

        void CalculateDiffsDeferred()
        {
            if (!mIsDiffDeferred)
                return;

            mIsDiffDeferred = false;
            CalculateDiffs(mSelectedMountWithPath, mSelectedRepObjectInfo);
        }

        void CalculateDiffs(
            MountPointWithPath mountWithPath,
            RepObjectInfo repObjectInfo)
        {
            ((IProgressControls)mProgressControls).ShowProgress(
                PlasticLocalization.Name.Loading.GetString());

            mToolbarArea.SkipMergeTrackingButton.SetVisible(false);

            UpdateEmptyState();

            List<ClientDiff> diffs = null;
            BranchResolver diffsBranchResolver = null;

            IThreadWaiter waiter = ThreadWaiter.GetWaiter(100);
            waiter.Execute(
                threadOperationDelegate: delegate
                {
                    if (repObjectInfo is BranchInfo)
                    {
                        diffs = PlasticGui.Plastic.API.GetBranchDifferencesForMountPoint(
                            mountWithPath,
                            (BranchInfo)repObjectInfo);
                    }

                    if (repObjectInfo is ChangesetInfo)
                    {
                        diffs = PlasticGui.Plastic.API.GetChangesetDifferences(
                            mountWithPath,
                            (ChangesetInfo)repObjectInfo);
                    }

                    diffsBranchResolver = BuildBranchResolver.ForDiffs(diffs);
                },
                afterOperationDelegate: delegate
                {
                    ((IProgressControls)mProgressControls).HideProgress();

                    if (mSelectedMountWithPath != mountWithPath ||
                        mSelectedRepObjectInfo != repObjectInfo)
                        return;

                    if (waiter.Exception != null)
                    {
                        ExceptionsHandler.LogException("DiffPanel", waiter.Exception);

                        ((IProgressControls)mProgressControls).ShowError(
                            waiter.Exception.Message);

                        ClearDiffs();
                        return;
                    }

                    mDiffs = diffs;
                    mDiffsBranchResolver = diffsBranchResolver;

                    ShowDiffsData();
                });
        }

        void ShowDiffsData()
        {
            ResetSearch();

            if (mDiffs == null || mDiffs.Count == 0)
            {
                ClearDiffs();
                return;
            }

            bool bHasMerges = ClientDiffList.HasMerges(mDiffs);

            mToolbarArea.SkipMergeTrackingButton.SetVisible(bHasMerges);

            bool skipMergeTracking =
                bHasMerges &&
                mToolbarArea.SkipMergeTrackingButton.value;

            mTree.TreeView.ClearSelection();

            FillTree(mDiffs, mDiffsBranchResolver, skipMergeTracking);

            UpdateEmptyState();
        }

        void ClearDiffs()
        {
            mToolbarArea.SkipMergeTrackingButton.SetVisible(false);

            mTree.TreeView.ClearSelection();

            FillTree(new List<ClientDiff>(), null, false);

            UpdateEmptyState();
        }

        void ResetSearch()
        {
            mToolbarArea.SearchField.SetValueWithoutNotify(string.Empty);

            mSearchText = null;
        }

        void OnTreeSelectionChanged(IEnumerable<object> selectedItems)
        {
            mDelayedSelectionRunner.Run();
        }

        void OnTreeFocusIn(FocusInEvent evt)
        {
            VisualElement previousFocusedElement = evt.relatedTarget as VisualElement;

            if (previousFocusedElement != null && mTree.Contains(previousFocusedElement))
                return;

            mTree.schedule.Execute(DelayedSelectionChanged);
        }

        void OnTreeItemsChosen(IEnumerable<object> items)
        {
            if (mTree.GetSelectedRowsCount() != 1)
                return;

            if (DiffTreeSelection.GetSelectedDiff(mTree) != null)
            {
                ShowDiff();
                return;
            }

            IPlasticTreeNode selectedNode = mTree.GetSelectedNode<IPlasticTreeNode>();

            if (selectedNode == null)
                return;

            if (mTree.IsExpanded(selectedNode))
                mTree.CollapseNode(selectedNode);
            else
                mTree.ExpandNode(selectedNode);
        }

        void OnTreeKeyDown(KeyDownEvent evt)
        {
            ProcessDataGridEvent.KeyDown(mMenu.ProcessKeyActionIfNeeded, evt);
        }

        void OnTreeContextClick(ContextClickEvent evt)
        {
            if (!mTree.HasSelectedRows())
                return;

            ProcessDataGridEvent.ContextRequested(mTree, evt);
        }

        void OnTreePopulateContextMenu(ContextualMenuPopulateEvent evt)
        {
            ProcessDataGridEvent.PopulateContextMenu(mMenu, evt);
        }

        void DelayedSearchChanged()
        {
            mTree.FillItemsAndSelectRows(
                mDiffTree.InnerTree, null, new Filter(mSearchText));

            int firstSelectedRow =
                DataGridOperations.GetFirstSelectedRow(mTree.TreeView);

            if (firstSelectedRow != -1)
                mTree.TreeView.ScrollToItem(firstSelectedRow);

            UpdateEmptyState();
        }

        void DelayedSelectionChanged()
        {
            if (!mTree.HasSelectedRows())
                return;

            OnDelayedSelectionChanged();
        }

        void OnDelayedSelectionChanged()
        {
            if (mTree.GetSelectedRowsCount() != 1)
                return;

            ClientDiffInfo clientDiffInfo =
                DiffTreeSelection.GetSelectedDiff(mTree);

            if (clientDiffInfo == null)
                return;

            IUnityDiffWindow diffWindow = GetWindowIfOpened.Diff();

            diffWindow?.ShowDiffFromDiff(
                clientDiffInfo.DiffWithMount.Mount.Mount,
                clientDiffInfo.DiffWithMount.Difference,
                showDiffInDesktopApp: () => DiffInDesktopApp(clientDiffInfo));
        }

        void ShowDiff()
        {
            ClientDiffInfo clientDiffInfo =
                DiffTreeSelection.GetSelectedDiff(mTree);

            IUnityDiffWindow diffWindow = ShowWindow.Diff();
            diffWindow.ShowDiffFromDiff(
                clientDiffInfo.DiffWithMount.Mount.Mount,
                clientDiffInfo.DiffWithMount.Difference,
                showDiffInDesktopApp: () => DiffInDesktopApp(clientDiffInfo));
        }

        void UpdateEmptyState()
        {
            mEmptyStatePanel.UpdateContent(GetEmptyStateMessage(mTree, mSearchText));

            bool bIsEmptyStateShown = !mEmptyStatePanel.IsEmpty();

            mCalculateDiffsMessagePanel.SetVisible(mIsDiffDeferred);
            mTreeArea.SetVisible(!mIsDiffDeferred);
            mTree.SetVisible(!bIsEmptyStateShown);
            mEmptyStatePanel.SetVisible(bIsEmptyStateShown);
        }

        void FillTree(
            List<ClientDiff> diffs,
            BranchResolver brResolver,
            bool skipMergeTracking)
        {
            mDiffTree.BuildCategories(mWkInfo, diffs, brResolver, skipMergeTracking);

            mTree.FillItemsAndSelectRows(
                mDiffTree.InnerTree, null, new Filter(mSearchText));
        }

        void BuildComponents()
        {
            mToolbarArea = new DiffToolbarArea();

            mCalculateDiffsMessagePanel = new CalculateDiffsMessagePanel(
                CalculateDiffsDeferred);

            mEmptyStatePanel = new EmptyStateMessagePanel();

            mMenu = new DiffTreeViewMenu(this, this, mIsGluonMode);

            mTree = new PlasticTree(
                DiffTreeDefinition.BuildColumns(),
                DiffTreeDefinition.BuildCellRenderFunction(mDiffTree),
                TreeOperations.BuildExpandAllFunction(),
                SelectionType.Multiple,
                UnityConstants.DIFF_TREE_NAME,
                legacySettingsName: null,
                defaultSortColumnName: DiffTreeDefinition.PATH_COLUMN_NAME);
            mTree.style.flexGrow = 1;
            mTree.style.flexBasis = 0;
            mTree.TreeView.style.backgroundColor = UnityStyles.Colors.DefaultBackground;

            mTree.ShowColumnHeaders = false;
            mTree.FillItems(mDiffTree.InnerTree);

            mDelayedFilterAction = new DelayedActionBySecondsRunner(
                DelayedSearchChanged, UnityConstants.SEARCH_DELAYED_INPUT_ACTION_INTERVAL);

            mDelayedSelectionRunner = new DelayedActionBySecondsRunner(
                DelayedSelectionChanged, UnityConstants.SELECTION_DELAYED_INPUT_ACTION_INTERVAL);

            mTreeArea = EntriesPacker.CreateVPanel(mTree, mEmptyStatePanel);
            mTreeArea.style.flexGrow = 1;

            mNotificationPanel = new NotificationPanel();

            mProgressOverlay = new ViewProgressOverlay();

            VisualElement content = EntriesPacker.CreateVPanel(
                mTreeArea,
                mCalculateDiffsMessagePanel,
                mNotificationPanel,
                mProgressOverlay.Element);
            content.style.flexGrow = 1;
            content.style.flexBasis = 0;

            Add(mToolbarArea);
            Add(content);

            UpdateEmptyState();
        }

        static string GetEmptyStateMessage(PlasticTree tree, string searchText)
        {
            if (tree.TreeView.viewController.GetItemsCount() > 0)
                return string.Empty;

            return string.IsNullOrEmpty(searchText) ?
                PlasticLocalization.Name.NoContentToCompareExplanation.GetString() :
                PlasticLocalization.Name.NoDiffsMatchingFilters.GetString();
        }

        static bool ShouldDeferDiffCalculation(RepObjectInfo repObjectInfo)
        {
            return repObjectInfo is BranchInfo branchInfo && branchInfo.IsMainBranch();
        }

        bool mIsDiffDeferred;

        RepObjectInfo mSelectedRepObjectInfo;
        MountPointWithPath mSelectedMountWithPath;

        string mSearchText;

        List<ClientDiff> mDiffs;
        BranchResolver mDiffsBranchResolver;

        DiffToolbarArea mToolbarArea;
        CalculateDiffsMessagePanel mCalculateDiffsMessagePanel;
        VisualElement mTreeArea;
        PlasticTree mTree;
        DiffTreeViewMenu mMenu;
        EmptyStateMessagePanel mEmptyStatePanel;
        NotificationPanel mNotificationPanel;
        ViewProgressOverlay mProgressOverlay;

        LaunchTool.IShowDownloadPlasticExeWindow mShowDownloadPlasticExeWindow;
        LaunchTool.IProcessExecutor mProcessExecutor;

        DelayedActionBySecondsRunner mDelayedFilterAction;
        DelayedActionBySecondsRunner mDelayedSelectionRunner;

        readonly UnityDiffTree mDiffTree;
        readonly IPendingChangesUpdater mPendingChangesUpdater;
        readonly IIncomingChangesUpdater mDeveloperIncomingChangesUpdater;
        readonly ProgressControlsForViews mProgressControls;
        readonly IIncomingChangesUpdater mGluonIncomingChangesUpdater;
        readonly GuiMessage.IGuiMessage mGuiMessage;
        readonly bool mIsGluonMode;
        readonly EditorWindow mParentWindow;
        readonly IRefreshView mRefreshView;
        readonly IAssetStatusCache mAssetStatusCache;
        readonly IHistoryViewLauncher mHistoryViewLauncher;
        readonly IViewSwitcher mViewSwitcher;
        readonly IWorkspaceWindow mWorkspaceWindow;
        readonly WorkspaceInfo mWkInfo;
    }
}
