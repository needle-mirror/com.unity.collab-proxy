using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.CM.Common;
using Codice.Client.Common;
using Codice.Client.Common.EventTracking;
using Codice.Utils;
using GluonGui;
using PlasticGui;
using PlasticGui.WorkspaceWindow;
using PlasticGui.WorkspaceWindow.Diff;
using PlasticGui.WorkspaceWindow.History;
using PlasticGui.WorkspaceWindow.Open;
using PlasticGui.WorkspaceWindow.Configuration;
using Unity.PlasticSCM.Editor.AssetsOverlays.Cache;
using Unity.PlasticSCM.Editor.AssetUtils;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Progress;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.UI.UIElements.DataGrid;
using Unity.PlasticSCM.Editor.UI.UIElements.Table;

using GluonIncomingChangesUpdater = PlasticGui.Gluon.WorkspaceWindow.IncomingChangesUpdater;
using GluonRevertOperation = GluonGui.WorkspaceWindow.Views.Details.History.RevertOperation;
using HistoryDescriptor = GluonGui.WorkspaceWindow.Views.Details.History.HistoryDescriptor;
using OpenRevisionOperation = PlasticGui.WorkspaceWindow.History.OpenRevisionOperation;

using Unity.PlasticSCM.Editor.Diff;

namespace Unity.PlasticSCM.Editor.Views.History
{
    internal class HistoryTab :
        IRefreshableView,
        HistoryViewLogic.IHistoryView,
        HistoryListViewMenu.IMenuOperations,
        IOpenMenuOperations,
        IHistoryViewMenuOperations
    {
        internal GenericMenu Menu { get { return mMenu.Menu; } }
        internal PlasticTable<RepObjectInfo> Table { get { return mTable; } }
        internal string EmptyStateMessage { get { return mEmptyStatePanel.Text; } }
        internal IProgressControls ProgressControls { get { return mProgressControls; } }
        internal ToolbarButton RefreshButton { get { return mRefreshButton; } }
        internal ToolbarSearchField SearchField { get { return mFilterEntry.SearchField; } }
        internal Button CloseButton { get { return mCloseButton; } }
        internal Label TitleLabel { get { return mTitleLabel; } }

        internal VisualElement Root { get { return mRoot; } }

        internal HistoryTab(
            WorkspaceInfo wkInfo,
            ViewHost viewHost,
            IWorkspaceWindow workspaceWindow,
            IAssetStatusCache assetStatusCache,
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor,
            IPendingChangesUpdater pendingChangesUpdater,
            IncomingChangesUpdater developerIncomingChangesUpdater,
            GluonIncomingChangesUpdater gluonIncomingChangesUpdater,
            IGetUVCSWindow parentWindow,
            bool isGluonMode,
            Action closeViewAction)
        {
            mWkInfo = wkInfo;
            mViewHost = viewHost;
            mWorkspaceWindow = workspaceWindow;
            mAssetStatusCache = assetStatusCache;
            mShowDownloadPlasticExeWindow = showDownloadPlasticExeWindow;
            mProcessExecutor = processExecutor;
            mPendingChangesUpdater = pendingChangesUpdater;
            mDeveloperIncomingChangesUpdater = developerIncomingChangesUpdater;
            mGluonIncomingChangesUpdater = gluonIncomingChangesUpdater;
            mParentWindow = parentWindow;
            mIsGluonMode = isGluonMode;

            mProgressControls = new ProgressControlsForViews();

            mDelayedSelectionRunner = new DelayedActionBySecondsRunner(
                OnDelayedSelectionChanged, UnityConstants.SELECTION_DELAYED_INPUT_ACTION_INTERVAL);

            mMenu = new HistoryListViewMenu(this, this, this);

            BuildComponents(closeViewAction);

            mHistoryViewLogic = new HistoryViewLogic(
                wkInfo, this, mProgressControls);
        }

        internal void RefreshForItem(
            RepositorySpec repSpec,
            long itemId,
            string path,
            bool isDirectory)
        {
            mRepSpec = repSpec;
            mItemId = itemId;
            mPath = path;
            mIsDirectory = isDirectory;

            mTitleLabel.text = GetViewTitle(mPath);

            mTable.ListView.ClearSelection();

            ((IRefreshableView)this).Refresh();
        }

        internal void OnEnable()
        {
            mTable.OnEnable();

            RegisterEvents();
        }

        internal void OnDisable()
        {
            mTable.OnDisable();

            UnRegisterEvents();

            GetWindowIfOpened.Diff()?.ClearIfShownFrom(DiffSource.History);
        }

        internal SerializableHistoryTabState GetSerializableState()
        {
            return new SerializableHistoryTabState(mRepSpec, mItemId, mPath, mIsDirectory);
        }

        internal void Update()
        {
            mProgressControls.UpdateProgress(mParentWindow.Get());

            UpdateProgressOverlay();
        }

        internal void SetLaunchToolForTesting(
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor)
        {
            mShowDownloadPlasticExeWindow = showDownloadPlasticExeWindow;
            mProcessExecutor = processExecutor;
        }

        void IRefreshableView.Refresh()
        {
            mHistoryViewLogic.RefreshForItem(mRepSpec, mItemId, new CancelToken());
        }

        void HistoryViewLogic.IHistoryView.UpdateData(
            List<ResolvedUser> resolvedUsers,
            ResolvedUser currentUser,
            Dictionary<BranchInfo, ChangesetInfo> branchesAndChangesets,
            BranchInfo workingBranch,
            HistoryRevisionList list,
            long loadedRevisionId,
            WorkspaceUIConfiguration config)
        {
            mRevisions = list.GetRevisions();
            mLoadedRevisionId = loadedRevisionId;

            ((IPlasticTable<RepObjectInfo>)mTable).FillEntriesAndSelectRows(
                mRevisions,
                mTable.GetSelectedRows(),
                mFilterEntry.GetText());
        }

        long HistoryListViewMenu.IMenuOperations.GetSelectedChangesetId()
        {
            return GetSelectedChangesetId();
        }

        SelectedHistoryGroupInfo IHistoryViewMenuOperations.GetSelectedHistoryGroupInfo()
        {
            return SelectedHistoryGroupInfo.BuildFromSelection(
                mTable.GetSelectedRows(),
                GetSelectedHistoryRevisions(),
                mLoadedRevisionId,
                mIsDirectory);
        }

        void IOpenMenuOperations.Open()
        {
            OpenRevisionOperation.Open(
                mRepSpec,
                Path.GetFileName(mPath),
                GetSelectedHistoryRevisions());
        }

        void IOpenMenuOperations.OpenWith()
        {
            OpenRevisionOperation.OpenWith(
                mRepSpec,
                FileSystemOperation.GetExePath(),
                Path.GetFileName(mPath),
                GetSelectedHistoryRevisions());
        }

        void IOpenMenuOperations.OpenWithCustom(string exePath, string args)
        {
        }

        void IOpenMenuOperations.OpenInExplorer()
        {
        }

        void IHistoryViewMenuOperations.SaveRevisionAs()
        {
            TrackFeatureUseEvent.For(
                mRepSpec,
                TrackFeatureUseEvent.Features.UnityPackage.SaveRevisionFromFileHistory);

            HistoryRevision revision = GetSelectedHistoryRevision();

            string defaultFileName = DefaultRevisionName.Get(
                Path.GetFileName(mPath), revision.ChangeSet);

            string destinationPath = SaveAction.GetDestinationPath(
                mWkInfo.ClientPath, mPath, defaultFileName);

            if (string.IsNullOrEmpty(destinationPath))
                return;

            SaveRevisionOperation.SaveRevision(
                mRepSpec,
                destinationPath,
                revision,
                mProgressControls);
        }

        void IHistoryViewMenuOperations.DiffWithPrevious()
        {
            HistoryRevision revision = GetSelectedHistoryRevision();

            IUnityDiffWindow diffWindow = ShowWindow.Diff();
            diffWindow.ShowDiffFromHistory(
                GetRevisionFromId(revision.ParentRevisionId),
                revision,
                mRepSpec,
                mPath,
                mItemId,
                showDiffInDesktopApp: () => DiffWithPreviousInDesktopApp(revision));
        }

        void IHistoryViewMenuOperations.DiffSelectedRevisions()
        {
            HistoryRevision leftRevision;
            HistoryRevision rightRevision;
            GetOrderedSelectedRevisions(out leftRevision, out rightRevision);

            IUnityDiffWindow diffWindow = ShowWindow.Diff();
            diffWindow.ShowDiffFromHistory(
                leftRevision,
                rightRevision,
                mRepSpec,
                mPath,
                mItemId,
                showDiffInDesktopApp: () => DiffSelectedRevisionsInDesktopApp(
                    leftRevision, rightRevision));
        }

        void DiffWithPreviousInDesktopApp(HistoryRevision revision)
        {
            DiffOperation.DiffWithPrevious(
                mWkInfo,
                mRepSpec,
                Path.GetFileName(mPath),
                string.Empty,
                revision.Id,
                mItemId,
                revision.ChangeSet,
                mProgressControls,
                PlasticExeLauncher.BuildForDiffRevision(mRepSpec, mIsGluonMode, mShowDownloadPlasticExeWindow),
                null);
        }

        void DiffSelectedRevisionsInDesktopApp(
            HistoryRevision leftRevision, HistoryRevision rightRevision)
        {
            DiffOperation.DiffRevisions(
                mWkInfo,
                mRepSpec,
                Path.GetFileName(mPath),
                string.Empty,
                mItemId,
                leftRevision,
                rightRevision,
                mProgressControls,
                PlasticExeLauncher.BuildForDiffSelectedRevisions(mRepSpec, mIsGluonMode, mShowDownloadPlasticExeWindow),
                null);
        }

        void GetOrderedSelectedRevisions(
            out HistoryRevision leftRevision,
            out HistoryRevision rightRevision)
        {
            List<HistoryRevision> revisions = GetSelectedHistoryRevisions();

            bool areReversed = revisions[0].Id > revisions[1].Id;

            leftRevision = revisions[(areReversed) ? 1 : 0];
            rightRevision = revisions[(areReversed) ? 0 : 1];
        }

        void IHistoryViewMenuOperations.DiffChangeset()
        {
            LaunchDiffOperations.DiffChangeset(
                mShowDownloadPlasticExeWindow,
                mProcessExecutor,
                mRepSpec,
                GetSelectedChangesetId(),
                mIsGluonMode);
        }

        void IHistoryViewMenuOperations.RevertToThisRevision()
        {
            HistoryRevision revision = GetSelectedHistoryRevision();

            string fullPath = GetFullPath(mWkInfo.ClientPath, mPath);

            if (mIsGluonMode)
            {
                HistoryDescriptor historyDescriptor = new HistoryDescriptor(
                    mRepSpec, fullPath, mItemId, revision.Id, mIsDirectory);

                GluonRevertOperation.RevertToThisRevision(
                    mWkInfo,
                    mViewHost,
                    mProgressControls,
                    historyDescriptor,
                    revision,
                    mPendingChangesUpdater,
                    mGluonIncomingChangesUpdater,
                    () => RefreshAsset.UnityAssetDatabase(mAssetStatusCache));
                return;
            }

            RevertOperation.RevertToThisRevision(
                mWkInfo,
                mProgressControls,
                mWorkspaceWindow,
                mRepSpec,
                revision,
                fullPath,
                mPendingChangesUpdater,
                mDeveloperIncomingChangesUpdater,
                null,
                () => RefreshAsset.UnityAssetDatabase(mAssetStatusCache));
        }

        static string GetFullPath(string wkPath, string path)
        {
            if (PathHelper.IsContainedOn(path, wkPath))
                return path;

            return WorkspacePath.GetWorkspacePathFromCmPath(
                wkPath, path, Path.DirectorySeparatorChar);
        }

        void RegisterEvents()
        {
            mTable.ListView.selectionChanged += OnTableSelectionChanged;
            mTable.ListView.itemsChosen += OnTableItemsChosen;
            mTable.RegisterCallback<KeyDownEvent>(OnTableKeyDown);
            mTable.RegisterCallback<ContextClickEvent>(OnTableContextClick);
            mTable.RegisterCallback<ContextualMenuPopulateEvent>(
                OnTablePopulateContextMenu);
            mCloseButton.RegisterCallback<MouseEnterEvent>(OnCloseButtonMouseEnter);
            mCloseButton.RegisterCallback<MouseLeaveEvent>(OnCloseButtonMouseLeave);

            mFilterEntry.RegisterEvents();
        }

        void UnRegisterEvents()
        {
            mTable.ListView.selectionChanged -= OnTableSelectionChanged;
            mTable.ListView.itemsChosen -= OnTableItemsChosen;
            mTable.UnregisterCallback<KeyDownEvent>(OnTableKeyDown);
            mTable.UnregisterCallback<ContextClickEvent>(OnTableContextClick);
            mTable.UnregisterCallback<ContextualMenuPopulateEvent>(
                OnTablePopulateContextMenu);
            mCloseButton.UnregisterCallback<MouseEnterEvent>(OnCloseButtonMouseEnter);
            mCloseButton.UnregisterCallback<MouseLeaveEvent>(OnCloseButtonMouseLeave);

            mFilterEntry.UnRegisterEvents();
        }

        void OnTableSelectionChanged(IEnumerable<object> selectedItems)
        {
            mDelayedSelectionRunner.Run();
        }

        void OnTableItemsChosen(IEnumerable<object> chosenItems)
        {
            OnRowDoubleClickAction();
        }

        void OnTableKeyDown(KeyDownEvent evt)
        {
            if (mTable.GetSelectedRowsCount() == 0)
                return;

            ProcessDataGridEvent.KeyDown(mMenu.ProcessKeyActionIfNeeded, evt);
        }

        void OnTableContextClick(ContextClickEvent evt)
        {
            if (mTable.GetSelectedRowsCount() == 0)
                return;

            ProcessDataGridEvent.ContextRequested(mTable, evt);
        }

        void OnTablePopulateContextMenu(ContextualMenuPopulateEvent evt)
        {
            ProcessDataGridEvent.PopulateContextMenu(mMenu, evt);
        }

        void OnItemsChanged(IEnumerable<RepObjectInfo> items)
        {
            mEmptyStatePanel.UpdateContent(items.Any() ?
                string.Empty :
                PlasticLocalization.Name.NoRevisionsMatchingFilters.GetString());

            mEmptyStatePanel.SetVisible(!mEmptyStatePanel.IsEmpty());
        }

        void OnDelayedSelectionChanged()
        {
            List<RepObjectInfo> selection = mTable.GetSelectedRows();

            if (selection.Count == 0)
                return;

            IUnityDiffWindow diffWindow = GetWindowIfOpened.Diff();

            if (diffWindow == null)
                return;

            if (selection.Count == 2 &&
                selection[0] is HistoryRevision firstRevision &&
                selection[1] is HistoryRevision secondRevision)
            {
                bool areReversed = firstRevision.Id > secondRevision.Id;
                HistoryRevision leftRevision = areReversed ? secondRevision : firstRevision;
                HistoryRevision rightRevision = areReversed ? firstRevision : secondRevision;

                diffWindow.ShowDiffFromHistory(
                    leftRevision,
                    rightRevision,
                    mRepSpec,
                    mPath,
                    mItemId,
                    showDiffInDesktopApp: () => DiffSelectedRevisionsInDesktopApp(
                        leftRevision, rightRevision));
                return;
            }

            RepObjectInfo lastSelectedObject = selection[0];

            if (lastSelectedObject is HistoryRevision historyRevision)
            {
                diffWindow.ShowDiffFromHistory(
                    GetRevisionFromId(historyRevision.ParentRevisionId),
                    historyRevision,
                    mRepSpec,
                    mPath,
                    mItemId,
                    showDiffInDesktopApp: () => DiffWithPreviousInDesktopApp(historyRevision));

                return;
            }

            if (lastSelectedObject is MoveRealizationInfo moveRealizationInfo)
            {
                diffWindow.ShowMoveRealizationInfo(moveRealizationInfo);
                return;
            }

            if (lastSelectedObject is RemovedRealizationInfo)
            {
                diffWindow.ShowRemovedRealizationInfo();
                return;
            }
        }

        void OnRowDoubleClickAction()
        {
            if (mTable.GetSelectedRowsCount() != 1)
                return;

            RepObjectInfo selectedObject = mTable.GetSelectedRow();

            if (selectedObject is HistoryRevision selectedRevision)
            {
                ShowWindow.Diff().ShowDiffFromHistory(
                    null,
                    selectedRevision,
                    mRepSpec,
                    mPath,
                    mItemId,
                    showDiffInDesktopApp: () => DiffWithPreviousInDesktopApp(selectedRevision));
                return;
            }

            if (selectedObject is MoveRealizationInfo moveRealizationInfo)
            {
                ShowWindow.Diff().ShowMoveRealizationInfo(moveRealizationInfo);
                return;
            }

            if (selectedObject is RemovedRealizationInfo)
            {
                ShowWindow.Diff().ShowRemovedRealizationInfo();
                return;
            }
        }

        List<HistoryRevision> GetSelectedHistoryRevisions()
        {
            return mTable.GetSelectedRows().OfType<HistoryRevision>().ToList();
        }

        HistoryRevision GetSelectedHistoryRevision()
        {
            List<HistoryRevision> revisions = GetSelectedHistoryRevisions();

            if (revisions.Count == 0)
                return null;

            return revisions[0];
        }

        long GetSelectedChangesetId()
        {
            foreach (RepObjectInfo info in mTable.GetSelectedRows())
            {
                if (info is HistoryRevision)
                    return ((HistoryRevision)info).ChangeSet;

                if (info is MoveRealizationInfo)
                    return ((MoveRealizationInfo)info).DstDirRev.Changeset;

                if (info is RemovedRealizationInfo)
                    return ((RemovedRealizationInfo)info).DirRev.Changeset;
            }

            return -1;
        }

        HistoryRevision GetRevisionFromId(long revisionId)
        {
            return mRevisions.SingleOrDefault(r => r.Id == revisionId) as HistoryRevision;
        }

        void UpdateProgressOverlay()
        {
            bool bIsOperationRunning = mProgressControls.IsOperationRunning();

            mTable.SetEnabled(!bIsOperationRunning);

            mProgressOverlay.Update(bIsOperationRunning, mProgressControls.ProgressData);
        }

        static string GetViewTitle(string path)
        {
            path = PathHelper.RemoveLastSlash(
                path, Path.DirectorySeparatorChar);

            return PlasticLocalization.GetString(
                PlasticLocalization.Name.HistoryViewTitle,
                Path.GetFileName(path));
        }

        void BuildComponents(Action closeViewAction)
        {
            string wkPath = mWkInfo.ClientPath;

            mTable = new PlasticTable<RepObjectInfo>(
                HistoryTableDefinition.BuildColumns(),
                HistoryTableDefinition.BuildCellRenderFunction(
                    wkPath,
                    () => mRepSpec,
                    () => mLoadedRevisionId,
                    () => mTable.RefreshRows()),
                HistoryTableDefinition.GetRowKey,
                HistoryTableDefinition.BuildColumnComparers(wkPath, () => mRepSpec),
                HistoryTableDefinition.BuildFilterFunction(wkPath, () => mRepSpec),
                selectionType: SelectionType.Multiple,
                defaultSortColumnName: HistoryTableDefinition.CREATION_DATE_COLUMN_NAME,
                bDefaultAscendingSort: false,
                serializationName: UnityConstants.HISTORY_TABLE_NAME,
                legacySettingsName: UnityConstants.HISTORY_LEGACY_TABLE_SETTINGS_NAME,
                legacySettingsColumnNamesByIndex:
                    HistoryTableDefinition.BuildLegacyColumnNamesByIndex(),
                defaultSelectionFunc: row => true,
                afterItemsChangedAction: OnItemsChanged,
                bCanHideFirstColumn: true);

            mEmptyStatePanel = new EmptyStateMessagePanel();
            mEmptyStatePanel.SetVisible(false);

            mProgressOverlay = new ViewProgressOverlay();

            VisualElement tableArea = new VisualElement();
            tableArea.style.flexGrow = 1;
            tableArea.Add(mTable);
            tableArea.Add(mEmptyStatePanel);

            VisualElement content = EntriesPacker.CreateVPanel(
                tableArea,
                mProgressOverlay.Element);
            content.style.flexGrow = 1;

            mRoot = EntriesPacker.CreateVPanel();
            mRoot.style.flexGrow = 1;

            mFilterEntry = new FilterEntry<RepObjectInfo>(mTable, mRoot);

            mRoot.Add(BuildToolbar(closeViewAction));
            mRoot.Add(content);

            RegisterEvents();
        }

        VisualElement BuildToolbar(Action closeViewAction)
        {
            UnityEditor.UIElements.Toolbar toolbar = ControlBuilder.Toolbar.Create();

            mRefreshButton = ControlBuilder.Toolbar.CreateImageButtonLeft(
                Images.GetRefreshIcon(),
                PlasticLocalization.Name.RefreshButton.GetString(),
                () => ((IRefreshableView)this).Refresh());

            mTitleLabel = new Label();
            mTitleLabel.style.color = UnityStyles.Colors.TreeLabel;
            mTitleLabel.style.fontSize = TITLE_FONT_SIZE;
            mTitleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            mTitleLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
            mTitleLabel.style.alignSelf = Align.Center;
            mTitleLabel.style.marginLeft = TITLE_LEFT_MARGIN;

            ToolbarSpacer spacer = new ToolbarSpacer();
            spacer.style.flexGrow = 1;

            mCloseButton = BuildCloseButton(closeViewAction);

            toolbar.Add(mRefreshButton);
            toolbar.Add(mTitleLabel);
            toolbar.Add(spacer);
            toolbar.Add(mFilterEntry.SearchField);
            toolbar.Add(mCloseButton);

            return toolbar;
        }

        static Button BuildCloseButton(Action closeViewAction)
        {
            Button result = ControlBuilder.Button.CreateImageButton(
                Images.GetCloseIcon(),
                string.Empty,
                closeViewAction);
            result.style.width = CLOSE_BUTTON_SIZE;
            result.style.height = CLOSE_BUTTON_SIZE;
            result.style.alignSelf = Align.Center;
            result.style.backgroundColor = Color.clear;
            result.style.borderTopWidth = 0;
            result.style.borderBottomWidth = 0;
            result.style.borderLeftWidth = 0;
            result.style.borderRightWidth = 0;
            result.style.paddingLeft = CLOSE_BUTTON_PADDING;
            result.style.paddingRight = CLOSE_BUTTON_PADDING;
            result.style.paddingTop = CLOSE_BUTTON_PADDING;
            result.style.paddingBottom = CLOSE_BUTTON_PADDING;
            return result;
        }

        static void OnCloseButtonMouseEnter(MouseEnterEvent evt)
        {
            ((VisualElement)evt.currentTarget).style.backgroundColor = StyleKeyword.Null;
        }

        static void OnCloseButtonMouseLeave(MouseLeaveEvent evt)
        {
            ((VisualElement)evt.currentTarget).style.backgroundColor = Color.clear;
        }

        bool mIsDirectory;
        long mItemId;
        long mLoadedRevisionId;
        string mPath;
        RepositorySpec mRepSpec;
        List<RepObjectInfo> mRevisions = new List<RepObjectInfo>();

        PlasticTable<RepObjectInfo> mTable;
        EmptyStateMessagePanel mEmptyStatePanel;
        ViewProgressOverlay mProgressOverlay;
        VisualElement mRoot;
        ToolbarButton mRefreshButton;
        Label mTitleLabel;
        Button mCloseButton;
        FilterEntry<RepObjectInfo> mFilterEntry;

        LaunchTool.IProcessExecutor mProcessExecutor;
        LaunchTool.IShowDownloadPlasticExeWindow mShowDownloadPlasticExeWindow;

        readonly DelayedActionBySecondsRunner mDelayedSelectionRunner;
        readonly HistoryListViewMenu mMenu;
        readonly HistoryViewLogic mHistoryViewLogic;
        readonly ProgressControlsForViews mProgressControls;
        readonly bool mIsGluonMode;
        readonly IGetUVCSWindow mParentWindow;
        readonly IPendingChangesUpdater mPendingChangesUpdater;
        readonly IncomingChangesUpdater mDeveloperIncomingChangesUpdater;
        readonly GluonIncomingChangesUpdater mGluonIncomingChangesUpdater;
        readonly IAssetStatusCache mAssetStatusCache;
        readonly IWorkspaceWindow mWorkspaceWindow;
        readonly ViewHost mViewHost;
        readonly WorkspaceInfo mWkInfo;

        const int TITLE_FONT_SIZE = 12;
        const int TITLE_LEFT_MARGIN = 6;
        const int CLOSE_BUTTON_SIZE = 20;
        const int CLOSE_BUTTON_PADDING = 2;
    }
}
