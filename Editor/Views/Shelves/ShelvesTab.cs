using System.Collections.Generic;

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

using Codice.CM.Common;
using Codice.CM.Common.Mount;
using GluonGui.WorkspaceWindow.Views.WorkspaceExplorer.Explorer;
using PlasticGui;
using PlasticGui.WorkspaceWindow;
using PlasticGui.WorkspaceWindow.QueryViews;
using PlasticGui.WorkspaceWindow.QueryViews.Shelves;
using Unity.PlasticSCM.Editor.AssetUtils;
using Unity.PlasticSCM.Editor.AssetUtils.Processor;
using Unity.PlasticSCM.Editor.Inspector.Properties;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Progress;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.UI.UIElements.DataGrid;
using Unity.PlasticSCM.Editor.UI.UIElements.Table;
using Unity.PlasticSCM.Editor.Views.QueryViews;

using GluonShelveOperations = GluonGui.WorkspaceWindow.Views.Shelves.ShelveOperations;

namespace Unity.PlasticSCM.Editor.Views.Shelves
{
    internal class ShelvesTab :
        IRefreshableView,
        IShelveMenuOperations,
        ShelvesViewMenu.IMenuOperations,
        IGetQueryText,
        IGetFilter,
        FillShelvesView.IShowContentView,
        FillShelvesView.IShelvesList
    {
        internal GenericMenu Menu { get { return mMenu.Menu; } }
        internal PlasticTable<object> Table { get { return mShelvesTable; } }
        internal IShelveMenuOperations Operations { get { return this; } }
        internal string EmptyStateMessage { get { return mEmptyStatePanel.Text; } }
        internal IProgressControls ProgressControls { get { return mProgressControls; } }
        internal ToolbarButton RefreshButton { get { return mRefreshButton; } }
        internal ToolbarMenu OwnerFilterMenu { get { return mOwnerFilterMenu.Menu; } }
        internal ToolbarSearchField SearchField { get { return mFilterEntry.SearchField; } }

        internal IGetRepositorySpec RepositorySpecGetterForTesting
        {
            get { return mFillShelvesView; }
        }

        internal VisualElement Root { get { return mRoot; } }

        internal bool IsVisible { get; set; }

        internal enum OwnerFilter
        {
            MyShelves,
            AllShelves
        }

        internal ShelvesTab(
            WorkspaceInfo wkInfo,
            ChangesetInfo shelveToSelect,
            WorkspaceWindow workspaceWindow,
            IMergeViewLauncher mergeViewLauncher,
            GluonShelveOperations.ICheckinView pendingChangesTab,
            IProgressOperationHandler progressOperationHandler,
            IUpdateProgress updateProgress,
            IShelvedChangesUpdater shelvedChangesUpdater,
            ISaveAssets saveAssets,
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor,
            WorkspaceOperationsMonitor workspaceOperationsMonitor,
            IGetUVCSWindow parentWindow,
            bool isGluonMode)
        {
            mWkInfo = wkInfo;
            mRepSpec = PlasticGui.Plastic.API.GetRepositorySpec(mWkInfo);
            mRefreshView = workspaceWindow;
            mMergeViewLauncher = mergeViewLauncher;
            mPendingChangesTab = pendingChangesTab;
            mProgressOperationHandler = progressOperationHandler;
            mUpdateProgress = updateProgress;
            mShelvedChangesUpdater = shelvedChangesUpdater;
            mSaveAssets = saveAssets;
            mShowDownloadPlasticExeWindow = showDownloadPlasticExeWindow;
            mProcessExecutor = processExecutor;
            mWorkspaceOperationsMonitor = workspaceOperationsMonitor;
            mParentWindow = parentWindow;
            mIsGluonMode = isGluonMode;

            mProgressControls = new ProgressControlsForViews();

            mDelayedSelectionRunner = new DelayedActionBySecondsRunner(
                OnDelayedSelectionChanged, UnityConstants.SELECTION_DELAYED_INPUT_ACTION_INTERVAL);

            mFillShelvesView = new FillShelvesView(wkInfo, this, this, this);

            mMenu = new ShelvesViewMenu(this, this);

            BuildComponents(mFillShelvesView);

            RefreshAndSelect(shelveToSelect);
        }

        internal void OnEnable()
        {
            mShelvesTable.OnEnable();

            RegisterEvents();
        }

        internal void OnDisable()
        {
            mShelvesTable.OnDisable();

            UnRegisterEvents();
        }

        internal void Update()
        {
            mProgressControls.UpdateProgress(mParentWindow.Get());

            UpdateProgressOverlay();
        }

        internal void RefreshAndSelect(RepObjectInfo repObj)
        {
            if (EditorWindow.focusedWindow == mParentWindow.Get())
                Selection.activeObject = null;

            mbShouldNotifySelectionAfterRefresh = true;

            mFillShelvesView.FillView(
                this,
                mProgressControls,
                null,
                null,
                (ChangesetInfo)repObj);
        }

        void IRefreshableView.Refresh()
        {
            RefreshAndSelect(null);
        }

        void FillShelvesView.IShelvesList.Fill(
            List<object> shelves,
            ChangesetInfo shelveToSelect,
            Filter filter)
        {
            List<object> shelvesToSelect = shelveToSelect == null ?
                null : new List<object> { shelveToSelect };

            ((IPlasticTable<object>)mShelvesTable).FillEntriesAndSelectRows(
                shelves, shelvesToSelect, filter.FilterString);
        }

        int IShelveMenuOperations.GetSelectedShelvesCount()
        {
            return mShelvesTable.GetSelectedRowsCount();
        }

        void IShelveMenuOperations.OpenSelectedShelveInNewWindow()
        {
            LaunchDiffOperations.DiffChangeset(
                mShowDownloadPlasticExeWindow,
                mProcessExecutor,
                QueryViewTableSelection.GetSelectedRepository(
                    mShelvesTable, mFillShelvesView),
                QueryViewTableSelection.GetSelectedInfo<ChangesetInfo>(mShelvesTable),
                mIsGluonMode);
        }

        void IShelveMenuOperations.ApplyShelveInWorkspace()
        {
            bool isCancelled;
            mSaveAssets.UnderWorkspaceWithConfirmation(
                mWkInfo.ClientPath, mWorkspaceOperationsMonitor,
                canContinueWithDirtyScenes: false,
                out isCancelled);

            if (isCancelled)
                return;

            ChangesetInfo shelveToApply =
                QueryViewTableSelection.GetSelectedInfo<ChangesetInfo>(mShelvesTable);

            if (mIsGluonMode)
            {
                GluonShelveOperations.ApplyPartialShelveset(
                    mWkInfo,
                    shelveToApply,
                    mRefreshView,
                    PlasticExeLauncher.BuildForResolveConflicts(
                        mWkInfo, true, mShowDownloadPlasticExeWindow),
                    this,
                    mProgressControls,
                    mPendingChangesTab,
                    mUpdateProgress,
                    mProgressOperationHandler,
                    mShelvedChangesUpdater);
                return;
            }

            ShelveOperations.ApplyShelveInWorkspace(
                mRepSpec,
                shelveToApply,
                mMergeViewLauncher,
                mProgressOperationHandler);
        }

        void IShelveMenuOperations.DeleteShelve()
        {
            ShelveOperations.DeleteShelve(
                QueryViewTableSelection.GetSelectedRepositories(
                    mShelvesTable, mFillShelvesView),
                QueryViewTableSelection.GetSelectedInfos<ChangesetInfo>(mShelvesTable),
                this,
                mProgressControls,
                mShelvedChangesUpdater);
        }

        ChangesetInfo ShelvesViewMenu.IMenuOperations.GetSelectedShelve()
        {
            return QueryViewTableSelection.GetSelectedInfo<ChangesetInfo>(mShelvesTable);
        }

        string IGetQueryText.Get()
        {
            return QueryConstants.BuildShelvesQuery(
                mOwnerFilterMenu.SelectedValue == OwnerFilter.MyShelves);
        }

        Filter IGetFilter.Get()
        {
            return new Filter(mFilterEntry.GetText());
        }

        void IGetFilter.Clear() { }

        void FillShelvesView.IShowContentView.ShowContentPanel()
        {
            mEmptyStatePanel.UpdateContent(string.Empty);

            UpdateContentVisibility();

            if (!mbShouldNotifySelectionAfterRefresh)
                return;

            mbShouldNotifySelectionAfterRefresh = false;
            mDelayedSelectionRunner.Run();
        }

        void FillShelvesView.IShowContentView.ShowEmptyStatePanel(
            string explanationText, bool showResetFilterButton)
        {
            mbShouldNotifySelectionAfterRefresh = false;

            mEmptyStatePanel.UpdateContent(explanationText);

            UpdateContentVisibility();
        }

        void OnDelayedSelectionChanged()
        {
            if (!IsVisible)
                return;

            if (EditorWindow.focusedWindow != mParentWindow.Get())
                return;

            List<RepObjectInfo> selectedShelves =
                QueryViewTableSelection.GetSelectedInfos<RepObjectInfo>(mShelvesTable);

            if (selectedShelves.Count != 1)
                return;

            RepositorySpec repSpec = QueryViewTableSelection.GetSelectedRepository(
                mShelvesTable, mFillShelvesView);

            MountPointWithPath mountPoint =
                MountPointWithPath.BuildWorkspaceRootMountPoint(repSpec);

            SelectedRepObjectInfoData.SetActiveObject(selectedShelves[0], repSpec, mountPoint);
        }

        void RegisterEvents()
        {
            mShelvesTable.ListView.selectionChanged += OnTableSelectionChanged;
            mShelvesTable.ListView.itemsChosen += OnTableItemsChosen;
            mShelvesTable.RegisterCallback<KeyDownEvent>(OnTableKeyDown);
            mShelvesTable.RegisterCallback<ContextClickEvent>(OnTableContextClick);
            mShelvesTable.RegisterCallback<ContextualMenuPopulateEvent>(
                OnTablePopulateContextMenu);
            mShelvesTable.RegisterCallback<FocusInEvent>(OnTableFocusIn);

            mFilterEntry.RegisterEvents();
        }

        void UnRegisterEvents()
        {
            mShelvesTable.ListView.selectionChanged -= OnTableSelectionChanged;
            mShelvesTable.ListView.itemsChosen -= OnTableItemsChosen;
            mShelvesTable.UnregisterCallback<KeyDownEvent>(OnTableKeyDown);
            mShelvesTable.UnregisterCallback<ContextClickEvent>(OnTableContextClick);
            mShelvesTable.UnregisterCallback<ContextualMenuPopulateEvent>(
                OnTablePopulateContextMenu);
            mShelvesTable.UnregisterCallback<FocusInEvent>(OnTableFocusIn);

            mFilterEntry.UnRegisterEvents();
        }

        void OnTableSelectionChanged(IEnumerable<object> selectedItems)
        {
            mDelayedSelectionRunner.Run();
        }

        void OnTableItemsChosen(IEnumerable<object> chosenItems)
        {
            if (mShelvesTable.GetSelectedRowsCount() != 1)
                return;

            ((IShelveMenuOperations)this).OpenSelectedShelveInNewWindow();
        }

        void OnTableKeyDown(KeyDownEvent evt)
        {
            if (mShelvesTable.GetSelectedRowsCount() == 0)
                return;

            ProcessDataGridEvent.KeyDown(mMenu.ProcessKeyActionIfNeeded, evt);
        }

        void OnTableContextClick(ContextClickEvent evt)
        {
            if (mShelvesTable.GetSelectedRowsCount() == 0)
                return;

            ProcessDataGridEvent.ContextRequested(mShelvesTable, evt);
        }

        void OnTablePopulateContextMenu(ContextualMenuPopulateEvent evt)
        {
            ProcessDataGridEvent.PopulateContextMenu(mMenu, evt);
        }

        void OnTableFocusIn(FocusInEvent evt)
        {
            VisualElement previousFocusedElement = evt.relatedTarget as VisualElement;

            if (previousFocusedElement != null &&
                mShelvesTable.Contains(previousFocusedElement))
                return;

            mShelvesTable.schedule.Execute(OnDelayedSelectionChanged);
        }

        void OwnerFilterMenu_OnOwnerSelected(OwnerFilter ownerFilter)
        {
            ((IRefreshableView)this).Refresh();
        }

        void UpdateContentVisibility()
        {
            mEmptyStatePanel.SetVisible(!mEmptyStatePanel.IsEmpty());
        }

        void UpdateProgressOverlay()
        {
            bool bIsOperationRunning = mProgressControls.IsOperationRunning();

            mShelvesTable.SetEnabled(!bIsOperationRunning);
            mOwnerFilterMenu.Menu.SetEnabled(!bIsOperationRunning);

            mProgressOverlay.Update(bIsOperationRunning, mProgressControls.ProgressData);
        }

        void BuildComponents(FillShelvesView fillShelvesView)
        {
            mShelvesTable = new PlasticTable<object>(
                QueryViewTableDefinition.BuildColumns(ViewType.ShelvesView),
                QueryViewTableDefinition.BuildCellRenderFunction(
                    ViewType.ShelvesView,
                    fillShelvesView,
                    () => mShelvesTable.RefreshRows(),
                    getObjectInfoToHighlightFunc: null),
                QueryViewTableDefinition.GetRowKey,
                QueryViewTableDefinition.BuildColumnComparers(
                    ViewType.ShelvesView, fillShelvesView),
                QueryViewTableDefinition.BuildFilterFunction(
                    ViewType.ShelvesView, fillShelvesView),
                selectionType: SelectionType.Multiple,
                defaultSortColumnName: QueryViewTableDefinition.CREATION_DATE_COLUMN_NAME,
                bDefaultAscendingSort: false,
                serializationName: UnityConstants.SHELVES_TABLE_NAME,
                legacySettingsName: UnityConstants.SHELVES_LEGACY_TABLE_SETTINGS_NAME,
                legacySettingsColumnNamesByIndex:
                    QueryViewTableDefinition.BuildLegacyColumnNamesByIndex(
                        ViewType.ShelvesView),
                defaultSelectionFunc: row => true,
                afterItemsChangedAction: fillShelvesView.ShowContentOrEmptyState);

            mEmptyStatePanel = new EmptyStateMessagePanel();
            mEmptyStatePanel.SetVisible(false);

            mProgressOverlay = new ViewProgressOverlay();

            VisualElement tableArea = new VisualElement();
            tableArea.style.flexGrow = 1;
            tableArea.Add(mShelvesTable);
            tableArea.Add(mEmptyStatePanel);

            VisualElement content = EntriesPacker.CreateVPanel(
                tableArea,
                mProgressOverlay.Element);
            content.style.flexGrow = 1;

            mRoot = EntriesPacker.CreateVPanel();
            mRoot.style.flexGrow = 1;

            mFilterEntry = new FilterEntry<object>(mShelvesTable, mRoot);

            mRoot.Add(BuildToolbar());
            mRoot.Add(content);

            RegisterEvents();
        }

        VisualElement BuildToolbar()
        {
            UnityEditor.UIElements.Toolbar toolbar = ControlBuilder.Toolbar.Create();

            mRefreshButton = ControlBuilder.Toolbar.CreateImageButtonLeft(
                Images.GetRefreshIcon(),
                PlasticLocalization.Name.RefreshButton.GetString(),
                () => ((IRefreshableView)this).Refresh());

            mOwnerFilterMenu = ControlBuilder.Toolbar.CreateEnumFilterMenu(
                UnityConstants.SHELVES_OWNER_FILTER_SETTING_NAME,
                OwnerFilter.MyShelves,
                OwnerFilterMenu_OnOwnerSelected);
            mOwnerFilterMenu.Menu.style.width = UnityConstants.TOOLBAR_OWNER_FILTER_COMBO_WIDTH;

            ToolbarSpacer spacer = new ToolbarSpacer();
            spacer.style.flexGrow = 1;

            toolbar.Add(mRefreshButton);
            toolbar.Add(mOwnerFilterMenu.Menu);
            toolbar.Add(spacer);
            toolbar.Add(mFilterEntry.SearchField);

            return toolbar;
        }

        bool mbShouldNotifySelectionAfterRefresh;
        PlasticTable<object> mShelvesTable;
        EmptyStateMessagePanel mEmptyStatePanel;
        ViewProgressOverlay mProgressOverlay;
        VisualElement mRoot;
        ToolbarButton mRefreshButton;
        EnumFilterMenu<OwnerFilter> mOwnerFilterMenu;
        FilterEntry<object> mFilterEntry;

        readonly ShelvesViewMenu mMenu;
        readonly DelayedActionBySecondsRunner mDelayedSelectionRunner;
        readonly FillShelvesView mFillShelvesView;
        readonly ProgressControlsForViews mProgressControls;
        readonly bool mIsGluonMode;
        readonly IGetUVCSWindow mParentWindow;
        readonly WorkspaceOperationsMonitor mWorkspaceOperationsMonitor;
        readonly LaunchTool.IProcessExecutor mProcessExecutor;
        readonly ISaveAssets mSaveAssets;
        readonly LaunchTool.IShowDownloadPlasticExeWindow mShowDownloadPlasticExeWindow;
        readonly IShelvedChangesUpdater mShelvedChangesUpdater;
        readonly IUpdateProgress mUpdateProgress;
        readonly IProgressOperationHandler mProgressOperationHandler;
        readonly GluonShelveOperations.ICheckinView mPendingChangesTab;
        readonly IMergeViewLauncher mMergeViewLauncher;
        readonly IRefreshView mRefreshView;
        readonly RepositorySpec mRepSpec;
        readonly WorkspaceInfo mWkInfo;
    }
}
