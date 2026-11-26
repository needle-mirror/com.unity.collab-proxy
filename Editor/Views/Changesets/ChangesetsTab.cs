using System.Collections.Generic;

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

using Codice.Client.Common.EventTracking;
using Codice.Client.Common;
using Codice.CM.Common;
using Codice.CM.Common.Mount;
using PlasticGui;
using PlasticGui.WorkspaceWindow;
using PlasticGui.WorkspaceWindow.Update;
using PlasticGui.WorkspaceWindow.MergeRequest;
using PlasticGui.WorkspaceWindow.QueryViews;
using PlasticGui.WorkspaceWindow.QueryViews.Changesets;
using GluonGui;
using Unity.PlasticSCM.Editor.AssetUtils;
using Unity.PlasticSCM.Editor.AssetUtils.Processor;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.AssetsOverlays.Cache;
using Unity.PlasticSCM.Editor.Inspector.Properties;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Progress;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.UI.UIElements.DataGrid;
using Unity.PlasticSCM.Editor.UI.UIElements.Table;
using Unity.PlasticSCM.Editor.Views.Changesets.Dialogs;
using Unity.PlasticSCM.Editor.Views.Merge;
using Unity.PlasticSCM.Editor.Views.QueryViews;

using GluonIncomingChangesUpdater = PlasticGui.Gluon.WorkspaceWindow.IncomingChangesUpdater;
using IGluonUpdateReport = PlasticGui.Gluon.IUpdateReport;

namespace Unity.PlasticSCM.Editor.Views.Changesets
{
    internal partial class ChangesetsTab :
        IRefreshableView,
        IChangesetMenuOperations,
        IShowInBranchExplorerMenuOperations,
        ChangesetsViewMenu.IMenuOperations,
        ILaunchCodeReviewWindow,
        IGetQueryText,
        IGetFilterText,
        FillChangesetsView.IShowContentView,
        FillChangesetsView.IShowHiddenChangesetsButton
    {
        internal GenericMenu Menu { get { return mMenu.Menu; } }
        internal PlasticTable<object> Table { get { return mChangesetsTable; } }
        internal IChangesetMenuOperations Operations { get { return this; } }
        internal string EmptyStateMessage { get { return mEmptyStatePanel.Text; } }
        internal IProgressControls ProgressControls { get { return mProgressControls; } }
        internal ToolbarButton RefreshButton { get { return mRefreshButton; } }
        internal ToolbarMenu DateFilterMenu { get { return mDateFilterMenu.Menu; } }
        internal ToolbarToggle ShowHiddenChangesetsToggle
        {
            get { return mShowHiddenChangesetsToggle; }
        }
        internal ToolbarSearchField SearchField { get { return mFilterEntry.SearchField; } }

        internal IGetRepositorySpec RepositorySpecGetterForTesting
        {
            get { return mFillChangesetsView; }
        }

        internal VisualElement Root { get { return mRoot; } }

        internal bool IsVisible { get; set; }

        internal interface IRevertToChangesetListener
        {
            void OnSuccessOperation();
        }

        internal ChangesetsTab(
            WorkspaceInfo wkInfo,
            ChangesetInfo changesetToSelect,
            ViewHost viewHost,
            WorkspaceWindow workspaceWindow,
            IViewSwitcher viewSwitcher,
            IMergeViewLauncher mergeViewLauncher,
            IUpdateReport updateReport,
            IGluonUpdateReport gluonUpdateReport,
            IShelvedChangesUpdater shelvedChangesUpdater,
            IRevertToChangesetListener revertToChangesetListener,
            IAssetStatusCache assetStatusCache,
            ISaveAssets saveAssets,
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor,
            WorkspaceOperationsMonitor workspaceOperationsMonitor,
            IPendingChangesUpdater pendingChangesUpdater,
            IncomingChangesUpdater developerIncomingChangesUpdater,
            GluonIncomingChangesUpdater gluonIncomingChangesUpdater,
            IGetUVCSWindow parentWindow,
            bool isGluonMode,
            bool showHiddenChangesets)
        {
            mWkInfo = wkInfo;
            mRepSpec = PlasticGui.Plastic.API.GetRepositorySpec(mWkInfo);
            mViewHost = viewHost;
            mWorkspaceWindow = workspaceWindow;
            mViewSwitcher = viewSwitcher;
            mGluonUpdateReport = gluonUpdateReport;
            mShelvedChangesUpdater = shelvedChangesUpdater;
            mRevertToChangesetListener = revertToChangesetListener;
            mAssetStatusCache = assetStatusCache;
            mSaveAssets = saveAssets;
            mShowDownloadPlasticExeWindow = showDownloadPlasticExeWindow;
            mProcessExecutor = processExecutor;
            mWorkspaceOperationsMonitor = workspaceOperationsMonitor;
            mPendingChangesUpdater = pendingChangesUpdater;
            mGluonIncomingChangesUpdater = gluonIncomingChangesUpdater;
            mParentWindow = parentWindow;
            mIsGluonMode = isGluonMode;
            mShowHiddenChangesets = showHiddenChangesets;

            mProgressControls = new ProgressControlsForViews();
            mShelvePendingChangesQuestionerBuilder =
                new ShelvePendingChangesQuestionerBuilder(mParentWindow);
            mEnableSwitchAndShelveFeatureDialog = new EnableSwitchAndShelveFeature(
                mRepSpec,
                mParentWindow);

            mDelayedSelectionRunner = new DelayedActionBySecondsRunner(
                OnDelayedSelectionChanged, UnityConstants.SELECTION_DELAYED_INPUT_ACTION_INTERVAL);

            mFillChangesetsView = new FillChangesetsView(
                wkInfo,
                null,
                null,
                this,
                this,
                this,
                this);

            IShowInBranchExplorerMenuOperations showInBranchExplorerMenuOperations =
                mIsGluonMode ? null : this;

            mMenu = new ChangesetsViewMenu(
                this,
                this,
                mFillChangesetsView,
                showInBranchExplorerMenuOperations,
                mIsGluonMode);

            BuildComponents(mFillChangesetsView);

            mChangesetOperations = new ChangesetOperations(
                wkInfo,
                workspaceWindow,
                viewSwitcher,
                mergeViewLauncher,
                mProgressControls,
                updateReport,
                new ApplyShelveReport(mParentWindow),
                new ContinueWithPendingChangesQuestionerBuilder(viewSwitcher, mParentWindow),
                mShelvePendingChangesQuestionerBuilder,
                new ApplyShelveWithConflictsQuestionerBuilder(),
                pendingChangesUpdater,
                developerIncomingChangesUpdater,
                shelvedChangesUpdater,
                null,
                null,
                mEnableSwitchAndShelveFeatureDialog);

            RefreshAndSelect(changesetToSelect);
        }

        internal void OnEnable()
        {
            mChangesetsTable.OnEnable();

            RegisterEvents();
        }

        internal void OnDisable()
        {
            mChangesetsTable.OnDisable();

            UnRegisterEvents();
        }

        internal void Update()
        {
            mProgressControls.UpdateProgress(mParentWindow.Get());

            UpdateProgressOverlay();
        }

        internal SerializableChangesetsTabState GetSerializableState()
        {
            return new SerializableChangesetsTabState(mShowHiddenChangesets);
        }

        internal void SetWorkingObjectInfo(ChangesetInfo changesetInfo)
        {
            mFillChangesetsView.UpdateWorkingObject(changesetInfo);
            mChangesetsTable.RefreshRows();
        }

        internal void SetRevertToChangesetOperationInterfacesForTesting(
            RevertToChangesetOperation.IGetStatusForWorkspace getStatusForWorkspace,
            RevertToChangesetOperation.IUndoCheckoutOperation undoCheckoutOperation,
            RevertToChangesetOperation.IRevertToChangesetMergeController revertToChangesetMergeController)
        {
            mGetStatusForWorkspace = getStatusForWorkspace;
            mUndoCheckoutOperation = undoCheckoutOperation;
            mRevertToChangesetMergeController = revertToChangesetMergeController;
        }

        internal void SetLaunchToolForTesting(
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor)
        {
            mShowDownloadPlasticExeWindow = showDownloadPlasticExeWindow;
            mProcessExecutor = processExecutor;
        }

        internal void RefreshAndSelect(RepObjectInfo repObj)
        {
            List<object> changesetsToSelect = repObj == null ?
                null : new List<object> { repObj };

            if (EditorWindow.focusedWindow == mParentWindow.Get())
                Selection.activeObject = null;

            mbShouldNotifySelectionAfterRefresh = true;

            mFillChangesetsView.FillView(
                mChangesetsTable,
                mProgressControls,
                null,
                null,
                null,
                changesetsToSelect,
                mShowHiddenChangesets);
        }

        void IRefreshableView.Refresh()
        {
            RefreshAndSelect(null);
        }

        bool FillChangesetsView.IShowHiddenChangesetsButton.IsChecked
        {
            get { return mShowHiddenChangesets; }
            set { SetShowHiddenChangesets(value); }
        }

        int IChangesetMenuOperations.GetSelectedChangesetsCount()
        {
            return mChangesetsTable.GetSelectedRowsCount();
        }

        void IChangesetMenuOperations.DiffChangeset()
        {
            LaunchDiffOperations.DiffChangeset(
                mShowDownloadPlasticExeWindow,
                mProcessExecutor,
                QueryViewTableSelection.GetSelectedRepository(
                    mChangesetsTable, mFillChangesetsView),
                QueryViewTableSelection.GetSelectedInfo<ChangesetExtendedInfo>(mChangesetsTable),
                mIsGluonMode);
        }

        void IChangesetMenuOperations.DiffSelectedChangesets()
        {
            List<ChangesetExtendedInfo> selectedChangesets =
                QueryViewTableSelection.GetSelectedInfos<ChangesetExtendedInfo>(mChangesetsTable);

            if (selectedChangesets.Count < 2)
                return;

            LaunchDiffOperations.DiffSelectedChangesets(
                mShowDownloadPlasticExeWindow,
                mProcessExecutor,
                QueryViewTableSelection.GetSelectedRepository(
                    mChangesetsTable, mFillChangesetsView),
                selectedChangesets[0],
                selectedChangesets[1],
                mIsGluonMode);
        }

        void IChangesetMenuOperations.SwitchToChangeset()
        {
            SwitchToChangesetForMode();
        }

        void IChangesetMenuOperations.DiffWithAnotherChangeset() { }

        void IChangesetMenuOperations.CreateBranch()
        {
            CreateBranchForMode();
        }

        void IChangesetMenuOperations.LabelChangeset()
        {
            ChangesetLabelData changesetLabelData = LabelChangesetDialog.Label(
                mParentWindow.Get(),
                QueryViewTableSelection.GetSelectedRepository(
                    mChangesetsTable, mFillChangesetsView),
                QueryViewTableSelection.GetSelectedInfo<ChangesetExtendedInfo>(mChangesetsTable));

            mChangesetOperations.LabelChangeset(changesetLabelData);
        }

        void IChangesetMenuOperations.MergeChangeset()
        {
            mChangesetOperations.MergeChangeset(
                QueryViewTableSelection.GetSelectedRepository(
                    mChangesetsTable, mFillChangesetsView),
                QueryViewTableSelection.GetSelectedInfo<ChangesetExtendedInfo>(mChangesetsTable));
        }

        void IChangesetMenuOperations.CherryPickChangeset() { }

        void IChangesetMenuOperations.SubtractiveChangeset() { }

        void IChangesetMenuOperations.SubtractiveChangesetInterval() { }

        void IChangesetMenuOperations.CherryPickChangesetInterval() { }

        void IChangesetMenuOperations.MergeToChangeset() { }

        void IChangesetMenuOperations.MoveChangeset() { }

        void IChangesetMenuOperations.DeleteChangeset() { }

        void IChangesetMenuOperations.BrowseRepositoryOnChangeset() { }

        void IChangesetMenuOperations.CreateCodeReview()
        {
            RepositorySpec repSpec = QueryViewTableSelection.GetSelectedRepository(
                mChangesetsTable, mFillChangesetsView);
            ChangesetInfo changesetInfo =
                QueryViewTableSelection.GetSelectedInfo<ChangesetExtendedInfo>(mChangesetsTable);

            NewCodeReviewBehavior choice = SelectNewCodeReviewBehavior.For(repSpec.Server);

            switch (choice)
            {
                case NewCodeReviewBehavior.CreateAndOpenInDesktop:
                    mChangesetOperations.CreateCodeReview(repSpec, changesetInfo, this);
                    break;
                case NewCodeReviewBehavior.RequestFromUnityCloud:
                    OpenRequestReviewPage.ForChangeset(repSpec, changesetInfo.ChangesetId);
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

        void IChangesetMenuOperations.RevertToChangeset()
        {
            if (((IChangesetMenuOperations)this).GetSelectedChangesetsCount() != 1)
                return;

            ChangesetInfo targetChangesetInfo =
                ((ChangesetsViewMenu.IMenuOperations)this).GetSelectedChangeset();

            RevertToChangesetOperation.RevertTo(
                mWkInfo,
                mViewSwitcher,
                mWorkspaceWindow,
                mProgressControls,
                mGetStatusForWorkspace,
                mUndoCheckoutOperation,
                mRevertToChangesetMergeController,
                GuiMessage.Get(),
                targetChangesetInfo,
                mPendingChangesUpdater,
                RefreshAsset.BeforeLongAssetOperation,
                () => RefreshAsset.AfterLongAssetOperation(mAssetStatusCache),
                mRevertToChangesetListener.OnSuccessOperation);
        }

        void ChangesetsViewMenu.IMenuOperations.DiffBranch()
        {
            LaunchDiffOperations.DiffBranch(
                mShowDownloadPlasticExeWindow,
                mProcessExecutor,
                QueryViewTableSelection.GetSelectedRepository(
                    mChangesetsTable, mFillChangesetsView),
                QueryViewTableSelection.GetSelectedInfo<ChangesetExtendedInfo>(mChangesetsTable),
                mIsGluonMode);
        }

        ChangesetInfo ChangesetsViewMenu.IMenuOperations.GetSelectedChangeset()
        {
            return QueryViewTableSelection.GetSelectedInfo<ChangesetExtendedInfo>(
                mChangesetsTable);
        }

        bool IShowInBranchExplorerMenuOperations.CanShowInBranchExplorer()
        {
            return ShowInBranchExplorerMenuUpdater.CanShowInBranchExplorer(
                mChangesetsTable.GetSelectedRowsCount(),
                QueryViewTableSelection.GetSelectedRepository(
                    mChangesetsTable, mFillChangesetsView),
                mRepSpec);
        }

        void IShowInBranchExplorerMenuOperations.ShowInBranchExplorer()
        {
            ChangesetInfo changesetToShow =
                QueryViewTableSelection.GetSelectedInfo<ChangesetExtendedInfo>(mChangesetsTable);

            if (changesetToShow == null)
                return;

            ShowWindow.BranchExplorer().ShowObject(changesetToShow);
        }

        string IGetQueryText.Get()
        {
            return QueryConstants.BuildChangesetsQuery(
                new DateFilter(mDateFilterMenu.SelectedValue).GetLayoutFilter(),
                mShowHiddenChangesets);
        }

        string IGetFilterText.Get()
        {
            return mFilterEntry.GetText();
        }

        void IGetFilterText.Clear()
        {
            // Not used by the Plugin, needed for the Reset filters button
        }

        void FillChangesetsView.IShowContentView.ShowContentPanel()
        {
            mEmptyStatePanel.UpdateContent(string.Empty);

            UpdateContentVisibility();

            if (!mbShouldNotifySelectionAfterRefresh)
                return;

            mbShouldNotifySelectionAfterRefresh = false;
            mDelayedSelectionRunner.Run();
        }

        void FillChangesetsView.IShowContentView.ShowEmptyStatePanel(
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

            List<RepObjectInfo> selectedChangesets =
                QueryViewTableSelection.GetSelectedInfos<RepObjectInfo>(mChangesetsTable);

            if (selectedChangesets.Count != 1)
                return;

            RepositorySpec repSpec = QueryViewTableSelection.GetSelectedRepository(
                mChangesetsTable, mFillChangesetsView);

            MountPointWithPath mountPoint =
                MountPointWithPath.BuildWorkspaceRootMountPoint(repSpec);

            SelectedRepObjectInfoData.SetActiveObject(selectedChangesets[0], repSpec, mountPoint);
        }

        void RegisterEvents()
        {
            mChangesetsTable.ListView.selectionChanged += OnTableSelectionChanged;
            mChangesetsTable.ListView.itemsChosen += OnTableItemsChosen;
            mChangesetsTable.RegisterCallback<KeyDownEvent>(OnTableKeyDown);
            mChangesetsTable.RegisterCallback<ContextClickEvent>(OnTableContextClick);
            mChangesetsTable.RegisterCallback<ContextualMenuPopulateEvent>(
                OnTablePopulateContextMenu);
            mChangesetsTable.RegisterCallback<FocusInEvent>(OnTableFocusIn);
            mShowHiddenChangesetsToggle.RegisterValueChangedCallback(
                OnShowHiddenChangesetsToggleValueChanged);

            mFilterEntry.RegisterEvents();
        }

        void UnRegisterEvents()
        {
            mChangesetsTable.ListView.selectionChanged -= OnTableSelectionChanged;
            mChangesetsTable.ListView.itemsChosen -= OnTableItemsChosen;
            mChangesetsTable.UnregisterCallback<KeyDownEvent>(OnTableKeyDown);
            mChangesetsTable.UnregisterCallback<ContextClickEvent>(OnTableContextClick);
            mChangesetsTable.UnregisterCallback<ContextualMenuPopulateEvent>(
                OnTablePopulateContextMenu);
            mChangesetsTable.UnregisterCallback<FocusInEvent>(OnTableFocusIn);
            mShowHiddenChangesetsToggle.UnregisterValueChangedCallback(
                OnShowHiddenChangesetsToggleValueChanged);

            mFilterEntry.UnRegisterEvents();
        }

        void OnTableSelectionChanged(IEnumerable<object> selectedItems)
        {
            mDelayedSelectionRunner.Run();
        }

        void BuildComponents(FillChangesetsView fillChangesetsView)
        {
            mChangesetsTable = new PlasticTable<object>(
                QueryViewTableDefinition.BuildColumns(ViewType.ChangesetsView),
                QueryViewTableDefinition.BuildCellRenderFunction(
                    ViewType.ChangesetsView,
                    fillChangesetsView,
                    () => mChangesetsTable.RefreshRows(),
                    getObjectInfoToHighlightFunc: ((IGetWorkingObject)fillChangesetsView).Get),
                QueryViewTableDefinition.GetRowKey,
                QueryViewTableDefinition.BuildColumnComparers(
                    ViewType.ChangesetsView, fillChangesetsView),
                QueryViewTableDefinition.BuildFilterFunction(
                    ViewType.ChangesetsView, fillChangesetsView),
                selectionType: SelectionType.Multiple,
                defaultSortColumnName: QueryViewTableDefinition.CREATION_DATE_COLUMN_NAME,
                bDefaultAscendingSort: false,
                serializationName: UnityConstants.CHANGESETS_TABLE_NAME,
                legacySettingsName: UnityConstants.CHANGESETS_LEGACY_TABLE_SETTINGS_NAME,
                legacySettingsColumnNamesByIndex:
                    QueryViewTableDefinition.BuildLegacyColumnNamesByIndex(
                        ViewType.ChangesetsView),
                defaultSelectionFunc: row => true,
                afterItemsChangedAction: fillChangesetsView.ShowContentOrEmptyState);

            mEmptyStatePanel = new EmptyStateMessagePanel();
            mEmptyStatePanel.SetVisible(false);

            mProgressOverlay = new ViewProgressOverlay();

            VisualElement tableArea = new VisualElement();
            tableArea.style.flexGrow = 1;
            tableArea.Add(mChangesetsTable);
            tableArea.Add(mEmptyStatePanel);

            VisualElement content = EntriesPacker.CreateVPanel(
                tableArea,
                mProgressOverlay.Element);
            content.style.flexGrow = 1;

            mRoot = EntriesPacker.CreateVPanel();
            mRoot.style.flexGrow = 1;

            mFilterEntry = new FilterEntry<object>(mChangesetsTable, mRoot);

            mRoot.Add(BuildToolbar());
            mRoot.Add(content);

            SetShowHiddenChangesets(mShowHiddenChangesets);

            RegisterEvents();
        }

        void OnTableItemsChosen(IEnumerable<object> chosenItems)
        {
            if (mChangesetsTable.GetSelectedRowsCount() != 1)
                return;

            ((IChangesetMenuOperations)this).DiffChangeset();
        }

        void OnTableKeyDown(KeyDownEvent evt)
        {
            if (mChangesetsTable.GetSelectedRowsCount() == 0)
                return;

            ProcessDataGridEvent.KeyDown(mMenu.ProcessKeyActionIfNeeded, evt);
        }

        void OnTableContextClick(ContextClickEvent evt)
        {
            if (mChangesetsTable.GetSelectedRowsCount() == 0)
                return;

            ProcessDataGridEvent.ContextRequested(mChangesetsTable, evt);
        }

        void OnTablePopulateContextMenu(ContextualMenuPopulateEvent evt)
        {
            ProcessDataGridEvent.PopulateContextMenu(mMenu, evt);
        }

        void OnTableFocusIn(FocusInEvent evt)
        {
            VisualElement previousFocusedElement = evt.relatedTarget as VisualElement;

            if (previousFocusedElement != null &&
                mChangesetsTable.Contains(previousFocusedElement))
                return;

            mChangesetsTable.schedule.Execute(OnDelayedSelectionChanged);
        }

        void OnShowHiddenChangesetsToggleValueChanged(ChangeEvent<bool> evt)
        {
            SetShowHiddenChangesets(evt.newValue);

            TrackFeatureUseEvent.For(
                QueryViewTableSelection.GetSelectedRepository(
                    mChangesetsTable, mFillChangesetsView),
                TrackFeatureUseEvent.Features.Changesets.ToggleShowHiddenBranchChangesets);

            ((IRefreshableView)this).Refresh();
        }

        void DateFilterMenu_OnTypeSelected(DateFilter.Type dateFilterType)
        {
            ((IRefreshableView)this).Refresh();
        }

        void SetShowHiddenChangesets(bool bShowHiddenChangesets)
        {
            mShowHiddenChangesets = bShowHiddenChangesets;

            mShowHiddenChangesetsToggle.SetValueWithoutNotify(bShowHiddenChangesets);
            mShowHiddenChangesetsToggle.Q<Image>().image = bShowHiddenChangesets ?
                Images.GetUnhideIcon() :
                Images.GetHideIcon();
            mShowHiddenChangesetsToggle.tooltip = bShowHiddenChangesets ?
                PlasticLocalization.Name.DontShowHiddenBranchChangesetsTooltip.GetString() :
                PlasticLocalization.Name.ShowHiddenBranchChangesetsTooltip.GetString();
        }

        void UpdateContentVisibility()
        {
            mEmptyStatePanel.SetVisible(!mEmptyStatePanel.IsEmpty());
        }

        void UpdateProgressOverlay()
        {
            bool bIsOperationRunning = mProgressControls.IsOperationRunning();

            mChangesetsTable.SetEnabled(!bIsOperationRunning);
            mDateFilterMenu.Menu.SetEnabled(!bIsOperationRunning);
            mShowHiddenChangesetsToggle.SetEnabled(!bIsOperationRunning);

            mProgressOverlay.Update(bIsOperationRunning, mProgressControls.ProgressData);
        }

        bool mShowHiddenChangesets;

        VisualElement BuildToolbar()
        {
            UnityEditor.UIElements.Toolbar toolbar = ControlBuilder.Toolbar.Create();

            mRefreshButton = ControlBuilder.Toolbar.CreateImageButtonLeft(
                Images.GetRefreshIcon(),
                PlasticLocalization.Name.RefreshButton.GetString(),
                () => ((IRefreshableView)this).Refresh());

            mDateFilterMenu = ControlBuilder.Toolbar.CreateEnumFilterMenu(
                UnityConstants.CHANGESETS_DATE_FILTER_SETTING_NAME,
                DateFilter.Type.LastMonth,
                DateFilterMenu_OnTypeSelected);
            mDateFilterMenu.Menu.style.width = UnityConstants.TOOLBAR_DATE_FILTER_COMBO_WIDTH;

            ToolbarSpacer spacer = new ToolbarSpacer();
            spacer.style.flexGrow = 1;

            mShowHiddenChangesetsToggle = ControlBuilder.Toolbar.CreateImageToggle(
                Images.GetHideIcon(),
                PlasticLocalization.Name.ShowHiddenBranchChangesetsTooltip.GetString());

            toolbar.Add(mRefreshButton);
            toolbar.Add(mDateFilterMenu.Menu);
            toolbar.Add(spacer);
            toolbar.Add(mShowHiddenChangesetsToggle);
            toolbar.Add(mFilterEntry.SearchField);

            return toolbar;
        }

        RevertToChangesetOperation.IGetStatusForWorkspace mGetStatusForWorkspace =
            new RevertToChangesetOperation.GetStatusFromWorkspace();
        bool mbShouldNotifySelectionAfterRefresh;
        PlasticTable<object> mChangesetsTable;
        EmptyStateMessagePanel mEmptyStatePanel;
        ViewProgressOverlay mProgressOverlay;
        VisualElement mRoot;
        ToolbarButton mRefreshButton;
        EnumFilterMenu<DateFilter.Type> mDateFilterMenu;
        ToolbarToggle mShowHiddenChangesetsToggle;
        FilterEntry<object> mFilterEntry;
        RevertToChangesetOperation.IUndoCheckoutOperation mUndoCheckoutOperation =
            new RevertToChangesetOperation.UndoCheckout();
        RevertToChangesetOperation.IRevertToChangesetMergeController mRevertToChangesetMergeController =
            new RevertToChangesetOperation.RevertToChangesetMergeController();
        LaunchTool.IProcessExecutor mProcessExecutor;
        LaunchTool.IShowDownloadPlasticExeWindow mShowDownloadPlasticExeWindow;
        readonly ChangesetOperations mChangesetOperations;

        readonly ChangesetsViewMenu mMenu;
        readonly DelayedActionBySecondsRunner mDelayedSelectionRunner;
        readonly FillChangesetsView mFillChangesetsView;
        readonly SwitchAndShelve.IEnableSwitchAndShelveFeatureDialog mEnableSwitchAndShelveFeatureDialog;
        readonly bool mIsGluonMode;
        readonly IShelvePendingChangesQuestionerBuilder mShelvePendingChangesQuestionerBuilder;
        readonly IAssetStatusCache mAssetStatusCache;
        readonly ProgressControlsForViews mProgressControls;
        readonly IPendingChangesUpdater mPendingChangesUpdater;
        readonly GluonIncomingChangesUpdater mGluonIncomingChangesUpdater;
        readonly IGetUVCSWindow mParentWindow;
        readonly ISaveAssets mSaveAssets;
        readonly WorkspaceOperationsMonitor mWorkspaceOperationsMonitor;
        readonly IRevertToChangesetListener mRevertToChangesetListener;
        readonly WorkspaceInfo mWkInfo;
        readonly RepositorySpec mRepSpec;
        readonly WorkspaceWindow mWorkspaceWindow;
        readonly ViewHost mViewHost;
        readonly IShelvedChangesUpdater mShelvedChangesUpdater;
        readonly IGluonUpdateReport mGluonUpdateReport;
        readonly IViewSwitcher mViewSwitcher;
    }
}
