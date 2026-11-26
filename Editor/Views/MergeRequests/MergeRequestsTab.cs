using System.Collections.Generic;

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

using Codice.Client.Common;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow;
using PlasticGui.WorkspaceWindow.MergeRequest;
using PlasticGui.WorkspaceWindow.QueryViews;
using PlasticGui.WorkspaceWindow.QueryViews.Branches;
using PlasticGui.WorkspaceWindow.QueryViews.MergeRequests;
using PlasticGui.WorkspaceWindow.Update;
using Unity.PlasticSCM.Editor.AssetsOverlays.Cache;
using Unity.PlasticSCM.Editor.AssetUtils;
using Unity.PlasticSCM.Editor.AssetUtils.Processor;
using Unity.PlasticSCM.Editor.Inspector.Properties;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Progress;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.UI.UIElements.DataGrid;
using Unity.PlasticSCM.Editor.UI.UIElements.Table;
using Unity.PlasticSCM.Editor.Views.Branches.Dialogs;
using Unity.PlasticSCM.Editor.Views.Merge;

namespace Unity.PlasticSCM.Editor.Views.MergeRequests
{
    internal class MergeRequestsTab :
        IRefreshableView,
        IGetQueryText,
        IGetFilter,
        ICodeReviewMenuOperations,
        ILaunchCodeReviewWindow,
        FillMergeRequestsView.IMergeRequestsList,
        FillMergeRequestsView.IShowContentView
    {
        internal interface IPresetSelector
        {
            void SelectPreset(MergeRequestsSidebarPreset preset);
        }

        internal PlasticTable<object> Table { get { return mMergeRequestsTable; } }
        internal string EmptyStateMessage { get { return mEmptyStatePanel.Text; } }
        internal IProgressControls ProgressControls { get { return mProgressControls; } }
        internal ToolbarButton RefreshButton { get { return mRefreshButton; } }
        internal ToolbarButton NewMergeRequestButton { get { return mNewMergeRequestButton; } }
        internal ToolbarMenu PresetMenu { get { return mPresetMenu.Menu; } }
        internal MergeRequestsSidebarPreset Preset { get { return mPresetMenu.SelectedValue; } }
        internal ToolbarSearchField SearchField { get { return mSearchField; } }

        internal VisualElement Root { get { return mRoot; } }

        internal bool IsVisible { get; set; }

        internal MergeRequestsTab(
            WorkspaceInfo wkInfo,
            WorkspaceWindow workspaceWindow,
            IViewSwitcher viewSwitcher,
            IMergeViewLauncher mergeViewLauncher,
            IUpdateReport updateReport,
            IPendingChangesUpdater pendingChangesUpdater,
            IncomingChangesUpdater developerIncomingChangesUpdater,
            IShelvedChangesUpdater shelvedChangesUpdater,
            IAssetStatusCache assetStatusCache,
            ISaveAssets saveAssets,
            WorkspaceOperationsMonitor workspaceOperationsMonitor,
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor,
            IGetUVCSWindow parentWindow,
            IPresetSelector presetSelector,
            MergeRequestsSidebarPresetOperations.IUpdatePresetCounts updatePresetCounts,
            MergeRequestsSidebarPreset? initialPreset)
        {
            mWkInfo = wkInfo;
            mAssetStatusCache = assetStatusCache;
            mSaveAssets = saveAssets;
            mWorkspaceOperationsMonitor = workspaceOperationsMonitor;
            mWorkspaceWindow = workspaceWindow;
            mShowDownloadPlasticExeWindow = showDownloadPlasticExeWindow;
            mProcessExecutor = processExecutor;
            mParentWindow = parentWindow;
            mPresetSelector = presetSelector;
            mUpdatePresetCounts = updatePresetCounts;

            mProgressControls = new ProgressControlsForViews();

            mCodeReviewsOperations = new CodeReviewsOperations(
                wkInfo,
                workspaceWindow,
                mergeViewLauncher,
                mProgressControls,
                updateReport,
                new ApplyShelveReport(mParentWindow),
                new ContinueWithPendingChangesQuestionerBuilder(viewSwitcher, mParentWindow),
                new ShelvePendingChangesQuestionerBuilder(mParentWindow),
                new ApplyShelveWithConflictsQuestionerBuilder(),
                pendingChangesUpdater,
                developerIncomingChangesUpdater,
                shelvedChangesUpdater,
                new EnableSwitchAndShelveFeature(
                    PlasticGui.Plastic.API.GetRepositorySpec(mWkInfo),
                    mParentWindow));

            mMenu = new MergeRequestsViewMenu(this);

            mDelayedFilterAction = new DelayedActionBySecondsRunner(
                DelayedSearchChanged, UnityConstants.SEARCH_DELAYED_INPUT_ACTION_INTERVAL);
            mDelayedSelectionRunner = new DelayedActionBySecondsRunner(
                OnDelayedSelectionChanged, UnityConstants.SELECTION_DELAYED_INPUT_ACTION_INTERVAL);

            mFillMergeRequestsView = new FillMergeRequestsView(
                this,
                this,
                this);

            BuildComponents(mFillMergeRequestsView);

            if (initialPreset.HasValue)
                mPresetMenu.SetSelectedValue(initialPreset.Value);

            mFillMergeRequestsView.Preset = mPresetMenu.SelectedValue;

            Refresh();
        }

        internal void SetWorkingObjectInfo(BranchInfo branchInfo)
        {
            mFillMergeRequestsView.UpdateWorkingBranch(branchInfo);
        }

        internal void SwitchToPreset(MergeRequestsSidebarPreset preset)
        {
            if (preset == mPresetMenu.SelectedValue)
                return;

            mPresetMenu.SetSelectedValue(preset);

            ApplyPreset(preset);
        }

        internal void SetLaunchToolForTesting(
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor)
        {
            mShowDownloadPlasticExeWindow = showDownloadPlasticExeWindow;
            mProcessExecutor = processExecutor;
        }

        internal void SetSaveAssetsForTesting(ISaveAssets saveAssets)
        {
            mSaveAssets = saveAssets;
        }

        internal void OnEnable()
        {
            mMergeRequestsTable.OnEnable();

            RegisterEvents();
        }

        internal void OnDisable()
        {
            mMergeRequestsTable.OnDisable();

            UnRegisterEvents();
        }

        internal void Update()
        {
            mProgressControls.UpdateProgress(mParentWindow.Get());

            UpdateProgressOverlay();
        }

        void IRefreshableView.Refresh()
        {
            Refresh();
        }

        string IGetQueryText.Get()
        {
            return QueryConstants.CodeReviewsBeginningQuery;
        }

        Filter IGetFilter.Get()
        {
            return new Filter(mSearchField.value);
        }

        void IGetFilter.Clear()
        {
            // Not used by the Plugin, needed for the Reset filters button
        }

        int ICodeReviewMenuOperations.GetSelectedCount()
        {
            return MergeRequestsSelection.GetSelectedMergeRequestsCount(mMergeRequestsTable);
        }

        ReviewInfo ICodeReviewMenuOperations.GetSelectedReview()
        {
            return MergeRequestsSelection.GetSelectedMergeRequest(mMergeRequestsTable);
        }

        void ICodeReviewMenuOperations.Open()
        {
            OpenSelectedMergeRequest();
        }

        void ICodeReviewMenuOperations.Delete()
        {
            mCodeReviewsOperations.Delete(
                MergeRequestsSelection.GetSelectedRepository(
                    mMergeRequestsTable, mFillMergeRequestsView),
                MergeRequestsSelection.GetSelectedMergeRequest(mMergeRequestsTable));
        }

        void ICodeReviewMenuOperations.SwitchToBranch()
        {
            bool isCancelled;
            mSaveAssets.UnderWorkspaceWithConfirmation(
                mWkInfo.ClientPath, mWorkspaceOperationsMonitor,
                canContinueWithDirtyScenes: false,
                out isCancelled);

            if (isCancelled)
                return;

            mCodeReviewsOperations.SwitchToBranch(
                MergeRequestsSelection.GetSelectedRepository(
                    mMergeRequestsTable, mFillMergeRequestsView),
                MergeRequestsSelection.GetSelectedMergeRequest(mMergeRequestsTable),
                RefreshAsset.BeforeLongAssetOperation,
                items => RefreshAsset.AfterLongAssetOperation(
                    mAssetStatusCache,
                    ProjectPackages.ShouldBeResolvedFromUpdateReport(mWkInfo, items)));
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
        }

        void FillMergeRequestsView.IMergeRequestsList.Fill(
            IList<object> reviews,
            List<object> reviewsToSelect,
            Filter filter)
        {
            ((IPlasticTable<object>)mMergeRequestsTable).FillEntriesAndSelectRows(
                reviews, reviewsToSelect, filter.FilterString);
        }

        void FillMergeRequestsView.IShowContentView.ShowContentPanel()
        {
            mEmptyStatePanel.UpdateContent(string.Empty);

            UpdateContentVisibility();

            if (!mbShouldNotifySelectionAfterRefresh)
                return;

            mbShouldNotifySelectionAfterRefresh = false;
            mDelayedSelectionRunner.Run();
        }

        void FillMergeRequestsView.IShowContentView.ShowEmptyStatePanel(bool areFiltersApplied)
        {
            mbShouldNotifySelectionAfterRefresh = false;

            MergeRequestsSidebarPreset preset = mPresetMenu.SelectedValue;
            bool bHasSearchText = !string.IsNullOrEmpty(mSearchField.value);

            if (preset == MergeRequestsSidebarPreset.NeedsMyReview && !bHasSearchText)
            {
                ShowPresetEmptyState(
                    PlasticLocalization.Name.NeedsMyReviewEmptyStateTitle.GetString(),
                    PlasticLocalization.Name.NeedsMyReviewEmptyStateExplanation.GetString(),
                    bShowNewMergeRequestButton: false);
                return;
            }

            if (preset == MergeRequestsSidebarPreset.OpenedByMe && !bHasSearchText)
            {
                ShowPresetEmptyState(
                    PlasticLocalization.Name.NoOpenMergeRequestsEmptyStateTitle.GetString(),
                    PlasticLocalization.Name.NoOpenMergeRequestsEmptyStateExplanation.GetString(),
                    bShowNewMergeRequestButton: true);
                return;
            }

            mEmptyStatePanel.UpdateContent(areFiltersApplied ?
                PlasticLocalization.Name.NoMergeRequestsMatchingFilters.GetString() :
                PlasticLocalization.Name.NoMergeRequestsCreatedYet.GetString());
            mEmptyStatePanel.SetResetFiltersButtonVisibility(areFiltersApplied);
            mEmptyStatePanel.PrimaryActionButton.SetVisible(true);

            UpdateContentVisibility();
        }

        void Refresh()
        {
            if (EditorWindow.focusedWindow == mParentWindow.Get())
                Selection.activeObject = null;

            mbShouldNotifySelectionAfterRefresh = true;

            mFillMergeRequestsView.FillView(
                this,
                mWkInfo,
                null,
                mProgressControls,
                null,
                null,
                null,
                null,
                null);

            MergeRequestsSidebarPresetOperations.RefreshCounts(mWkInfo, mUpdatePresetCounts);
        }

        void ApplyPreset(MergeRequestsSidebarPreset preset)
        {
            mFillMergeRequestsView.Preset = preset;

            if (mFillMergeRequestsView.IsUpdating)
                return;

            if (!mFillMergeRequestsView.HasLoadedData)
            {
                Refresh();
                return;
            }

            mFillMergeRequestsView.ApplyPresetToCachedData(this, null);
        }

        void OpenSelectedMergeRequest()
        {
            LaunchTool.OpenCodeReview(
                mShowDownloadPlasticExeWindow,
                mProcessExecutor,
                MergeRequestsSelection.GetSelectedRepository(
                    mMergeRequestsTable, mFillMergeRequestsView),
                MergeRequestsSelection.GetSelectedMergeRequest(mMergeRequestsTable).Id,
                bShowReviewChangesTab: false,
                isGluonMode: false);
        }

        void RegisterEvents()
        {
            mMergeRequestsTable.ListView.selectionChanged += OnTableSelectionChanged;
            mMergeRequestsTable.ListView.itemsChosen += OnTableItemsChosen;
            mMergeRequestsTable.RegisterCallback<KeyDownEvent>(OnTableKeyDown);
            mMergeRequestsTable.RegisterCallback<ContextClickEvent>(OnTableContextClick);
            mMergeRequestsTable.RegisterCallback<ContextualMenuPopulateEvent>(
                OnTablePopulateContextMenu);
            mMergeRequestsTable.RegisterCallback<FocusInEvent>(OnTableFocusIn);

            mSearchField.RegisterValueChangedCallback(SearchField_OnValueChanged);
            mSearchField.RegisterCallback<KeyDownEvent>(
                SearchField_OnKeyDown, TrickleDown.TrickleDown);
            mRoot.RegisterCallback<KeyDownEvent>(Content_OnKeyDown);
        }

        void UnRegisterEvents()
        {
            mMergeRequestsTable.ListView.selectionChanged -= OnTableSelectionChanged;
            mMergeRequestsTable.ListView.itemsChosen -= OnTableItemsChosen;
            mMergeRequestsTable.UnregisterCallback<KeyDownEvent>(OnTableKeyDown);
            mMergeRequestsTable.UnregisterCallback<ContextClickEvent>(OnTableContextClick);
            mMergeRequestsTable.UnregisterCallback<ContextualMenuPopulateEvent>(
                OnTablePopulateContextMenu);
            mMergeRequestsTable.UnregisterCallback<FocusInEvent>(OnTableFocusIn);

            mSearchField.UnregisterValueChangedCallback(SearchField_OnValueChanged);
            mSearchField.UnregisterCallback<KeyDownEvent>(
                SearchField_OnKeyDown, TrickleDown.TrickleDown);
            mRoot.UnregisterCallback<KeyDownEvent>(Content_OnKeyDown);
        }

        void OnTableSelectionChanged(IEnumerable<object> selectedItems)
        {
            mDelayedSelectionRunner.Run();
        }

        void OnTableItemsChosen(IEnumerable<object> chosenItems)
        {
            if (mMergeRequestsTable.GetSelectedRowsCount() != 1)
                return;

            OpenSelectedMergeRequest();
        }

        void OnTableKeyDown(KeyDownEvent evt)
        {
            ProcessDataGridEvent.KeyDown(mMenu.ProcessKeyActionIfNeeded, evt);
        }

        void OnTableContextClick(ContextClickEvent evt)
        {
            ProcessDataGridEvent.ContextRequested(mMergeRequestsTable, evt);
        }

        void OnTablePopulateContextMenu(ContextualMenuPopulateEvent evt)
        {
            ProcessDataGridEvent.PopulateContextMenu(mMenu, evt);
        }

        void CreateMergeRequest()
        {
            RepositorySpec repSpec = PlasticGui.Plastic.API.GetRepositorySpec(mWkInfo);
            BranchInfo sourceBranch = mFillMergeRequestsView.GetWorkingBranch();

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
                data => PlasticGui.WorkspaceWindow.MergeRequest.CreateMergeRequest.Run(
                    mWkInfo,
                    repSpec,
                    data,
                    mWorkspaceWindow,
                    mProgressControls,
                    this));
        }

        void ShowPresetEmptyState(
            string title, string explanation, bool bShowNewMergeRequestButton)
        {
            mEmptyStatePanel.UpdateContentWithExplanation(title, explanation);
            mEmptyStatePanel.SetResetFiltersButtonVisibility(false);
            mEmptyStatePanel.PrimaryActionButton.SetVisible(bShowNewMergeRequestButton);

            UpdateContentVisibility();
        }

        void ResetFiltersClick()
        {
            mSearchField.value = string.Empty;
        }

        void PresetMenu_OnPresetSelected(MergeRequestsSidebarPreset preset)
        {
            mPresetSelector.SelectPreset(preset);

            ApplyPreset(preset);
        }

        void OnTableFocusIn(FocusInEvent evt)
        {
            VisualElement previousFocusedElement = evt.relatedTarget as VisualElement;

            if (previousFocusedElement != null &&
                mMergeRequestsTable.Contains(previousFocusedElement))
                return;

            mMergeRequestsTable.schedule.Execute(OnDelayedSelectionChanged);
        }

        void SearchField_OnValueChanged(ChangeEvent<string> evt)
        {
            mDelayedFilterAction.Run();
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
            mMergeRequestsTable.FocusTable();

            if (mMergeRequestsTable.GetSelectedRowsCount() > 0)
                return;

            mMergeRequestsTable.SelectFirstRow();
        }

        void DelayedSearchChanged()
        {
            ((IFilterableTable)mMergeRequestsTable).ApplyFilter(new Filter(mSearchField.value));
        }

        void UpdateContentVisibility()
        {
            mEmptyStatePanel.SetVisible(!mEmptyStatePanel.IsEmpty());
        }

        void OnDelayedSelectionChanged()
        {
            if (!IsVisible)
                return;

            if (EditorWindow.focusedWindow != mParentWindow.Get())
                return;

            if (mMergeRequestsTable.GetSelectedRowsCount() != 1)
                return;

            object row = mMergeRequestsTable.GetSelectedRow();

            SelectedRepObjectInfoData.SetActiveObject(
                MergeRequestsTableDefinition.GetReviewInfo(row),
                MergeRequestsTableDefinition.GetRepositorySpec(row, mFillMergeRequestsView));
        }

        void UpdateProgressOverlay()
        {
            bool bIsOperationRunning = mProgressControls.IsOperationRunning();

            mMergeRequestsTable.SetEnabled(!bIsOperationRunning);
            mPresetMenu.Menu.SetEnabled(!bIsOperationRunning);

            mProgressOverlay.Update(bIsOperationRunning, mProgressControls.ProgressData);
        }

        void BuildComponents(FillMergeRequestsView fillMergeRequestsView)
        {
            mMergeRequestsTable = new PlasticTable<object>(
                MergeRequestsTableDefinition.BuildColumns(),
                MergeRequestsTableDefinition.BuildCellRenderFunction(
                    fillMergeRequestsView, () => mMergeRequestsTable.RefreshRows()),
                MergeRequestsTableDefinition.GetRowKey,
                MergeRequestsTableDefinition.BuildColumnComparers(fillMergeRequestsView),
                MergeRequestsTableDefinition.BuildFilterFunction(fillMergeRequestsView),
                selectionType: SelectionType.Multiple,
                defaultSortColumnName: MergeRequestsTableDefinition.LAST_ACTIVITY_COLUMN_NAME,
                bDefaultAscendingSort: false,
                serializationName: UnityConstants.MERGE_REQUESTS_TABLE_NAME,
                legacySettingsName: null,
                defaultSelectionFunc: row => true,
                afterItemsChangedAction: fillMergeRequestsView.ShowContentOrEmptyState);

            mEmptyStatePanel = new EmptyStateMessagePanel(ResetFiltersClick);
            mEmptyStatePanel.SetPrimaryAction(
                PlasticLocalization.Name.NewMergeRequestButton.GetString(),
                CreateMergeRequest);
            mEmptyStatePanel.SetVisible(false);

            mProgressOverlay = new ViewProgressOverlay();

            VisualElement tableArea = new VisualElement();
            tableArea.style.flexGrow = 1;
            tableArea.Add(mMergeRequestsTable);
            tableArea.Add(mEmptyStatePanel);

            VisualElement content = EntriesPacker.CreateVPanel(
                tableArea,
                mProgressOverlay.Element);
            content.style.flexGrow = 1;

            mRoot = EntriesPacker.CreateVPanel(
                BuildToolbar(),
                content);
            mRoot.style.flexGrow = 1;

            RegisterEvents();
        }

        VisualElement BuildToolbar()
        {
            UnityEditor.UIElements.Toolbar toolbar = ControlBuilder.Toolbar.Create();

            mRefreshButton = ControlBuilder.Toolbar.CreateImageButtonLeft(
                Images.GetRefreshIcon(),
                PlasticLocalization.Name.RefreshButton.GetString(),
                () => ((IRefreshableView)this).Refresh());

            mNewMergeRequestButton = ControlBuilder.Toolbar.CreateImageButton(
                Images.GetAddIcon(),
                PlasticLocalization.Name.NewMergeRequestButton.GetString(),
                CreateMergeRequest);

            mPresetMenu = ControlBuilder.Toolbar.CreateEnumFilterMenu(
                UnityConstants.MERGE_REQUESTS_PRESET_FILTER_SETTING_NAME,
                MergeRequestsSidebarPreset.None,
                PresetMenu_OnPresetSelected,
                GetPresetText);
            mPresetMenu.Menu.style.width =
                UnityConstants.TOOLBAR_MERGE_REQUESTS_PRESET_COMBO_WIDTH;

            ToolbarSpacer spacer = new ToolbarSpacer();
            spacer.style.flexGrow = 1;

            mSearchField = ControlBuilder.Toolbar.CreateSearchField();
            mSearchField.style.width = UnityConstants.TOOLBAR_SEARCH_FIELD_WIDTH;

            toolbar.Add(mRefreshButton);
            toolbar.Add(mNewMergeRequestButton);
            toolbar.Add(mPresetMenu.Menu);
            toolbar.Add(spacer);
            toolbar.Add(mSearchField);

            return toolbar;
        }

        static string GetPresetText(MergeRequestsSidebarPreset preset)
        {
            switch (preset)
            {
                case MergeRequestsSidebarPreset.NeedsMyReview:
                    return PlasticLocalization.Name
                        .MainSidebarMergeRequestsNeedsMyReviewItem.GetString();

                case MergeRequestsSidebarPreset.OpenedByMe:
                    return PlasticLocalization.Name
                        .MainSidebarMergeRequestsOpenedByMeItem.GetString();

                default:
                    return PlasticLocalization.Name.AllMergeRequestsPresetItem.GetString();
            }
        }

        bool mbShouldNotifySelectionAfterRefresh;
        PlasticTable<object> mMergeRequestsTable;
        EmptyStateMessagePanel mEmptyStatePanel;
        ViewProgressOverlay mProgressOverlay;
        VisualElement mRoot;
        ToolbarButton mRefreshButton;
        ToolbarButton mNewMergeRequestButton;
        ToolbarSearchField mSearchField;
        EnumFilterMenu<MergeRequestsSidebarPreset> mPresetMenu;

        LaunchTool.IShowDownloadPlasticExeWindow mShowDownloadPlasticExeWindow;
        LaunchTool.IProcessExecutor mProcessExecutor;
        ISaveAssets mSaveAssets;

        readonly DelayedActionBySecondsRunner mDelayedFilterAction;
        readonly FillMergeRequestsView mFillMergeRequestsView;
        readonly CodeReviewsOperations mCodeReviewsOperations;
        readonly MergeRequestsViewMenu mMenu;
        readonly DelayedActionBySecondsRunner mDelayedSelectionRunner;
        readonly ProgressControlsForViews mProgressControls;
        readonly WorkspaceOperationsMonitor mWorkspaceOperationsMonitor;
        readonly IAssetStatusCache mAssetStatusCache;
        readonly IGetUVCSWindow mParentWindow;
        readonly IPresetSelector mPresetSelector;
        readonly MergeRequestsSidebarPresetOperations.IUpdatePresetCounts mUpdatePresetCounts;
        readonly WorkspaceWindow mWorkspaceWindow;
        readonly WorkspaceInfo mWkInfo;
    }
}
