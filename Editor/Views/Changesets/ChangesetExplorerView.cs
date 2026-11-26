using System;
using System.Collections.Generic;

using UnityEditor.UIElements;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.QueryViews;
using PlasticGui.WorkspaceWindow.QueryViews.Changesets;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.UI.UIElements.Table;
using Unity.PlasticSCM.Editor.Views.QueryViews;

namespace Unity.PlasticSCM.Editor.Views.Changesets
{
    internal class ChangesetExplorerView :
        VisualElement,
        IGetQueryText,
        IGetFilterText,
        FillChangesetsView.IShowContentView
    {
        internal PlasticTable<object> Table { get { return mTable; } }
        internal Button RefreshButton { get { return mRefreshButton; } }
        internal ToolbarMenu DateFilterMenu { get { return mDateFilterMenu.Menu; } }
        internal ToolbarSearchField SearchField { get { return mFilterEntry.SearchField; } }
        internal string EmptyStateMessage { get { return mEmptyStatePanel.Text; } }
        internal ProgressControlsForDialogs ProgressControls { get { return mProgressControls; } }

        internal ChangesetExplorerView(
            WorkspaceInfo wkInfo,
            VisualElement okButton,
            Action selectChangesetAction)
        {
            mSelectChangesetAction = selectChangesetAction;

            mFillChangesetsView = new FillChangesetsView(
                wkInfo,
                null,
                null,
                this,
                this,
                this);

            BuildComponents(mFillChangesetsView);

            mProgressControls = new ProgressControlsForDialogs(
                new VisualElement[]
                {
                    mRefreshButton,
                    mDateFilterMenu.Menu,
                    mFilterEntry.SearchField,
                    mTable,
                    okButton
                });

            RegisterEvents();
        }

        internal ChangesetInfo GetSelectedChangeset()
        {
            return QueryViewTableSelection.GetSelectedInfo<ChangesetExtendedInfo>(mTable);
        }

        internal void Refresh()
        {
            mFillChangesetsView.FillView(
                mTable,
                mProgressControls,
                null,
                null,
                null,
                null);
        }

        internal void FocusTable()
        {
            mTable.FocusTable();
        }

        internal void OnDisable()
        {
            UnRegisterEvents();

            mTable.OnDisable();
        }

        string IGetQueryText.Get()
        {
            return GetChangesetsQuery.For(new DateFilter(mDateFilterMenu.SelectedValue));
        }

        string IGetFilterText.Get()
        {
            return mFilterEntry.GetText();
        }

        void IGetFilterText.Clear()
        {
        }

        void FillChangesetsView.IShowContentView.ShowContentPanel()
        {
            mEmptyStatePanel.UpdateContent(string.Empty);

            UpdateContentVisibility();

            FocusTableIfNeeded();
        }

        void FillChangesetsView.IShowContentView.ShowEmptyStatePanel(
            string explanationText, bool showResetFilterButton)
        {
            mEmptyStatePanel.UpdateContent(explanationText);

            UpdateContentVisibility();

            FocusTableIfNeeded();
        }

        void RegisterEvents()
        {
            mTable.ListView.itemsChosen += OnTableItemsChosen;

            mFilterEntry.RegisterEvents();
        }

        void UnRegisterEvents()
        {
            mTable.ListView.itemsChosen -= OnTableItemsChosen;

            mFilterEntry.UnRegisterEvents();
        }

        void OnTableItemsChosen(IEnumerable<object> chosenItems)
        {
            mSelectChangesetAction();
        }

        void DateFilterMenu_OnTypeSelected(DateFilter.Type dateFilterType)
        {
            Refresh();
        }

        void UpdateContentVisibility()
        {
            mEmptyStatePanel.SetVisible(!mEmptyStatePanel.IsEmpty());
        }

        void FocusTableIfNeeded()
        {
            if (!mFillChangesetsView.IsUpdating)
                return;

            mTable.schedule.Execute(mTable.FocusTable);
        }

        void BuildComponents(FillChangesetsView fillChangesetsView)
        {
            mTable = new PlasticTable<object>(
                QueryViewTableDefinition.BuildColumns(ViewType.ChangesetsView),
                QueryViewTableDefinition.BuildCellRenderFunction(
                    ViewType.ChangesetsView,
                    fillChangesetsView,
                    () => mTable.RefreshRows(),
                    getObjectInfoToHighlightFunc: ((IGetWorkingObject)fillChangesetsView).Get),
                QueryViewTableDefinition.GetRowKey,
                QueryViewTableDefinition.BuildColumnComparers(
                    ViewType.ChangesetsView, fillChangesetsView),
                QueryViewTableDefinition.BuildFilterFunction(
                    ViewType.ChangesetsView, fillChangesetsView),
                selectionType: SelectionType.Single,
                defaultSortColumnName: QueryViewTableDefinition.CREATION_DATE_COLUMN_NAME,
                bDefaultAscendingSort: false,
                serializationName: UnityConstants.CHANGESETS_EXPLORER_TABLE_NAME,
                legacySettingsName: UnityConstants.CHANGESETS_LEGACY_TABLE_SETTINGS_NAME,
                legacySettingsColumnNamesByIndex:
                    QueryViewTableDefinition.BuildLegacyColumnNamesByIndex(
                        ViewType.ChangesetsView),
                defaultSelectionFunc: row => true,
                afterItemsChangedAction: fillChangesetsView.ShowContentOrEmptyState);
            mTable.style.flexBasis = 0;

            mEmptyStatePanel = new EmptyStateMessagePanel();
            mEmptyStatePanel.SetVisible(false);

            VisualElement tableArea = new VisualElement();
            tableArea.style.flexGrow = 1;
            tableArea.style.flexBasis = 0;
            tableArea.Add(mTable);
            tableArea.Add(mEmptyStatePanel);

            mFilterEntry = new FilterEntry<object>(mTable, this, bIsFilterDelayed: false);

            style.flexGrow = 1;
            style.flexBasis = 0;

            Add(BuildToolbar());
            Add(tableArea);
        }

        VisualElement BuildToolbar()
        {
            mRefreshButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.RefreshButton.GetString(), Refresh);
            mRefreshButton.style.marginLeft = 0;

            mDateFilterMenu = ControlBuilder.Toolbar.CreateEnumFilterMenu(
                UnityConstants.CHANGESETS_DATE_FILTER_SETTING_NAME,
                DateFilter.Type.LastMonth,
                DateFilterMenu_OnTypeSelected,
                bSaveSelectedValue: false);
            mDateFilterMenu.Menu.RemoveFromClassList(ToolbarMenu.ussClassName);
            mDateFilterMenu.Menu.AddToClassList(Button.ussClassName);
            mDateFilterMenu.Menu.style.flexDirection = FlexDirection.Row;
            mDateFilterMenu.Menu.style.alignItems = Align.Center;
            mDateFilterMenu.Menu.style.justifyContent = Justify.SpaceBetween;
            mDateFilterMenu.Menu.style.minWidth = UnityConstants.TOOLBAR_DATE_FILTER_COMBO_WIDTH;

            mFilterEntry.SearchField.style.width = SEARCH_FIELD_WIDTH;
            mFilterEntry.SearchField.style.marginRight = 0;

            VisualElement spacer = new VisualElement();
            spacer.style.flexGrow = 1;

            VisualElement result = EntriesPacker.CreateHPanel(
                mRefreshButton,
                mDateFilterMenu.Menu,
                spacer,
                mFilterEntry.SearchField);
            result.style.alignItems = Align.Center;
            result.style.marginBottom = 2 * ControlBuilder.Margin.DEFAULT;

            return result;
        }

        PlasticTable<object> mTable;
        EmptyStateMessagePanel mEmptyStatePanel;
        Button mRefreshButton;
        EnumFilterMenu<DateFilter.Type> mDateFilterMenu;
        FilterEntry<object> mFilterEntry;

        readonly FillChangesetsView mFillChangesetsView;
        readonly ProgressControlsForDialogs mProgressControls;
        readonly Action mSelectChangesetAction;

        const float SEARCH_FIELD_WIDTH = 225f;
    }
}
