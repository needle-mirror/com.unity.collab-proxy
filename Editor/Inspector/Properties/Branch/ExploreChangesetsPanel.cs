using System.Collections.Generic;

using UnityEditor.UIElements;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Diff.Type;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Progress;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.UI.UIElements.Table;

namespace Unity.PlasticSCM.Editor.Inspector.Properties.Branch
{
    internal class ExploreChangesetsPanel :
        VisualElement,
        ExploreChangesets.IChangesetsPanel
    {
        internal PlasticTable<ChangesetInfo> Table { get { return mChangesetsTable; } }
        internal ToolbarSearchField SearchField { get { return mFilterEntry.SearchField; } }
        internal EmptyStateMessagePanel EmptyStatePanel { get { return mEmptyStatePanel; } }
        internal ViewProgressOverlay ProgressOverlay { get { return mProgressOverlay; } }
        internal IProgressControls ProgressControls { get { return mProgressControls; } }

        internal interface IChangesetByChangesetPanel
        {
            void ShowSelectedChangesetDiffs();
            void ShowContentOrEmptyState(IEnumerable<ChangesetInfo> changesets);
        }

        internal ExploreChangesetsPanel(IChangesetByChangesetPanel changesetByChangesetPanel)
        {
            mChangesetByChangesetPanel = changesetByChangesetPanel;

            mProgressControls = new ProgressControlsForViews();

            mDelayedSelectionRunner = new DelayedActionBySecondsRunner(
                OnDelayedSelectionChanged,
                UnityConstants.SELECTION_DELAYED_INPUT_ACTION_INTERVAL);

            BuildComponents();

            RegisterEvents();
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
            mProgressControls.UpdateProgress(MarkDirtyRepaint);

            bool bIsOperationRunning = mProgressControls.IsOperationRunning();

            mChangesetsTable.SetEnabled(!bIsOperationRunning);

            mProgressOverlay.Update(bIsOperationRunning, mProgressControls.ProgressData);
        }

        internal ChangesetInfo GetSelectedChangeset()
        {
            if (mChangesetsTable.GetSelectedRowsCount() != 1)
                return null;

            return mChangesetsTable.GetSelectedRow();
        }

        void ExploreChangesets.IChangesetsPanel.ShowContentPanel()
        {
            mEmptyStatePanel.UpdateContent(string.Empty);

            UpdateContentVisibility();
        }

        void ExploreChangesets.IChangesetsPanel.ShowEmptyStatePanel(string explanationText)
        {
            mEmptyStatePanel.UpdateContent(explanationText);

            UpdateContentVisibility();
        }

        void ExploreChangesets.IChangesetsPanel.ShowWaitingAnimation()
        {
            ((IProgressControls)mProgressControls).ShowProgress(
                PlasticLocalization.Name.Loading.GetString());
        }

        void ExploreChangesets.IChangesetsPanel.HideWaitingAnimation()
        {
            ((IProgressControls)mProgressControls).HideProgress();
        }

        void ExploreChangesets.IChangesetsPanel.SetChangesetList(
            List<ChangesetInfo> changesets,
            ChangesetInfo csetInfoToSelect,
            Dictionary<SEID, string> resolvedUsers)
        {
            mResolvedUsers = resolvedUsers;

            ((IPlasticTable<ChangesetInfo>)mChangesetsTable).FillEntriesAndSelectRows(
                changesets,
                changesets.Count == 0 ?
                    new List<ChangesetInfo>() :
                    new List<ChangesetInfo> { csetInfoToSelect ?? changesets[0] },
                mFilterEntry.GetText());

            mDelayedSelectionRunner.Run();
        }

        string ExploreChangesets.IChangesetsPanel.GetFilterText()
        {
            return mFilterEntry.GetText();
        }

        void RegisterEvents()
        {
            mChangesetsTable.ListView.selectionChanged += OnTableSelectionChanged;

            mFilterEntry.RegisterEvents();
        }

        void UnRegisterEvents()
        {
            mChangesetsTable.ListView.selectionChanged -= OnTableSelectionChanged;

            mFilterEntry.UnRegisterEvents();
        }

        void OnTableSelectionChanged(IEnumerable<object> selectedItems)
        {
            mDelayedSelectionRunner.Run();
        }

        void OnDelayedSelectionChanged()
        {
            if (GetSelectedChangeset() == null)
                return;

            mChangesetByChangesetPanel.ShowSelectedChangesetDiffs();
        }

        void UpdateContentVisibility()
        {
            mEmptyStatePanel.SetVisible(!mEmptyStatePanel.IsEmpty());
        }

        string ResolveUserName(SEID seid)
        {
            string result = seid.Data;
            mResolvedUsers?.TryGetValue(seid, out result);
            return result;
        }

        void BuildComponents()
        {
            style.flexGrow = 1;

            mChangesetsTable = new PlasticTable<ChangesetInfo>(
                ChangesetTableDefinition.BuildColumns(),
                ChangesetTableDefinition.BuildCellRenderFunction(
                    ResolveUserName,
                    () => mChangesetsTable.RefreshRows()),
                ChangesetTableDefinition.GetRowKey,
                new Dictionary<string, IComparer<ChangesetInfo>>(),
                ChangesetTableDefinition.BuildFilterFunction(),
                selectionType: SelectionType.Single,
                defaultSortColumnName: null,
                bDefaultAscendingSort: true,
                serializationName: null,
                legacySettingsName: null,
                afterItemsChangedAction: mChangesetByChangesetPanel.ShowContentOrEmptyState);
            mChangesetsTable.ShowColumnHeaders = false;
            mChangesetsTable.ListView.style.backgroundColor =
                UnityStyles.Colors.DefaultBackground;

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

            mFilterEntry = new FilterEntry<ChangesetInfo>(mChangesetsTable, this);

            Add(BuildToolbar());
            Add(content);
        }

        VisualElement BuildToolbar()
        {
            UnityEditor.UIElements.Toolbar toolbar = ControlBuilder.Toolbar.Create();

            ToolbarSpacer spacer = new ToolbarSpacer();
            spacer.style.flexGrow = 1;

            toolbar.Add(spacer);
            toolbar.Add(mFilterEntry.SearchField);

            return toolbar;
        }

        PlasticTable<ChangesetInfo> mChangesetsTable;
        EmptyStateMessagePanel mEmptyStatePanel;
        ViewProgressOverlay mProgressOverlay;
        FilterEntry<ChangesetInfo> mFilterEntry;
        Dictionary<SEID, string> mResolvedUsers;

        readonly IChangesetByChangesetPanel mChangesetByChangesetPanel;
        readonly DelayedActionBySecondsRunner mDelayedSelectionRunner;
        readonly ProgressControlsForViews mProgressControls;
    }
}
