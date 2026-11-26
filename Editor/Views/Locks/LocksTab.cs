using System;
using System.Collections.Generic;
using System.Linq;

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Common;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.Help.Actions;
using PlasticGui.WorkspaceWindow.Locks;
using PlasticGui.WorkspaceWindow.QueryViews;
using Unity.PlasticSCM.Editor.AssetsOverlays.Cache;
using Unity.PlasticSCM.Editor.AssetUtils;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Progress;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.UI.UIElements.DataGrid;
using Unity.PlasticSCM.Editor.UI.UIElements.Table;

namespace Unity.PlasticSCM.Editor.Views.Locks
{
    internal sealed class LocksTab :
        IRefreshableView,
        FillLocksTable.IShowContentView,
        FillLocksTable.ILocksList,
        ILockMenuOperations,
        IGetFilter
    {
        internal GenericMenu Menu { get { return mMenu.Menu; } }
        internal PlasticTable<LockInfo> Table { get { return mTable; } }
        internal IProgressControls ProgressControls { get { return mProgressControls; } }
        internal ToolbarButton RefreshButton { get { return mRefreshButton; } }
        internal ToolbarButton ReleaseButton { get { return mReleaseButton; } }
        internal ToolbarButton RemoveButton { get { return mRemoveButton; } }
        internal ToolbarButton ConfigureLockRulesButton
        {
            get { return mConfigureLockRulesButton; }
        }
        internal ToolbarSearchField SearchField { get { return mFilterEntry.SearchField; } }

        internal VisualElement Root { get { return mRoot; } }

        internal LocksTab(
            WorkspaceInfo wkInfo,
            RepositorySpec repSpec,
            IRefreshView refreshView,
            IAssetStatusCache assetStatusCache,
            IGetUVCSWindow parentWindow)
        {
            mRepSpec = repSpec;
            mRefreshView = refreshView;
            mAssetStatusCache = assetStatusCache;
            mParentWindow = parentWindow;
            mProgressControls = new ProgressControlsForViews();

            mMenu = new LocksViewMenu(this);

            BuildComponents(wkInfo.ClientPath, mRepSpec);

            mFillLocksTable = new FillLocksTable(this, this);

            Refresh();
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
        }

        internal void Update()
        {
            mProgressControls.UpdateProgress(mParentWindow.Get());

            UpdateProgressOverlay();
        }

        internal void SetOpenConfigureLockRulesPageForTesting(
            Action<string> openConfigureLockRulesPage)
        {
            mOpenConfigureLockRulesPage = openConfigureLockRulesPage;
        }

        void IRefreshableView.Refresh()
        {
            Refresh();
        }

        void FillLocksTable.ILocksList.Fill(LockInfoList lockInfoList, Filter filter)
        {
            mbIsShowingLoadError = false;

            ((IPlasticTable<LockInfo>)mTable).FillEntriesAndSelectRows(
                lockInfoList.GetLocks(), null, filter.FilterString);

            lockInfoList.Filter(filter);
        }

        void FillLocksTable.IShowContentView.ShowContentPanel()
        {
            mEmptyStatePanel.UpdateContent(string.Empty);

            UpdateContentVisibility();
        }

        void FillLocksTable.IShowContentView.ShowEmptyStatePanel(string explanationText)
        {
            mEmptyStatePanel.UpdateContent(
                explanationText,
                multiLinkLabelData: string.IsNullOrEmpty(mFilterEntry.GetText()) ?
                    BuildTutorialLink() : null);

            UpdateContentVisibility();
        }

        void FillLocksTable.IShowContentView.ShowErrorPanel(string errorText)
        {
            Debug.LogErrorFormat(
                PlasticLocalization.Name.LoadLocksErrorExplanation.GetString(),
                errorText);

            mbIsShowingLoadError = true;

            ((IPlasticTable<LockInfo>)mTable).FillEntriesAndSelectRows(
                new List<LockInfo>(), null, mFilterEntry.GetText());

            mEmptyStatePanel.UpdateContent(
                PlasticLocalization.Name.LoadLocksError.GetString(),
                multiLinkLabelData: BuildTutorialLink());

            UpdateContentVisibility();
        }

        List<LockInfo.LockStatus> ILockMenuOperations.GetSelectedLocksStatus()
        {
            return mTable.GetSelectedRows().
                Select(lockInfo => lockInfo.Status).ToList();
        }

        void ILockMenuOperations.ReleaseLocks()
        {
            LockOperations.ReleaseLocks(
                mRepSpec,
                mTable.GetSelectedRows(),
                this,
                mRefreshView,
                mProgressControls,
                () => RefreshAsset.VersionControlCache(mAssetStatusCache));
        }

        void ILockMenuOperations.RemoveLocks()
        {
            LockOperations.RemoveLocks(
                mRepSpec,
                mTable.GetSelectedRows(),
                this,
                mRefreshView,
                mProgressControls,
                () => RefreshAsset.VersionControlCache(mAssetStatusCache));
        }

        Filter IGetFilter.Get()
        {
            return new Filter(mFilterEntry.GetText());
        }

        void IGetFilter.Clear()
        {
        }

        void Refresh()
        {
            mFillLocksTable.FillTable(mRepSpec, this, mProgressControls);

            if (mAssetStatusCache != null)
                mAssetStatusCache.ClearLocks();
        }

        void RegisterEvents()
        {
            mTable.ListView.selectionChanged += OnTableSelectionChanged;
            mTable.RegisterCallback<KeyDownEvent>(OnTableKeyDown);
            mTable.RegisterCallback<ContextClickEvent>(OnTableContextClick);
            mTable.RegisterCallback<ContextualMenuPopulateEvent>(
                OnTablePopulateContextMenu);

            mFilterEntry.RegisterEvents();
        }

        void UnRegisterEvents()
        {
            mTable.ListView.selectionChanged -= OnTableSelectionChanged;
            mTable.UnregisterCallback<KeyDownEvent>(OnTableKeyDown);
            mTable.UnregisterCallback<ContextClickEvent>(OnTableContextClick);
            mTable.UnregisterCallback<ContextualMenuPopulateEvent>(
                OnTablePopulateContextMenu);

            mFilterEntry.UnRegisterEvents();
        }

        void OnTableSelectionChanged(IEnumerable<object> selectedItems)
        {
            UpdateButtonsState();
        }

        void OnTableItemsChanged(IEnumerable<LockInfo> rows)
        {
            if (!mbIsShowingLoadError)
                mFillLocksTable.ShowContentOrEmptyStatePanel(rows);

            UpdateButtonsState();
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

        void UpdateButtonsState()
        {
            LockMenuOperations operations = LockMenuUpdater.GetAvailableMenuOperations(
                ((ILockMenuOperations)this).GetSelectedLocksStatus());

            mReleaseButton.SetEnabled(operations.HasFlag(LockMenuOperations.Release));
            mRemoveButton.SetEnabled(operations.HasFlag(LockMenuOperations.Remove));
        }

        void UpdateContentVisibility()
        {
            mEmptyStatePanel.SetVisible(!mEmptyStatePanel.IsEmpty());
        }

        void UpdateProgressOverlay()
        {
            bool bIsOperationRunning = mProgressControls.IsOperationRunning();

            mTable.SetEnabled(!bIsOperationRunning);

            mProgressOverlay.Update(bIsOperationRunning, mProgressControls.ProgressData);
        }

        void BuildComponents(string wkPath, RepositorySpec repSpec)
        {
            mTable = new PlasticTable<LockInfo>(
                LocksTableDefinition.BuildColumns(),
                LocksTableDefinition.BuildCellRenderFunction(
                    wkPath, repSpec, () => mTable.RefreshRows()),
                LocksTableDefinition.GetRowKey,
                LocksTableDefinition.BuildColumnComparers(repSpec),
                LocksTableDefinition.BuildFilterFunction(repSpec),
                selectionType: SelectionType.Multiple,
                defaultSortColumnName: LocksTableDefinition.DATE_MODIFIED_COLUMN_NAME,
                bDefaultAscendingSort: false,
                serializationName: UnityConstants.LOCKS_TABLE_NAME,
                legacySettingsName: UnityConstants.LOCKS_LEGACY_TABLE_SETTINGS_NAME,
                legacySettingsColumnNamesByIndex:
                    LocksTableDefinition.BuildLegacyColumnNamesByIndex(),
                defaultSelectionFunc: row => true,
                afterItemsChangedAction: OnTableItemsChanged);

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

            mFilterEntry = new FilterEntry<LockInfo>(mTable, mRoot);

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
                Refresh);

            mReleaseButton = ControlBuilder.Toolbar.CreateButton(
                PlasticLocalization.Name.ReleaseLocksButton.GetString(),
                ((ILockMenuOperations)this).ReleaseLocks);
            mReleaseButton.tooltip =
                PlasticLocalization.Name.ReleaseLocksButtonTooltip.GetString();
            mReleaseButton.SetEnabled(false);

            mRemoveButton = ControlBuilder.Toolbar.CreateButton(
                PlasticLocalization.Name.RemoveLocksButton.GetString(),
                ((ILockMenuOperations)this).RemoveLocks);
            mRemoveButton.tooltip =
                PlasticLocalization.Name.RemoveLocksButtonTooltip.GetString();
            mRemoveButton.SetEnabled(false);

            ToolbarSpacer flexibleSpacer = new ToolbarSpacer();
            flexibleSpacer.style.flexGrow = 1;

            mConfigureLockRulesButton = ControlBuilder.Toolbar.CreateButton(
                PlasticLocalization.Name.ConfigureLockRules.GetString(),
                () => mOpenConfigureLockRulesPage(mRepSpec.Server));

            ToolbarSpacer searchFieldSpacer = new ToolbarSpacer();
            searchFieldSpacer.style.width = SEARCH_FIELD_SPACING;

            toolbar.Add(mRefreshButton);
            toolbar.Add(mReleaseButton);
            toolbar.Add(mRemoveButton);
            toolbar.Add(flexibleSpacer);
            toolbar.Add(mConfigureLockRulesButton);
            toolbar.Add(searchFieldSpacer);
            toolbar.Add(mFilterEntry.SearchField);

            return toolbar;
        }

        static MultiLinkLabelData BuildTutorialLink()
        {
            return new MultiLinkLabelData(
                PlasticLocalization.Name.LocksTutorialLabel.GetString(),
                new List<string> { PlasticLocalization.Name.LocksTutorialButton.GetString() },
                new List<Action> { () => Codice.Utils.OpenBrowser.TryOpen(LOCKS_TUTORIAL_LINK) });
        }

        Action<string> mOpenConfigureLockRulesPage = OpenConfigureLockRulesPage.Run;
        bool mbIsShowingLoadError;
        PlasticTable<LockInfo> mTable;
        EmptyStateMessagePanel mEmptyStatePanel;
        ViewProgressOverlay mProgressOverlay;
        VisualElement mRoot;
        ToolbarButton mRefreshButton;
        ToolbarButton mReleaseButton;
        ToolbarButton mRemoveButton;
        ToolbarButton mConfigureLockRulesButton;
        FilterEntry<LockInfo> mFilterEntry;

        readonly LocksViewMenu mMenu;
        readonly FillLocksTable mFillLocksTable;
        readonly ProgressControlsForViews mProgressControls;
        readonly IGetUVCSWindow mParentWindow;
        readonly IRefreshView mRefreshView;
        readonly RepositorySpec mRepSpec;
        readonly IAssetStatusCache mAssetStatusCache;

        const int SEARCH_FIELD_SPACING = 2;
        const string LOCKS_TUTORIAL_LINK =
            "https://learn.unity.com/tutorial/6650a6abedbc2a2ccccb05a4";
    }
}
