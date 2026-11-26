using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Common;
using Codice.Client.Common.EventTracking;
using Codice.Client.Common.Threading;
using Codice.CM.Common;
using Codice.CM.Common.Mount;
using GluonGui;
using PlasticGui;
using PlasticGui.WorkspaceWindow;
using PlasticGui.WorkspaceWindow.MergeRequest;
using PlasticGui.WorkspaceWindow.QueryViews;
using PlasticGui.WorkspaceWindow.QueryViews.Branches;
using PlasticGui.WorkspaceWindow.QueryViews.MergeRequests;
using PlasticGui.WorkspaceWindow.Update;
using Unity.PlasticSCM.Editor.AssetUtils;
using Unity.PlasticSCM.Editor.AssetUtils.Processor;
using Unity.PlasticSCM.Editor.AssetsOverlays.Cache;
using Unity.PlasticSCM.Editor.Inspector.Properties;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Progress;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.UI.UIElements.DataGrid;
using Unity.PlasticSCM.Editor.UI.UIElements.Table;
using Unity.PlasticSCM.Editor.Views.Branches.Dialogs;
using Unity.PlasticSCM.Editor.Views.Merge;
using Unity.PlasticSCM.Editor.Views.MergeRequests;
using Unity.PlasticSCM.Editor.Views.QueryViews;

using GluonIncomingChangesUpdater = PlasticGui.Gluon.WorkspaceWindow.IncomingChangesUpdater;
using IGluonUpdateReport = PlasticGui.Gluon.IUpdateReport;

namespace Unity.PlasticSCM.Editor.Views.Branches
{
    internal partial class BranchesTab :
        IRefreshableView,
        IQueryRefreshableView,
        IBranchMenuOperations,
        IShowInBranchExplorerMenuOperations,
        ILaunchCodeReviewWindow,
        IGetQueryText,
        IGetFilter,
        IPlasticTree<BranchTreeNode>,
        FillBranchesView.IShowContentView,
        FillBranchesView.IShowHiddenBranchesButton
    {
        internal PlasticTable<object> Table { get { return mBranchesTable; } }
        internal GenericMenu Menu { get { return mMenu.Menu; } }
        internal IBranchMenuOperations Operations { get { return this; } }
        internal AsyncMergeRequestLoader MergeRequestLoader { get { return mMergeRequestLoader; } }
        internal string EmptyStateMessage { get { return mEmptyStatePanel.Text; } }
        internal IProgressControls ProgressControls { get { return mProgressControls; } }
        internal ToolbarButton RefreshButton { get { return mRefreshButton; } }
        internal ToolbarMenu DateFilterMenu { get { return mDateFilterMenu.Menu; } }
        internal ToolbarToggle ShowHiddenBranchesToggle
        {
            get { return mShowHiddenBranchesToggle; }
        }
        internal ToolbarSearchField SearchField { get { return mFilterEntry.SearchField; } }

        internal IGetRepositorySpec RepositorySpecGetterForTesting
        {
            get { return mFillBranchesView; }
        }

        internal MergeRequestTooltipPopup MergeRequestTooltipPopupForTesting
        {
            get { return mMergeRequestTooltipPopup; }
        }

        internal BadgePanel MergeRequestBadgeProbeForTesting
        {
            get { return mMergeRequestBadgeProbe; }
        }

        internal VisualElement Root { get { return mRoot; } }

        internal bool IsVisible { get; set; }

        internal BranchesTab(
            WorkspaceInfo wkInfo,
            ViewHost viewHost,
            WorkspaceWindow workspaceWindow,
            BranchInfo branchToSelect,
            IViewSwitcher viewSwitcher,
            IMergeViewLauncher mergeViewLauncher,
            IUpdateReport updateReport,
            IGluonUpdateReport gluonUpdateReport,
            IShelvedChangesUpdater shelvedChangesUpdater,
            IAssetStatusCache assetStatusCache,
            ISaveAssets saveAssets,
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor,
            WorkspaceOperationsMonitor workspaceOperationsMonitor,
            IPendingChangesUpdater pendingChangesUpdater,
            IncomingChangesUpdater developerIncomingChangesUpdater,
            GluonIncomingChangesUpdater gluonIncomingChangesUpdater,
            IGetUVCSWindow parentWindow,
            AsyncMergeRequestLoader mergeRequestLoader,
            bool isGluonMode,
            bool showHiddenBranches)
        {
            mWkInfo = wkInfo;
            mRepSpec = PlasticGui.Plastic.API.GetRepositorySpec(mWkInfo);
            mViewHost = viewHost;
            mWorkspaceWindow = workspaceWindow;
            mGluonUpdateReport = gluonUpdateReport;
            mShelvedChangesUpdater = shelvedChangesUpdater;
            mAssetStatusCache = assetStatusCache;
            mSaveAssets = saveAssets;
            mShowDownloadPlasticExeWindow = showDownloadPlasticExeWindow;
            mProcessExecutor = processExecutor;
            mWorkspaceOperationsMonitor = workspaceOperationsMonitor;
            mPendingChangesUpdater = pendingChangesUpdater;
            mDeveloperIncomingChangesUpdater = developerIncomingChangesUpdater;
            mGluonIncomingChangesUpdater = gluonIncomingChangesUpdater;
            mParentWindow = parentWindow;
            mIsGluonMode = isGluonMode;
            mShowHiddenBranches = showHiddenBranches;

            mProgressControls = new ProgressControlsForViews();
            mShelvePendingChangesQuestionerBuilder =
                new ShelvePendingChangesQuestionerBuilder(mParentWindow);
            mEnableSwitchAndShelveFeatureDialog = new EnableSwitchAndShelveFeature(
                mRepSpec,
                mParentWindow);

            mDelayedSelectionRunner = new DelayedActionBySecondsRunner(
                OnDelayedSelectionChanged, UnityConstants.SELECTION_DELAYED_INPUT_ACTION_INTERVAL);

            mFillBranchesView = new FillBranchesView(
                wkInfo,
                null,
                null,
                this,
                this,
                this,
                this);

            IShowInBranchExplorerMenuOperations showInBranchExplorerMenuOperations =
                mIsGluonMode ? null : this;

            mMenu = new BranchesViewMenu(
                this,
                showInBranchExplorerMenuOperations,
                mGluonIncomingChangesUpdater != null);

            mMergeRequestLoader = mergeRequestLoader;

            BuildComponents(mFillBranchesView);

            mBranchOperations = new BranchOperations(
                wkInfo,
                workspaceWindow,
                mergeViewLauncher,
                this,
                ViewType.BranchesView,
                mProgressControls,
                updateReport,
                new ApplyShelveReport(mParentWindow),
                new ContinueWithPendingChangesQuestionerBuilder(viewSwitcher, mParentWindow),
                mShelvePendingChangesQuestionerBuilder,
                new ApplyShelveWithConflictsQuestionerBuilder(),
                pendingChangesUpdater,
                developerIncomingChangesUpdater,
                shelvedChangesUpdater,
                mEnableSwitchAndShelveFeatureDialog);

            RefreshAndSelect(branchToSelect);
        }

        internal void OnEnable()
        {
            mBranchesTable.OnEnable();

            RegisterEvents();
        }

        internal void OnDisable()
        {
            mBranchesTable.OnDisable();

            UnRegisterEvents();

            if (mMergeRequestTooltipPopup != null)
            {
                ClearMergeRequestCellHover();
                mMergeRequestTooltipPopup.Hide();
        }
        }

        internal void Update()
        {
            mProgressControls.UpdateProgress(mParentWindow.Get());

            UpdateProgressOverlay();
        }

        internal SerializableBranchesTabState GetSerializableState()
        {
            return new SerializableBranchesTabState(
                QueryViewTableSelection.GetSelectedInfo<BranchInfo>(mBranchesTable),
                mShowHiddenBranches);
        }

        internal void SetWorkingObjectInfo(BranchInfo branchInfo)
        {
            mFillBranchesView.UpdateWorkingObject(branchInfo, mWkInfo);
            mBranchesTable.RefreshRows();
        }

        internal void SetLaunchToolForTesting(
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor)
        {
            mShowDownloadPlasticExeWindow = showDownloadPlasticExeWindow;
            mProcessExecutor = processExecutor;
        }

        internal void RefreshAndSelect(RepObjectInfo objectToSelect)
        {
            List<IPlasticTreeNode> branchesToSelect = objectToSelect == null ?
                null : new List<IPlasticTreeNode> { new BranchTreeNode(
                    null, (BranchInfo)objectToSelect, null) };

            if (branchesToSelect == null && EditorWindow.focusedWindow == mParentWindow.Get())
                Selection.activeObject = null;

            mbShouldNotifySelectionAfterRefresh = true;

            mMergeRequestLoader?.Clean();
            mMergeRequestBadgeWidth = 0;

            mFillBranchesView.FillView(
                this,
                mProgressControls,
                null,
                null,
                null,
                branchesToSelect,
                FillBranchesView.ViewMode.List,
                mShowHiddenBranches);
        }

        void IRefreshableView.Refresh()
        {
            // VCS-1005209 - There are scenarios where the list of branches need to check for incoming changes.
            // For example, deleting the active branch will automatically switch your workspace to the parent changeset,
            // which might have incoming changes.
            if (mDeveloperIncomingChangesUpdater != null)
                mDeveloperIncomingChangesUpdater.Update(DateTime.Now);

            if (mGluonIncomingChangesUpdater != null)
                mGluonIncomingChangesUpdater.Update(DateTime.Now);

            RefreshAndSelect(null);
        }

        void IQueryRefreshableView.RefreshAndSelect(RepObjectInfo repObj)
        {
            RefreshAndSelect(repObj);
        }

        void IPlasticTree<BranchTreeNode>.FillItemsAndSelectRows(
            IPlasticTree treeModel,
            List<IPlasticTreeNode> itemsToSelect,
            Filter currentFilter)
        {
            ((IPlasticTable<object>)mBranchesTable).FillEntriesAndSelectRows(
                GetBranches(treeModel.GetNodes()),
                itemsToSelect == null ? null : GetBranches(itemsToSelect),
                currentFilter.FilterString);
        }

        BranchInfo IBranchMenuOperations.GetSelectedBranch()
        {
            return QueryViewTableSelection.GetSelectedInfo<BranchInfo>(mBranchesTable);
        }

        int IBranchMenuOperations.GetSelectedBranchesCount()
        {
            return mBranchesTable.GetSelectedRowsCount();
        }

        BranchSelectionHiddenState IBranchMenuOperations.GetSelectedBranchesHiddenState()
        {
            return mShowHiddenBranches ?
                BranchSelectionHiddenState.AllHidden: BranchSelectionHiddenState.AllNonHidden;
        }

        void IBranchMenuOperations.CreateBranch()
        {
            CreateBranch();
        }

        void IBranchMenuOperations.CreateTopLevelBranch() { }

        void IBranchMenuOperations.SwitchToBranch()
        {
            SwitchToBranchForMode();
        }

        void IBranchMenuOperations.MergeBranch()
        {
            mBranchOperations.MergeBranch(
                QueryViewTableSelection.GetSelectedRepository(mBranchesTable, mFillBranchesView),
                QueryViewTableSelection.GetSelectedInfo<BranchInfo>(mBranchesTable));
        }

        void IBranchMenuOperations.CherrypickBranch() { }

        void IBranchMenuOperations.MergeToBranch() { }

        void IBranchMenuOperations.PullBranch() { }

        void IBranchMenuOperations.PullRemoteBranch() { }

        void IBranchMenuOperations.SyncWithGit() { }

        void IBranchMenuOperations.PushBranch() { }

        void IBranchMenuOperations.DiffBranch()
        {
            LaunchDiffOperations.DiffBranch(
                mShowDownloadPlasticExeWindow,
                mProcessExecutor,
                QueryViewTableSelection.GetSelectedRepository(mBranchesTable, mFillBranchesView),
                QueryViewTableSelection.GetSelectedInfo<BranchInfo>(mBranchesTable),
                mIsGluonMode);
        }

        void IBranchMenuOperations.DiffWithAnotherBranch() { }

        void IBranchMenuOperations.ViewChangesets() { }

        void IBranchMenuOperations.RenameBranch()
        {
            RepositorySpec repSpec =
                QueryViewTableSelection.GetSelectedRepository(mBranchesTable, mFillBranchesView);
            BranchInfo branchInfo =
                QueryViewTableSelection.GetSelectedInfo<BranchInfo>(mBranchesTable);

            BranchRenameData branchRenameData = RenameBranchDialog.GetBranchRenameData(
                repSpec,
                branchInfo,
                mParentWindow.Get());

            mBranchOperations.RenameBranch(branchRenameData);
        }

        void IBranchMenuOperations.HideUnhideBranch()
        {
            if (mShowHiddenBranches)
            {
                mBranchOperations.UnhideBranch(
                    QueryViewTableSelection.GetSelectedRepositories(
                        mBranchesTable, mFillBranchesView),
                    QueryViewTableSelection.GetSelectedInfos<BranchInfo>(mBranchesTable));
                return;
            }

            mBranchOperations.HideBranch(
                QueryViewTableSelection.GetSelectedRepositories(
                    mBranchesTable, mFillBranchesView),
                QueryViewTableSelection.GetSelectedInfos<BranchInfo>(mBranchesTable));
        }

        void IBranchMenuOperations.DeleteBranch()
        {
            List<BranchInfo> branchesToDelete =
                QueryViewTableSelection.GetSelectedInfos<BranchInfo>(mBranchesTable);

            if (!DeleteBranchDialog.ConfirmDelete(mParentWindow.Get(), branchesToDelete))
                return;

            mBranchOperations.DeleteBranch(
                QueryViewTableSelection.GetSelectedRepositories(
                    mBranchesTable, mFillBranchesView),
                branchesToDelete,
                DeleteBranchOptions.IncludeChangesets,
                !mShowHiddenBranches);
        }

        void IBranchMenuOperations.CreateCodeReview()
        {
            RepositorySpec repSpec =
                QueryViewTableSelection.GetSelectedRepository(mBranchesTable, mFillBranchesView);
            BranchInfo branchInfo =
                QueryViewTableSelection.GetSelectedInfo<BranchInfo>(mBranchesTable);

            NewCodeReviewBehavior choice = SelectNewCodeReviewBehavior.For(repSpec.Server);

            switch (choice)
            {
                case NewCodeReviewBehavior.CreateAndOpenInDesktop:
                    mBranchOperations.CreateReview(repSpec, branchInfo, this);
                    break;
                case NewCodeReviewBehavior.RequestFromUnityCloud:
                    OpenRequestReviewPage.ForBranch(repSpec, branchInfo.BranchId);
                    break;
                case NewCodeReviewBehavior.Ask:
                default:
                    break;
            }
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
                mIsGluonMode);
        }

        void OpenMergeRequest(ReviewInfo mergeRequest)
        {
            CodeReviewsOperations.Open(
                mRepSpec,
                mergeRequest,
                bShowReviewChangesTab: false,
                progressControls: null,
                mWkInfo,
                this);
        }

        void IBranchMenuOperations.CreateMergeRequest()
        {
            RepositorySpec repSpec =
                QueryViewTableSelection.GetSelectedRepository(mBranchesTable, mFillBranchesView);
            BranchInfo sourceBranch =
                QueryViewTableSelection.GetSelectedInfo<BranchInfo>(mBranchesTable);

            if (repSpec == null || sourceBranch == null)
                return;

            CreateMergeRequestDialog.CreateMergeRequest(
                mParentWindow.Get(),
                mWkInfo,
                repSpec,
                sourceBranch,
                mWorkspaceWindow,
                this,
                new BranchResolver(),
                data => mBranchOperations.CreateMergeRequest(repSpec, data, this));
        }

        void IBranchMenuOperations.ViewPermissions() { }

        bool IShowInBranchExplorerMenuOperations.CanShowInBranchExplorer()
        {
            return ShowInBranchExplorerMenuUpdater.CanShowInBranchExplorer(
                mBranchesTable.GetSelectedRowsCount(),
                QueryViewTableSelection.GetSelectedRepository(mBranchesTable, mFillBranchesView),
                mRepSpec);
        }

        void IShowInBranchExplorerMenuOperations.ShowInBranchExplorer()
        {
            BranchInfo branchToShow =
                QueryViewTableSelection.GetSelectedInfo<BranchInfo>(mBranchesTable);

            if (branchToShow == null)
                return;

            ShowWindow.BranchExplorer().ShowObject(branchToShow);
        }

        string IGetQueryText.Get()
        {
            return QueryConstants.BuildBranchesQuery(
                new DateFilter(mDateFilterMenu.SelectedValue).GetLayoutFilter(),
                mShowHiddenBranches);
        }

        Filter IGetFilter.Get()
        {
            return new Filter(mFilterEntry.GetText());
        }

        void IGetFilter.Clear()
        {
            // Not used by the Plugin, needed for the Reset filters button
        }

        void FillBranchesView.IShowContentView.ShowContentPanel()
        {
            mEmptyStatePanel.UpdateContent(string.Empty);

            UpdateContentVisibility();

            if (!mbShouldNotifySelectionAfterRefresh)
                return;

            mbShouldNotifySelectionAfterRefresh = false;
            mDelayedSelectionRunner.Run();
        }

        void FillBranchesView.IShowContentView.ShowEmptyStatePanel(
            string explanationText, bool showResetFilterButton)
        {
            mbShouldNotifySelectionAfterRefresh = false;

            mEmptyStatePanel.UpdateContent(explanationText);

            UpdateContentVisibility();
        }

        bool FillBranchesView.IShowHiddenBranchesButton.IsChecked
        {
            get { return mShowHiddenBranches; }
            set { SetShowHiddenBranches(value); }
        }

        void RegisterEvents()
        {
            mBranchesTable.ListView.selectionChanged += OnTableSelectionChanged;
            mBranchesTable.ListView.itemsChosen += OnTableItemsChosen;
            mBranchesTable.RegisterCallback<KeyDownEvent>(OnTableKeyDown);
            mBranchesTable.RegisterCallback<ContextClickEvent>(OnTableContextClick);
            mBranchesTable.RegisterCallback<ContextualMenuPopulateEvent>(
                OnTablePopulateContextMenu);
            mBranchesTable.RegisterCallback<FocusInEvent>(OnTableFocusIn);
            mShowHiddenBranchesToggle.RegisterValueChangedCallback(
                OnShowHiddenBranchesToggleValueChanged);

            if (mMergeRequestLoader != null)
            {
                mMergeRequestLoader.MergeRequestsLoaded += OnMergeRequestsLoaded;
                mBranchesTable.RegisterCallback<PointerMoveEvent>(OnTablePointerMove);
                mBranchesTable.RegisterCallback<PointerLeaveEvent>(OnTablePointerLeave);
                mBranchesTable.RegisterCallback<WheelEvent>(
                    OnTableWheel, TrickleDown.TrickleDown);
                mBranchesTable.RegisterCallback<PointerDownEvent>(
                    OnTablePointerDown, TrickleDown.TrickleDown);
            }

            mFilterEntry.RegisterEvents();
        }

        void UnRegisterEvents()
        {
            mBranchesTable.ListView.selectionChanged -= OnTableSelectionChanged;
            mBranchesTable.ListView.itemsChosen -= OnTableItemsChosen;
            mBranchesTable.UnregisterCallback<KeyDownEvent>(OnTableKeyDown);
            mBranchesTable.UnregisterCallback<ContextClickEvent>(OnTableContextClick);
            mBranchesTable.UnregisterCallback<ContextualMenuPopulateEvent>(
                OnTablePopulateContextMenu);
            mBranchesTable.UnregisterCallback<FocusInEvent>(OnTableFocusIn);
            mShowHiddenBranchesToggle.UnregisterValueChangedCallback(
                OnShowHiddenBranchesToggleValueChanged);

            if (mMergeRequestLoader != null)
            {
                mMergeRequestLoader.MergeRequestsLoaded -= OnMergeRequestsLoaded;
                mBranchesTable.UnregisterCallback<PointerMoveEvent>(OnTablePointerMove);
                mBranchesTable.UnregisterCallback<PointerLeaveEvent>(OnTablePointerLeave);
                mBranchesTable.UnregisterCallback<WheelEvent>(
                    OnTableWheel, TrickleDown.TrickleDown);
                mBranchesTable.UnregisterCallback<PointerDownEvent>(
                    OnTablePointerDown, TrickleDown.TrickleDown);
            }

            mFilterEntry.UnRegisterEvents();
        }

        void OnTableSelectionChanged(IEnumerable<object> selectedItems)
        {
            mDelayedSelectionRunner.Run();
        }

        void OnTableItemsChosen(IEnumerable<object> chosenItems)
        {
            if (mBranchesTable.GetSelectedRowsCount() != 1)
                return;

            ((IBranchMenuOperations)this).DiffBranch();
        }

        void OnTableKeyDown(KeyDownEvent evt)
        {
            ProcessDataGridEvent.KeyDown(mMenu.ProcessKeyActionIfNeeded, evt);
        }

        void OnTableContextClick(ContextClickEvent evt)
        {
            ProcessDataGridEvent.ContextRequested(mBranchesTable, evt);
        }

        void OnTablePopulateContextMenu(ContextualMenuPopulateEvent evt)
        {
            ProcessDataGridEvent.PopulateContextMenu(mMenu, evt);
        }

        void OnTableFocusIn(FocusInEvent evt)
        {
            VisualElement previousFocusedElement = evt.relatedTarget as VisualElement;

            if (previousFocusedElement != null && mBranchesTable.Contains(previousFocusedElement))
                return;

            mBranchesTable.schedule.Execute(OnDelayedSelectionChanged);
        }

        void OnShowHiddenBranchesToggleValueChanged(ChangeEvent<bool> evt)
        {
            SetShowHiddenBranches(evt.newValue);

            TrackFeatureUseEvent.For(
                QueryViewTableSelection.GetSelectedRepository(mBranchesTable, mFillBranchesView),
                TrackFeatureUseEvent.Features.Branches.ToggleShowHiddenBranches);

            ((IRefreshableView)this).Refresh();
        }

        void OnMergeRequestsLoaded()
        {
            EditorDispatcher.Dispatch(mBranchesTable.RefreshRows);
        }

        void OnTablePointerMove(PointerMoveEvent evt)
        {
            VisualElement cell = FindMergeRequestCell(evt.target as VisualElement);
            BranchInfo branch = cell == null ? null :
                QueryViewTableDefinition.Branches.GetBadgeCellRow(mBranchesTable, cell)
                    as BranchInfo;
            long branchId = branch == null ? NO_BRANCH_ID : branch.Id;

            // Refreshing or scrolling can rebind the hovered cell to another branch
            if (cell == mHoveredMergeRequestCell && branchId == mHoveredBranchId)
                return;

            ClearMergeRequestCellHover();

            if (branch == null)
                return;

            mHoveredMergeRequestCell = cell;
            mHoveredBranchId = branchId;

            mMergeRequestTooltipPopup.OnTargetPointerEntered(
                mMergeRequestLoader, branch.Id, branch.BranchName, cell);
        }

        void OnTablePointerLeave(PointerLeaveEvent evt)
        {
            ClearMergeRequestCellHover();
        }

        void OnTableWheel(WheelEvent evt)
        {
            ClearMergeRequestCellHover();
        }

        void OnTablePointerDown(PointerDownEvent evt)
        {
            mMergeRequestTooltipPopup.Hide();
        }

        void ClearMergeRequestCellHover()
        {
            if (mHoveredMergeRequestCell == null)
                return;

            mHoveredMergeRequestCell = null;
            mHoveredBranchId = NO_BRANCH_ID;
            mMergeRequestTooltipPopup.OnTargetPointerLeft();
        }

        void DateFilterMenu_OnTypeSelected(DateFilter.Type dateFilterType)
        {
            ((IRefreshableView)this).Refresh();
        }

        void SetShowHiddenBranches(bool bShowHiddenBranches)
        {
            mShowHiddenBranches = bShowHiddenBranches;

            mShowHiddenBranchesToggle.SetValueWithoutNotify(bShowHiddenBranches);
            mShowHiddenBranchesToggle.Q<Image>().image = bShowHiddenBranches ?
                Images.GetUnhideIcon() :
                Images.GetHideIcon();
            mShowHiddenBranchesToggle.tooltip = bShowHiddenBranches ?
                PlasticLocalization.Name.DontShowHiddenBranchesTooltip.GetString() :
                PlasticLocalization.Name.ShowHiddenBranchesTooltip.GetString();
        }

        void UpdateContentVisibility()
        {
            mEmptyStatePanel.SetVisible(!mEmptyStatePanel.IsEmpty());
        }

        void UpdateProgressOverlay()
        {
            bool bIsOperationRunning = mProgressControls.IsOperationRunning();

            mBranchesTable.SetEnabled(!bIsOperationRunning);
            mDateFilterMenu.Menu.SetEnabled(!bIsOperationRunning);
            mShowHiddenBranchesToggle.SetEnabled(!bIsOperationRunning);

            mProgressOverlay.Update(bIsOperationRunning, mProgressControls.ProgressData);
        }

        float GetMergeRequestBadgeWidth()
        {
            if (mMergeRequestBadgeWidth == 0)
                mMergeRequestBadgeWidth =
                    MergeRequestStatusVisuals.GetBadgeWidth(mMergeRequestBadgeProbe);

            return mMergeRequestBadgeWidth;
        }

        void OnDelayedSelectionChanged()
        {
            if (!IsVisible)
                return;

            if (EditorWindow.focusedWindow != mParentWindow.Get())
                return;

            List<RepObjectInfo> selectedBranches =
                QueryViewTableSelection.GetSelectedInfos<RepObjectInfo>(mBranchesTable);

            if (selectedBranches.Count != 1)
                return;

            RepositorySpec repSpec =
                QueryViewTableSelection.GetSelectedRepository(mBranchesTable, mFillBranchesView);
            MountPointWithPath mountPoint = MountPointWithPath.BuildWorkspaceRootMountPoint(repSpec);
            RepObjectInfo cachedBranch = selectedBranches[0];

            BranchInfo resolvedBranch = null;
            IThreadWaiter waiter = ThreadWaiter.GetWaiter(10);
            waiter.Execute(
                threadOperationDelegate: delegate
                {
                    resolvedBranch = PlasticGui.Plastic.API.GetBranchInfo(
                        repSpec, cachedBranch.GUID);
                },
                afterOperationDelegate: delegate
                {
                    if (waiter.Exception != null)
                    {
                        ExceptionsHandler.DisplayException(waiter.Exception);
                        return;
                    }

                    List<RepObjectInfo> currentSelectedBranches =
                        QueryViewTableSelection.GetSelectedInfos<RepObjectInfo>(mBranchesTable);

                    if (currentSelectedBranches.Count != 1 ||
                        !currentSelectedBranches[0].Equals(cachedBranch))
                        return;

                    SelectedRepObjectInfoData.SetActiveObject(resolvedBranch, repSpec, mountPoint);
                });
        }

        static VisualElement FindMergeRequestCell(VisualElement element)
        {
            while (element != null)
            {
                if (element.name == PlasticTableCellBuilder.BADGE_CELL_NAME)
                    return element;

                element = element.parent;
            }

            return null;
        }

        static List<object> GetBranches(IEnumerable<IPlasticTreeNode> nodes)
        {
            List<object> result = new List<object>();

            foreach (BranchTreeNode node in nodes)
                result.Add(node.BranchInfo);

            return result;
        }

        void BuildComponents(FillBranchesView fillBranchesView)
        {
            mBranchesTable = new PlasticTable<object>(
                QueryViewTableDefinition.Branches.BuildColumns(
                    bShowMergeRequestStatusColumn: mMergeRequestLoader != null),
                QueryViewTableDefinition.Branches.BuildCellRenderFunction(
                    fillBranchesView,
                    () => mBranchesTable.RefreshRows(),
                    fillBranchesView.GetWorkingBranch,
                    () => mShowHiddenBranches,
                    mMergeRequestLoader,
                    GetMergeRequestBadgeWidth),
                QueryViewTableDefinition.GetRowKey,
                QueryViewTableDefinition.BuildColumnComparers(
                    ViewType.BranchesView, fillBranchesView),
                QueryViewTableDefinition.BuildFilterFunction(
                    ViewType.BranchesView, fillBranchesView),
                selectionType: SelectionType.Multiple,
                defaultSortColumnName: QueryViewTableDefinition.CREATION_DATE_COLUMN_NAME,
                bDefaultAscendingSort: false,
                serializationName: UnityConstants.BRANCHES_TABLE_NAME,
                legacySettingsName: UnityConstants.BRANCHES_LEGACY_TABLE_SETTINGS_NAME,
                legacySettingsColumnNamesByIndex:
                    QueryViewTableDefinition.BuildLegacyColumnNamesByIndex(
                        ViewType.BranchesView),
                defaultSelectionFunc: row => true,
                afterItemsChangedAction: fillBranchesView.ShowContentOrEmptyState);

            mEmptyStatePanel = new EmptyStateMessagePanel();
            mEmptyStatePanel.SetVisible(false);

            mProgressOverlay = new ViewProgressOverlay();

            VisualElement tableArea = new VisualElement();
            tableArea.style.flexGrow = 1;
            tableArea.Add(mBranchesTable);
            tableArea.Add(mEmptyStatePanel);

            if (mMergeRequestLoader != null)
            {
                mMergeRequestBadgeProbe = new BadgePanel();
                tableArea.Add(mMergeRequestBadgeProbe);

                mMergeRequestTooltipPopup = new MergeRequestTooltipPopup(
                    tableArea,
                    mRepSpec,
                    TooltipPopup.PlacementMode.BottomEdgeAlignedLeft,
                    OpenMergeRequest);
            }

            VisualElement content = EntriesPacker.CreateVPanel(
                tableArea,
                mProgressOverlay.Element);
            content.style.flexGrow = 1;

            mRoot = EntriesPacker.CreateVPanel();
            mRoot.style.flexGrow = 1;

            mFilterEntry = new FilterEntry<object>(mBranchesTable, mRoot);

            mRoot.Add(BuildToolbar());
            mRoot.Add(content);

            SetShowHiddenBranches(mShowHiddenBranches);

            RegisterEvents();
        }

        VisualElement BuildToolbar()
        {
            UnityEditor.UIElements.Toolbar toolbar = ControlBuilder.Toolbar.Create();

            mRefreshButton = ControlBuilder.Toolbar.CreateImageButtonLeft(
                Images.GetRefreshIcon(),
                PlasticLocalization.Name.RefreshButton.GetString(),
                () => ((IRefreshableView)this).Refresh());

            mDateFilterMenu = ControlBuilder.Toolbar.CreateEnumFilterMenu(
                UnityConstants.BRANCHES_DATE_FILTER_SETTING_NAME,
                DateFilter.Type.LastMonth,
                DateFilterMenu_OnTypeSelected);
            mDateFilterMenu.Menu.style.width = UnityConstants.TOOLBAR_DATE_FILTER_COMBO_WIDTH;

            ToolbarSpacer spacer = new ToolbarSpacer();
            spacer.style.flexGrow = 1;

            mShowHiddenBranchesToggle = ControlBuilder.Toolbar.CreateImageToggle(
                Images.GetHideIcon(),
                PlasticLocalization.Name.ShowHiddenBranchesTooltip.GetString());

            toolbar.Add(mRefreshButton);
            toolbar.Add(mDateFilterMenu.Menu);
            toolbar.Add(spacer);
            toolbar.Add(mShowHiddenBranchesToggle);
            toolbar.Add(mFilterEntry.SearchField);

            return toolbar;
        }

        bool mShowHiddenBranches;
        bool mbShouldNotifySelectionAfterRefresh;
        float mMergeRequestBadgeWidth;

        PlasticTable<object> mBranchesTable;
        BadgePanel mMergeRequestBadgeProbe;
        MergeRequestTooltipPopup mMergeRequestTooltipPopup;
        VisualElement mHoveredMergeRequestCell;
        long mHoveredBranchId = NO_BRANCH_ID;
        EmptyStateMessagePanel mEmptyStatePanel;
        ViewProgressOverlay mProgressOverlay;
        VisualElement mRoot;
        ToolbarButton mRefreshButton;
        EnumFilterMenu<DateFilter.Type> mDateFilterMenu;
        ToolbarToggle mShowHiddenBranchesToggle;
        FilterEntry<object> mFilterEntry;

        LaunchTool.IProcessExecutor mProcessExecutor;
        LaunchTool.IShowDownloadPlasticExeWindow mShowDownloadPlasticExeWindow;

        readonly BranchesViewMenu mMenu;
        readonly AsyncMergeRequestLoader mMergeRequestLoader;
        readonly DelayedActionBySecondsRunner mDelayedSelectionRunner;
        readonly BranchOperations mBranchOperations;
        readonly FillBranchesView mFillBranchesView;
        readonly SwitchAndShelve.IEnableSwitchAndShelveFeatureDialog mEnableSwitchAndShelveFeatureDialog;
        readonly IShelvePendingChangesQuestionerBuilder mShelvePendingChangesQuestionerBuilder;
        readonly ProgressControlsForViews mProgressControls;
        readonly bool mIsGluonMode;
        readonly IGetUVCSWindow mParentWindow;
        readonly IPendingChangesUpdater mPendingChangesUpdater;
        readonly GluonIncomingChangesUpdater mGluonIncomingChangesUpdater;
        readonly IncomingChangesUpdater mDeveloperIncomingChangesUpdater;
        readonly WorkspaceOperationsMonitor mWorkspaceOperationsMonitor;
        readonly ISaveAssets mSaveAssets;
        readonly IAssetStatusCache mAssetStatusCache;
        readonly IShelvedChangesUpdater mShelvedChangesUpdater;
        readonly IGluonUpdateReport mGluonUpdateReport;
        readonly WorkspaceWindow mWorkspaceWindow;
        readonly ViewHost mViewHost;
        readonly WorkspaceInfo mWkInfo;
        readonly RepositorySpec mRepSpec;

        const long NO_BRANCH_ID = -1;
    }
}
