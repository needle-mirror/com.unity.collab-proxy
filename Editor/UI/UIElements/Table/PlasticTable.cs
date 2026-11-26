using System;
using System.Collections.Generic;

using UnityEngine.UIElements;

using PlasticGui;
using Unity.PlasticSCM.Editor.UI.UIElements.DataGrid;

using PlasticTableCell = Unity.PlasticSCM.Editor.UI.UIElements.DataGrid.PlasticTableCell;

namespace Unity.PlasticSCM.Editor.UI.UIElements.Table
{
    internal class PlasticTable<T> : VisualElement, IPlasticTable<T>, IFilterableTable
        where T : class
    {
        internal MultiColumnListView ListView { get { return mListView; } }
        internal SelectionActivator<T> SelectionActivator { get { return mSelectionActivator; } }

        internal bool ShowColumnHeaders
        {
            get { return mbShowColumnHeaders; }
            set
            {
                if (mbShowColumnHeaders == value)
                    return;

                mbShowColumnHeaders = value;
                mHeaderTitleAlignment.SetColumnHeadersVisible(value);
                ApplyColumnHeadersVisibility();
                mListView.RefreshItems();
            }
        }

        internal PlasticTable(
            PlasticTableColumn[] columns,
            Func<string, T, PlasticTableCell> cellFunc,
            Func<T, string> getRowKey,
            Dictionary<string, IComparer<T>> sorters,
            Func<string, IList<T>, IList<T>> filterFunc,
            SelectionType selectionType,
            string defaultSortColumnName,
            bool bDefaultAscendingSort,
            string serializationName,
            string legacySettingsName,
            IList<string> legacySettingsColumnNamesByIndex = null,
            RowBackground rowBackground = RowBackground.Plain,
            ColumnsFit columnsFit = ColumnsFit.TableWidth,
            Func<T, bool> defaultSelectionFunc = null,
            Action<IEnumerable<T>> afterItemsChangedAction = null,
            CheckedStateManager<T> checkedStateManager = null,
            Action checkedStatesChangedAction = null,
            Func<T, string> getNodeNameFunc = null,
            bool bCanHideFirstColumn = false)
        {
            mCellFunc = cellFunc;
            mGetRowKey = getRowKey;
            mSorters = sorters;
            mFilterFunc = filterFunc;
            mDefaultSortColumnName = defaultSortColumnName;
            mbDefaultAscendingSort = bDefaultAscendingSort;
            mSerializationName = serializationName;
            mDefaultSelectionFunc = defaultSelectionFunc;
            mAfterItemsChangedAction = afterItemsChangedAction;
            mCheckedStateManager = checkedStateManager;
            mCheckedStatesChangedAction = checkedStatesChangedAction;

            mListView = new MultiColumnListView(BuildColumns(columns, bCanHideFirstColumn))
            {
                fixedItemHeight = UnityConstants.UI_TOOLKIT_ROW_HEIGHT,
                selectionType = selectionType,
                sortingMode = ColumnSortingMode.Custom,
                itemsSource = mRows
            };
            mListView.style.flexGrow = 1;
            mListView.style.backgroundColor = UnityStyles.Colors.TreeViewBackground;
            mListView.makeNoneElement = () => new VisualElement();
            mListView.Q(className: MultiColumnController.headerContainerUssClassName)
                .style.flexShrink = 0;

            if (columnsFit == ColumnsFit.None)
                mListView.Q<ScrollView>().horizontalScrollerVisibility =
                    ScrollerVisibility.Auto;

            mSelectedRowHighlight = new SelectedRowHighlight(mListView);

            if (rowBackground == RowBackground.Striped)
                mStripedRowsBackground = new StripedRowsBackground(mListView);

            mHeaderTitleAlignment = new HeaderTitleAlignment(mListView);
            mHeaderLastColumnBorder = new HeaderLastColumnBorder(mListView);

            mColumnFit = new PlasticTableColumnFit(
                mListView.columns,
                mListView,
                mListView.Q<ScrollView>().contentViewport,
                PlasticTableColumnSettings.Load(
                    PlasticGuiConfig.GetConfigFile(),
                    serializationName,
                    columns,
                    mListView.columns,
                    mListView.sortColumnDescriptions,
                    legacySettingsName,
                    legacySettingsColumnNamesByIndex,
                    defaultSortColumnName,
                    bDefaultAscendingSort),
                columnsFit);

            RegisterTableEvents();

            if (PlasticTableCellBuilder.HasCheckBoxColumn(columns))
            {
                if (checkedStateManager == null)
                    throw new ArgumentException(
                        "A table with a check box column needs a checked state manager",
                        nameof(checkedStateManager));

                mSelectionActivator = new SelectionActivator<T>(
                    checkedStateManager,
                    getNodeNameFunc,
                    GetSelectedRows,
                    () => mRows,
                    SelectOnlyRow,
                    RefreshCheckedStatesAndNotify);
            }

            style.flexGrow = 1;
            PlasticTableHeader.LoadStyle(this);
            Add(mListView);
        }

        internal void OnEnable()
        {
            RegisterTableEvents();

            mSelectedRowHighlight.Refresh();
        }

        internal void OnDisable()
        {
            mColumnFit.EndHeaderPointerPress();
            UnRegisterTableEvents();

            PlasticTableColumnSettings.Save(
                PlasticGuiConfig.GetConfigFile(),
                mSerializationName,
                mColumnFit.ColumnWeights,
                mListView.columns,
                mListView.sortedColumns,
                mDefaultSortColumnName);
        }

        internal int GetSelectedRowsCount()
        {
            return DataGridOperations.GetSelectedRowsCount(mListView);
        }

        internal T GetSelectedRow()
        {
            return DataGridOperations.GetFirstSelectedNode<T>(mListView);
        }

        internal List<T> GetSelectedRows()
        {
            return DataGridOperations.GetSelectedNodes<T>(mListView);
        }

        internal T GetRow(int index)
        {
            if (index < 0 || index >= mRows.Count)
                return null;

            return mRows[index];
        }

        internal void SetSelectedRowsForTesting(List<T> rowsToSelect)
        {
            List<int> indices = TableOperations.FindRowIndices(
                mListView, rowsToSelect, mGetRowKey);

            if (indices.Count == 0)
                return;

            mListView.SetSelection(indices);
            mListView.ScrollToItem(indices[0]);
        }

        internal void SelectFirstRow()
        {
            if (mRows.Count == 0)
                return;

            mListView.SetSelection(0);
            mListView.ScrollToItem(0);
        }

        internal void FocusTable()
        {
            mListView.Q<ScrollView>().contentContainer.Focus();
        }

        internal void RefreshRows()
        {
            mListView.RefreshItems();
        }

        void IPlasticTable<T>.FillEntriesAndSelectRows(
            IList<T> entries,
            List<T> entriesToSelect,
            string currentFilter)
        {
            mModelEntries = entries;
            mFilterText = currentFilter;

            FillEntriesAndSelectRows(entries, entriesToSelect, currentFilter);
        }

        void IFilterableTable.ApplyFilter(Filter filter)
        {
            mFilterText = filter.FilterString;

            FillEntriesAndSelectRows(mModelEntries, null, mFilterText);
        }

        Columns BuildColumns(PlasticTableColumn[] columns, bool bCanHideFirstColumn)
        {
            Columns result = new Columns();

            for (int i = 0; i < columns.Length; i++)
            {
                PlasticTableColumn column = columns[i];
                string columnKey = column.NameKey;

                Column uiColumn = PlasticTableColumnBuilder.Build(
                    column,
                    bIsOptional: i != 0 || bCanHideFirstColumn,
                    bIsSortable: mSorters.ContainsKey(columnKey));

                if (PlasticTableCellBuilder.HasCheckBoxRender(column))
                {
                    mCheckableColumnName = columnKey;
                    mbCheckableColumnHasIcon = PlasticTableCellBuilder.HasIconRender(column);
                    uiColumn.optional = false;
                    uiColumn.makeCell = MakeCheckableCell;
                    uiColumn.bindCell = BindCheckableCell;
                }
                else
                {
                    PlasticTableCellBuilder.SetCells(
                        uiColumn,
                        column,
                        index => mCellFunc(columnKey, mRows[index]),
                        index => mSelectedRowHighlight.IsRowHighlighted(index),
                        cell => mHeaderTitleAlignment.AlignCell(cell));
                }

                result.Add(uiColumn);
            }

            return result;
        }

        VisualElement MakeCheckableCell()
        {
            return PlasticTableCellBuilder.MakeCheckableCell<T>(
                PlasticTableCellBuilder.GetCellLabelName(mCheckableColumnName),
                mbCheckableColumnHasIcon,
                mSelectionActivator.OnSelectionActivated);
        }

        void BindCheckableCell(VisualElement cell, int index)
        {
            T row = mRows[index];

            mHeaderTitleAlignment.AlignCell(cell);
            PlasticTableCellBuilder.BindCheckableCell(
                cell,
                row,
                mCheckedStateManager.GetCheckedValue(row),
                PlasticTableCellBuilder.GetCellLabelName(mCheckableColumnName),
                mbCheckableColumnHasIcon,
                mCellFunc(mCheckableColumnName, row),
                mSelectedRowHighlight.IsRowHighlighted(index));
        }

        void SelectOnlyRow(T row)
        {
            int index = mRows.IndexOf(row);

            if (index == -1)
                return;

            mListView.SetSelection(index);
        }

        void RefreshCheckedStatesAndNotify()
        {
            mListView.RefreshItems();

            if (mCheckedStatesChangedAction != null)
                mCheckedStatesChangedAction();
        }

        void RegisterTableEvents()
        {
            mListView.columnSortingChanged += OnColumnSortingChanged;
            mColumnFit.RegisterEvents();

            foreach (Column column in mListView.columns)
                column.propertyChanged += OnColumnPropertyChanged;

            mSelectedRowHighlight.RegisterEvents();
            mHeaderTitleAlignment.RegisterEvents();
            mHeaderLastColumnBorder.RegisterEvents();

            if (mStripedRowsBackground != null)
                mStripedRowsBackground.RegisterEvents();
        }

        void UnRegisterTableEvents()
        {
            mListView.columnSortingChanged -= OnColumnSortingChanged;
            mColumnFit.UnRegisterEvents();

            foreach (Column column in mListView.columns)
                column.propertyChanged -= OnColumnPropertyChanged;

            mSelectedRowHighlight.UnRegisterEvents();
            mHeaderTitleAlignment.UnRegisterEvents();
            mHeaderLastColumnBorder.UnRegisterEvents();

            if (mStripedRowsBackground != null)
                mStripedRowsBackground.UnRegisterEvents();
        }

        void OnColumnSortingChanged()
        {
            FillEntriesAndSelectRows(mModelEntries, null, mFilterText);
        }

        void OnColumnPropertyChanged(object sender, BindablePropertyChangedEventArgs args)
        {
            if (args.propertyName != nameof(Column.visible))
                return;

            Column column = (Column)sender;

            if (column.visible || HasVisibleColumns(mListView.columns))
                return;

            column.visible = true;
        }

        void FillEntriesAndSelectRows(
            IList<T> entries,
            List<T> entriesToSelect,
            string currentFilter)
        {
            if (entries == null)
                return;

            List<T> previousSelectedRows = GetSelectedRows();

            if (entriesToSelect == null || entriesToSelect.Count == 0)
            {
                entriesToSelect = previousSelectedRows.Count > 0 ?
                    previousSelectedRows : mRowsToSelectWhenVisible;
            }

            int previousFirstSelectedIndex = DataGridOperations.GetFirstSelectedRow(mListView);

            mListView.SetSelectionWithoutNotify(new int[0]);

            mRows.Clear();
            mRows.AddRange(SortRows(
                GetEntriesToRender(
                    entries,
                    GetFilterEntries(currentFilter, entries, mFilterFunc)),
                mListView.sortedColumns,
                mDefaultSortColumnName,
                mbDefaultAscendingSort,
                mSorters));

            mListView.Rebuild();

            List<int> indicesToSelect = TableOperations.GetIndicesToSelect(
                mListView,
                entriesToSelect,
                () => GetDefaultRowIndex(entries, entriesToSelect, previousFirstSelectedIndex),
                mGetRowKey);

            mRowsToSelectWhenVisible = indicesToSelect.Count == 0 ?
                new List<T>(entriesToSelect) : new List<T>();

            TableOperations.SetSelectedRows(
                mListView, indicesToSelect, previousSelectedRows, mGetRowKey);

            mSelectedRowHighlight.Refresh();

            if (mAfterItemsChangedAction != null)
                mAfterItemsChangedAction(mRows);
        }

        void ApplyColumnHeadersVisibility()
        {
            VisualElement headerContainer = mListView.Q(
                className: MultiColumnController.headerContainerUssClassName);

            if (headerContainer == null)
                return;

            headerContainer.style.height = mbShowColumnHeaders ? StyleKeyword.Null : 0;
            headerContainer.style.borderTopWidth = mbShowColumnHeaders ? StyleKeyword.Null : 0;
            headerContainer.style.borderBottomWidth = mbShowColumnHeaders ? StyleKeyword.Null : 0;
            headerContainer.style.overflow = mbShowColumnHeaders ?
                StyleKeyword.Null : Overflow.Hidden;
        }

        int GetDefaultRowIndex(
            IList<T> entries,
            List<T> entriesToSelect,
            int previousFirstSelectedIndex)
        {
            if (TableOperations.ContainsAnyRow(entries, entriesToSelect, mGetRowKey))
                return -1;

            if (previousFirstSelectedIndex != -1)
                return previousFirstSelectedIndex;

            if (mDefaultSelectionFunc == null)
                return -1;

            return mRows.FindIndex(row => mDefaultSelectionFunc(row));
        }

        static bool HasVisibleColumns(Columns columns)
        {
            foreach (Column column in columns)
            {
                if (column.visible)
                    return true;
            }

            return false;
        }

        static IList<T> GetFilterEntries(
            string filterText,
            IList<T> entries,
            Func<string, IList<T>, IList<T>> filterFunc)
        {
            if (filterFunc == null || string.IsNullOrEmpty(filterText))
                return null;

            return filterFunc(filterText, entries);
        }

        static IList<T> GetEntriesToRender(
            IList<T> modelEntries,
            IList<T> filteredEntries)
        {
            return filteredEntries != null ?
                filteredEntries : modelEntries;
        }

        static List<T> SortRows(
            IList<T> rows,
            IEnumerable<SortColumnDescription> sortedColumns,
            string defaultSortColumnName,
            bool bDefaultAscendingSort,
            Dictionary<string, IComparer<T>> sorters)
        {
            List<T> result = new List<T>(rows);

            string sortColumnName = defaultSortColumnName;
            bool bSortAscending = bDefaultAscendingSort;

            foreach (SortColumnDescription description in sortedColumns)
            {
                sortColumnName = description.column.name;
                bSortAscending = description.direction == SortDirection.Ascending;
                break;
            }

            IComparer<T> sorter;

            if (sortColumnName == null || !sorters.TryGetValue(sortColumnName, out sorter))
                return result;

            return SortStable(result, sorter, bSortAscending);
        }

        static List<T> SortStable(List<T> rows, IComparer<T> sorter, bool bSortAscending)
        {
            int[] order = new int[rows.Count];

            for (int i = 0; i < order.Length; i++)
                order[i] = i;

            Array.Sort(order, (x, y) =>
            {
                int result = sorter.Compare(rows[x], rows[y]);

                if (!bSortAscending)
                    result = -result;

                return result != 0 ? result : x.CompareTo(y);
            });

            List<T> sortedRows = new List<T>(rows.Count);

            foreach (int index in order)
                sortedRows.Add(rows[index]);

            return sortedRows;
        }

        IList<T> mModelEntries;
        string mFilterText;
        List<T> mRowsToSelectWhenVisible = new List<T>();
        string mCheckableColumnName;
        bool mbCheckableColumnHasIcon;
        bool mbShowColumnHeaders = true;

        readonly MultiColumnListView mListView;
        readonly PlasticTableColumnFit mColumnFit;
        readonly SelectedRowHighlight mSelectedRowHighlight;
        readonly StripedRowsBackground mStripedRowsBackground;
        readonly HeaderTitleAlignment mHeaderTitleAlignment;
        readonly HeaderLastColumnBorder mHeaderLastColumnBorder;
        readonly List<T> mRows = new List<T>();
        readonly Func<string, T, PlasticTableCell> mCellFunc;
        readonly Func<T, string> mGetRowKey;
        readonly Dictionary<string, IComparer<T>> mSorters;
        readonly Func<string, IList<T>, IList<T>> mFilterFunc;
        readonly string mDefaultSortColumnName;
        readonly bool mbDefaultAscendingSort;
        readonly string mSerializationName;
        readonly Func<T, bool> mDefaultSelectionFunc;
        readonly Action<IEnumerable<T>> mAfterItemsChangedAction;
        readonly CheckedStateManager<T> mCheckedStateManager;
        readonly Action mCheckedStatesChangedAction;
        readonly SelectionActivator<T> mSelectionActivator;
    }
}
