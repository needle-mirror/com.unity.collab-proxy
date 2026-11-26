using System.Collections.Generic;

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

using Codice.CM.Common;
using GluonGui;
using PlasticGui;
using PlasticGui.WorkspaceWindow;
using PlasticGui.WorkspaceWindow.QueryViews;
using PlasticGui.WorkspaceWindow.QueryViews.Labels;
using PlasticGui.WorkspaceWindow.Views.QueryViews.Labels;
using PlasticGui.WorkspaceWindow.Update;
using Unity.PlasticSCM.Editor.AssetsOverlays.Cache;
using Unity.PlasticSCM.Editor.AssetUtils;
using Unity.PlasticSCM.Editor.Inspector.Properties;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Progress;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.UI.UIElements.DataGrid;
using Unity.PlasticSCM.Editor.UI.UIElements.Table;
using Unity.PlasticSCM.Editor.Views.Labels.Dialogs;
using Unity.PlasticSCM.Editor.Views.Merge;
using Unity.PlasticSCM.Editor.Views.QueryViews;

using GluonIncomingChangesUpdater = PlasticGui.Gluon.WorkspaceWindow.IncomingChangesUpdater;
using IGluonUpdateReport = PlasticGui.Gluon.IUpdateReport;

namespace Unity.PlasticSCM.Editor.Views.Labels
{
    internal partial class LabelsTab :
        IRefreshableView,
        IQueryRefreshableView,
        ILabelMenuOperations,
        IShowInBranchExplorerMenuOperations,
        IGetQueryText,
        IGetFilterText,
        FillLabelsView.IShowContentView
    {
        internal PlasticTable<object> Table { get { return mLabelsTable; } }
        internal GenericMenu Menu { get { return mMenu.Menu; } }
        internal ILabelMenuOperations Operations { get { return this; } }
        internal string EmptyStateMessage { get { return mEmptyStatePanel.Text; } }
        internal IProgressControls ProgressControls { get { return mProgressControls; } }
        internal ToolbarButton RefreshButton { get { return mRefreshButton; } }
        internal ToolbarMenu DateFilterMenu { get { return mDateFilterMenu.Menu; } }
        internal ToolbarSearchField SearchField { get { return mFilterEntry.SearchField; } }

        internal VisualElement Root { get { return mRoot; } }

        internal bool IsVisible { get; set; }

        internal LabelsTab(
            WorkspaceInfo wkInfo,
            WorkspaceWindow workspaceWindow,
            IViewSwitcher viewSwitcher,
            IMergeViewLauncher mergeViewLauncher,
            ViewHost viewHost,
            IUpdateReport updateReport,
            IGluonUpdateReport gluonUpdateReport,
            IPendingChangesUpdater pendingChangesUpdater,
            IncomingChangesUpdater developerIncomingChangesUpdater,
            GluonIncomingChangesUpdater gluonIncomingChangesUpdater,
            IShelvedChangesUpdater shelvedChangesUpdater,
            IAssetStatusCache assetStatusCache,
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor,
            IGetUVCSWindow parentWindow,
            bool isGluonMode)
        {
            mWkInfo = wkInfo;
            mRepSpec = PlasticGui.Plastic.API.GetRepositorySpec(mWkInfo);
            mViewHost = viewHost;
            mWorkspaceWindow = workspaceWindow;
            mShowDownloadPlasticExeWindow = showDownloadPlasticExeWindow;
            mProcessExecutor = processExecutor;
            mParentWindow = parentWindow;
            mIsGluonMode = isGluonMode;
            mGluonUpdateReport = gluonUpdateReport;
            mPendingChangesUpdater = pendingChangesUpdater;
            mGluonIncomingChangesUpdater = gluonIncomingChangesUpdater;
            mShelvedChangesUpdater = shelvedChangesUpdater;
            mAssetStatusCache = assetStatusCache;
            mShelvePendingChangesQuestionerBuilder =
                new ShelvePendingChangesQuestionerBuilder(mParentWindow);
            mEnableSwitchAndShelveFeatureDialog = new EnableSwitchAndShelveFeature(
                PlasticGui.Plastic.API.GetRepositorySpec(mWkInfo),
                mParentWindow);

            mProgressControls = new ProgressControlsForViews();

            mDelayedSelectionRunner = new DelayedActionBySecondsRunner(
                OnDelayedSelectionChanged, UnityConstants.SELECTION_DELAYED_INPUT_ACTION_INTERVAL);

            mFillLabelsView = new FillLabelsView(
                wkInfo,
                null,
                null,
                this,
                this,
                this);

            IShowInBranchExplorerMenuOperations showInBranchExplorerMenuOperations =
                mIsGluonMode ? null : this;

            mMenu = LabelsViewMenu.BuildForContextMenu(
                this,
                showInBranchExplorerMenuOperations);

            BuildComponents(mFillLabelsView);

            mLabelOperations = new LabelOperations(
                wkInfo,
                workspaceWindow,
                mergeViewLauncher,
                this,
                ViewType.LabelsView,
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

            RefreshAndSelect(null);
        }

        internal void OnEnable()
        {
            mLabelsTable.OnEnable();

            RegisterEvents();
        }

        internal void OnDisable()
        {
            mLabelsTable.OnDisable();

            UnRegisterEvents();
        }

        internal void Update()
        {
            mProgressControls.UpdateProgress(mParentWindow.Get());

            UpdateProgressOverlay();
        }

        internal void RefreshAndSelect(RepObjectInfo repObj)
        {
            List<object> labelsToSelect = repObj == null ?
                null : new List<object> { repObj };

            if (EditorWindow.focusedWindow == mParentWindow.Get())
                Selection.activeObject = null;

            mbShouldNotifySelectionAfterRefresh = true;

            mFillLabelsView.FillView(
                mLabelsTable,
                mProgressControls,
                null,
                null,
                null,
                labelsToSelect);
        }

        void IRefreshableView.Refresh()
        {
            RefreshAndSelect(null);
        }

        void IQueryRefreshableView.RefreshAndSelect(RepObjectInfo repObj)
        {
            RefreshAndSelect(repObj);
        }

        int ILabelMenuOperations.GetSelectedLabelsCount()
        {
            return mLabelsTable.GetSelectedRowsCount();
        }

        void ILabelMenuOperations.CreateLabel()
        {
            LabelCreationData labelCreationData = CreateLabelDialog.CreateLabel(
                mParentWindow.Get(), mWkInfo);

            mLabelOperations.CreateLabel(
                labelCreationData,
                RefreshAsset.BeforeLongAssetOperation,
                items => RefreshAsset.AfterLongAssetOperation(
                    mAssetStatusCache,
                    ProjectPackages.ShouldBeResolvedFromUpdateReport(mWkInfo, items)));
        }

        void ILabelMenuOperations.ApplyLabelToWorkspace()
        {
            RepositorySpec repSpec =
                QueryViewTableSelection.GetSelectedRepository(mLabelsTable, mFillLabelsView);
            MarkerExtendedInfo label =
                QueryViewTableSelection.GetSelectedInfo<MarkerExtendedInfo>(mLabelsTable);

            mLabelOperations.ApplyLabelToWorkspace(repSpec, label);
        }

        void ILabelMenuOperations.SwitchToLabel()
        {
            RepositorySpec repSpec =
                QueryViewTableSelection.GetSelectedRepository(mLabelsTable, mFillLabelsView);
            MarkerExtendedInfo label =
                QueryViewTableSelection.GetSelectedInfo<MarkerExtendedInfo>(mLabelsTable);

            mLabelOperations.SwitchToLabel(
                repSpec,
                label,
                RefreshAsset.BeforeLongAssetOperation,
                items => RefreshAsset.AfterLongAssetOperation(
                    mAssetStatusCache,
                    ProjectPackages.ShouldBeResolvedFromUpdateReport(mWkInfo, items)));
        }

        void ILabelMenuOperations.BrowseRepositoryOnLabel() { }

        void ILabelMenuOperations.DiffWithAnotherLabel() { }

        void ILabelMenuOperations.DiffSelectedLabels()
        {
            RepositorySpec repSpec =
                QueryViewTableSelection.GetSelectedRepository(mLabelsTable, mFillLabelsView);
            List<MarkerExtendedInfo> selectedLabels =
                QueryViewTableSelection.GetSelectedInfos<MarkerExtendedInfo>(mLabelsTable);

            if (selectedLabels.Count < 2)
                return;

            LaunchDiffOperations.DiffSelectedLabels(
                mShowDownloadPlasticExeWindow,
                mProcessExecutor,
                repSpec,
                selectedLabels[0],
                selectedLabels[1],
                mIsGluonMode);
        }

        void ILabelMenuOperations.MergeLabel()
        {
            RepositorySpec repSpec =
                QueryViewTableSelection.GetSelectedRepository(mLabelsTable, mFillLabelsView);
            MarkerExtendedInfo label =
                QueryViewTableSelection.GetSelectedInfo<MarkerExtendedInfo>(mLabelsTable);

            mLabelOperations.MergeLabel(repSpec, label);
        }

        void ILabelMenuOperations.MergeToLabel() { }

        void ILabelMenuOperations.CreateBranchFromLabel()
        {
            CreateBranchForMode();
        }

        void ILabelMenuOperations.RenameLabel()
        {
            RepositorySpec repSpec =
                QueryViewTableSelection.GetSelectedRepository(mLabelsTable, mFillLabelsView);
            MarkerExtendedInfo label =
                QueryViewTableSelection.GetSelectedInfo<MarkerExtendedInfo>(mLabelsTable);

            LabelRenameData labelRenameData = RenameLabelDialog.GetLabelRenameData(
                repSpec,
                label,
                mParentWindow.Get());

            mLabelOperations.RenameLabel(labelRenameData);
        }

        void ILabelMenuOperations.DeleteLabel()
        {
            RepositorySpec repSpec =
                QueryViewTableSelection.GetSelectedRepository(mLabelsTable, mFillLabelsView);
            MarkerExtendedInfo label =
                QueryViewTableSelection.GetSelectedInfo<MarkerExtendedInfo>(mLabelsTable);

            mLabelOperations.DeleteLabel(
                new List<RepositorySpec>() { repSpec },
                new List<MarkerExtendedInfo>() { label });
        }

        void ILabelMenuOperations.ViewPermissions() { }

        bool IShowInBranchExplorerMenuOperations.CanShowInBranchExplorer()
        {
            return ShowInBranchExplorerMenuUpdater.CanShowInBranchExplorer(
                mLabelsTable.GetSelectedRowsCount(),
                QueryViewTableSelection.GetSelectedRepository(mLabelsTable, mFillLabelsView),
                mRepSpec);
        }

        void IShowInBranchExplorerMenuOperations.ShowInBranchExplorer()
        {
            MarkerExtendedInfo labelToShow =
                QueryViewTableSelection.GetSelectedInfo<MarkerExtendedInfo>(mLabelsTable);

            if (labelToShow == null)
                return;

            ShowWindow.BranchExplorer().ShowObject(labelToShow);
        }

        string IGetQueryText.Get()
        {
            return GetLabelsQuery(new DateFilter(mDateFilterMenu.SelectedValue));
        }

        string IGetFilterText.Get()
        {
            return mFilterEntry.GetText();
        }

        void IGetFilterText.Clear()
        {
            // Not used by the Plugin, needed for the Reset filters button
        }

        void FillLabelsView.IShowContentView.ShowContentPanel()
        {
            mEmptyStatePanel.UpdateContent(string.Empty);

            UpdateContentVisibility();

            if (!mbShouldNotifySelectionAfterRefresh)
                return;

            mbShouldNotifySelectionAfterRefresh = false;
            mDelayedSelectionRunner.Run();
        }

        void FillLabelsView.IShowContentView.ShowEmptyStatePanel(
            string explanationText, bool showResetFilterButton)
        {
            mbShouldNotifySelectionAfterRefresh = false;

            mEmptyStatePanel.UpdateContent(explanationText);

            UpdateContentVisibility();
        }

        void RegisterEvents()
        {
            mLabelsTable.ListView.selectionChanged += OnTableSelectionChanged;
            mLabelsTable.ListView.itemsChosen += OnTableItemsChosen;
            mLabelsTable.RegisterCallback<KeyDownEvent>(OnTableKeyDown);
            mLabelsTable.RegisterCallback<ContextClickEvent>(OnTableContextClick);
            mLabelsTable.RegisterCallback<ContextualMenuPopulateEvent>(
                OnTablePopulateContextMenu);
            mLabelsTable.RegisterCallback<FocusInEvent>(OnTableFocusIn);

            mFilterEntry.RegisterEvents();
        }

        void UnRegisterEvents()
        {
            mLabelsTable.ListView.selectionChanged -= OnTableSelectionChanged;
            mLabelsTable.ListView.itemsChosen -= OnTableItemsChosen;
            mLabelsTable.UnregisterCallback<KeyDownEvent>(OnTableKeyDown);
            mLabelsTable.UnregisterCallback<ContextClickEvent>(OnTableContextClick);
            mLabelsTable.UnregisterCallback<ContextualMenuPopulateEvent>(
                OnTablePopulateContextMenu);
            mLabelsTable.UnregisterCallback<FocusInEvent>(OnTableFocusIn);

            mFilterEntry.UnRegisterEvents();
        }

        void OnTableSelectionChanged(IEnumerable<object> selectedItems)
        {
            mDelayedSelectionRunner.Run();
        }

        void OnTableItemsChosen(IEnumerable<object> chosenItems)
        {
            if (mLabelsTable.GetSelectedRowsCount() != 1)
                return;

            ((ILabelMenuOperations)this).BrowseRepositoryOnLabel();
        }

        void OnTableKeyDown(KeyDownEvent evt)
        {
            ProcessDataGridEvent.KeyDown(mMenu.ProcessKeyActionIfNeeded, evt);
        }

        void OnTableContextClick(ContextClickEvent evt)
        {
            ProcessDataGridEvent.ContextRequested(mLabelsTable, evt);
        }

        void OnTablePopulateContextMenu(ContextualMenuPopulateEvent evt)
        {
            ProcessDataGridEvent.PopulateContextMenu(mMenu, evt);
        }

        void OnTableFocusIn(FocusInEvent evt)
        {
            VisualElement previousFocusedElement = evt.relatedTarget as VisualElement;

            if (previousFocusedElement != null && mLabelsTable.Contains(previousFocusedElement))
                return;

            mLabelsTable.schedule.Execute(OnDelayedSelectionChanged);
        }

        void DateFilterMenu_OnTypeSelected(DateFilter.Type dateFilterType)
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

            mLabelsTable.SetEnabled(!bIsOperationRunning);
            mDateFilterMenu.Menu.SetEnabled(!bIsOperationRunning);

            mProgressOverlay.Update(bIsOperationRunning, mProgressControls.ProgressData);
        }

        void OnDelayedSelectionChanged()
        {
            if (!IsVisible)
                return;

            if (EditorWindow.focusedWindow != mParentWindow.Get())
                return;

            List<RepObjectInfo> selectedLabels =
                QueryViewTableSelection.GetSelectedInfos<RepObjectInfo>(mLabelsTable);

            if (selectedLabels.Count != 1)
                return;

            RepositorySpec repSpec =
                QueryViewTableSelection.GetSelectedRepository(mLabelsTable, mFillLabelsView);

            SelectedRepObjectInfoData.SetActiveObject(selectedLabels[0], repSpec);
        }

        static string GetLabelsQuery(DateFilter dateFilter)
        {
            if (dateFilter.FilterType == DateFilter.Type.AllTime)
                return QueryConstants.LabelsBeginningQuery;

            string whereClause = QueryConstants.GetDateWhereClause(
                dateFilter.GetTimeAgo());

            return string.Format("{0} {1}",
                QueryConstants.LabelsBeginningQuery,
                whereClause);
        }

        void BuildComponents(FillLabelsView fillLabelsView)
        {
            mLabelsTable = new PlasticTable<object>(
                QueryViewTableDefinition.BuildColumns(ViewType.LabelsView),
                QueryViewTableDefinition.BuildCellRenderFunction(
                    ViewType.LabelsView,
                    fillLabelsView,
                    () => mLabelsTable.RefreshRows()),
                QueryViewTableDefinition.GetRowKey,
                QueryViewTableDefinition.BuildColumnComparers(
                    ViewType.LabelsView, fillLabelsView),
                QueryViewTableDefinition.BuildFilterFunction(
                    ViewType.LabelsView, fillLabelsView),
                selectionType: SelectionType.Multiple,
                defaultSortColumnName: QueryViewTableDefinition.CREATION_DATE_COLUMN_NAME,
                bDefaultAscendingSort: false,
                serializationName: UnityConstants.LABELS_TABLE_NAME,
                legacySettingsName: UnityConstants.LABELS_LEGACY_TABLE_SETTINGS_NAME,
                legacySettingsColumnNamesByIndex:
                    QueryViewTableDefinition.BuildLegacyColumnNamesByIndex(ViewType.LabelsView),
                defaultSelectionFunc: row => true,
                afterItemsChangedAction: fillLabelsView.ShowContentOrEmptyState);

            mEmptyStatePanel = new EmptyStateMessagePanel();
            mEmptyStatePanel.SetVisible(false);

            mProgressOverlay = new ViewProgressOverlay();

            VisualElement tableArea = new VisualElement();
            tableArea.style.flexGrow = 1;
            tableArea.Add(mLabelsTable);
            tableArea.Add(mEmptyStatePanel);

            VisualElement content = EntriesPacker.CreateVPanel(
                tableArea,
                mProgressOverlay.Element);
            content.style.flexGrow = 1;

            mRoot = EntriesPacker.CreateVPanel();
            mRoot.style.flexGrow = 1;

            mFilterEntry = new FilterEntry<object>(mLabelsTable, mRoot);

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

            mDateFilterMenu = ControlBuilder.Toolbar.CreateEnumFilterMenu(
                UnityConstants.LABELS_DATE_FILTER_SETTING_NAME,
                DateFilter.Type.LastMonth,
                DateFilterMenu_OnTypeSelected);
            mDateFilterMenu.Menu.style.width = UnityConstants.TOOLBAR_DATE_FILTER_COMBO_WIDTH;

            ToolbarSpacer spacer = new ToolbarSpacer();
            spacer.style.flexGrow = 1;

            toolbar.Add(mRefreshButton);
            toolbar.Add(mDateFilterMenu.Menu);
            toolbar.Add(spacer);
            toolbar.Add(mFilterEntry.SearchField);

            return toolbar;
        }

        bool mbShouldNotifySelectionAfterRefresh;
        PlasticTable<object> mLabelsTable;
        EmptyStateMessagePanel mEmptyStatePanel;
        ViewProgressOverlay mProgressOverlay;
        VisualElement mRoot;
        ToolbarButton mRefreshButton;
        EnumFilterMenu<DateFilter.Type> mDateFilterMenu;
        FilterEntry<object> mFilterEntry;

        readonly LabelsViewMenu mMenu;
        readonly DelayedActionBySecondsRunner mDelayedSelectionRunner;
        readonly LabelOperations mLabelOperations;
        readonly LaunchTool.IShowDownloadPlasticExeWindow mShowDownloadPlasticExeWindow;
        readonly LaunchTool.IProcessExecutor mProcessExecutor;

        readonly FillLabelsView mFillLabelsView;

        readonly bool mIsGluonMode;
        readonly ViewHost mViewHost;
        readonly IGluonUpdateReport mGluonUpdateReport;
        readonly WorkspaceWindow mWorkspaceWindow;
        readonly ProgressControlsForViews mProgressControls;
        readonly IGetUVCSWindow mParentWindow;
        readonly WorkspaceInfo mWkInfo;
        readonly RepositorySpec mRepSpec;
        readonly IPendingChangesUpdater mPendingChangesUpdater;
        readonly GluonIncomingChangesUpdater mGluonIncomingChangesUpdater;
        readonly IShelvePendingChangesQuestionerBuilder mShelvePendingChangesQuestionerBuilder;
        readonly IShelvedChangesUpdater mShelvedChangesUpdater;
        readonly IAssetStatusCache mAssetStatusCache;
        readonly SwitchAndShelve.IEnableSwitchAndShelveFeatureDialog mEnableSwitchAndShelveFeatureDialog;
    }
}
