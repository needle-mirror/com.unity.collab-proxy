using System;
using System.Collections.Generic;

using UnityEngine.UIElements;

using PlasticGui;
using Unity.PlasticSCM.Editor.UI.UIElements.DataGrid;

using PlasticTableCell = Unity.PlasticSCM.Editor.UI.UIElements.DataGrid.PlasticTableCell;

namespace Unity.PlasticSCM.Editor.UI.UIElements.Tree
{
    internal class PlasticTree : VisualElement, IPlasticTree<IPlasticTreeNode>
    {
        internal const string MAIN_LABEL_NAME = "plastic-tree-main-label";

        internal MultiColumnTreeView TreeView { get { return mTreeView; } }
        internal Toggle HeaderCheckToggle { get { return mHeaderCheckToggle; } }
        internal Label HeaderCheckLabel { get { return mHeaderCheckLabel; } }
        internal SelectionActivator SelectionActivator { get { return mSelectionActivator; } }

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
                mTreeView.RefreshItems();
            }
        }

        internal PlasticTree(
            PlasticTableColumn[] columns,
            Func<string, IPlasticTreeNode, PlasticTableCell> cellFunc,
            Func<IPlasticTree, IPlasticTreeNode, bool> expandFunc,
            SelectionType selectionType,
            string serializationName,
            string legacySettingsName,
            IList<string> legacySettingsColumnNamesByIndex = null,
            Func<IPlasticTreeNode, bool> defaultSelectionFunc = null,
            string defaultSortColumnName = null,
            Action checkedStatesChangedAction = null,
            Action<Filter> afterFilterAppliedAction = null,
            Action<IPlasticTreeNode, bool> afterExpandChangedAction = null)
        {
            mColumns = columns;
            mCellFunc = cellFunc;
            mExpandFunc = expandFunc;
            mDefaultSelectionFunc = defaultSelectionFunc;
            mCheckedStatesChangedAction = checkedStatesChangedAction;
            mAfterExpandChangedAction = afterExpandChangedAction;
            mDefaultSortColumnName = defaultSortColumnName;
            mAfterFilterAppliedAction = afterFilterAppliedAction;
            mSerializationName = serializationName;
            mColumnDisplayNames = PlasticTableColumn.GetColumnNames(columns);
            mNodeIds = new PlasticTreeNodeIds();

            mTreeView = new MultiColumnTreeView(BuildColumns(columns))
            {
                fixedItemHeight = UnityConstants.UI_TOOLKIT_ROW_HEIGHT,
                selectionType = selectionType,
                sortingMode = ColumnSortingMode.Custom
            };
            mTreeView.style.flexGrow = 1;
            mTreeView.style.backgroundColor = UnityStyles.Colors.TreeViewBackground;

            mSelectedRowHighlight = new SelectedRowHighlight(mTreeView);
            mHeaderTitleAlignment = new HeaderTitleAlignment(mTreeView);
            mHeaderLastColumnBorder = new HeaderLastColumnBorder(mTreeView);

            mColumnFit = new PlasticTableColumnFit(
                mTreeView.columns,
                mTreeView,
                mTreeView.Q<ScrollView>().contentViewport,
                PlasticTableColumnSettings.Load(
                    PlasticGuiConfig.GetConfigFile(),
                    serializationName,
                    columns,
                    mTreeView.columns,
                    mTreeView.sortColumnDescriptions,
                    legacySettingsName,
                    legacySettingsColumnNamesByIndex,
                    defaultSortColumnName,
                    bDefaultAscendingSort: true),
                ColumnsFit.TableWidth);

            RegisterTreeViewEvents();

            if (PlasticTableCellBuilder.HasCheckBoxColumn(columns))
            {
                mSelectionActivator = new SelectionActivator(
                    GetAllSelection,
                    GetRootNodes,
                    SelectOnlyNode,
                    RefreshCheckedStatesAndNotify);
            }

            style.flexGrow = 1;
            this.LoadStyle(nameof(PlasticTree));
            PlasticTableHeader.LoadStyle(this);
            Add(mTreeView);
        }

        internal void OnEnable()
        {
            RegisterTreeViewEvents();

            mSelectedRowHighlight.Refresh();
        }

        internal void OnDisable()
        {
            mColumnFit.EndHeaderPointerPress();
            UnRegisterTreeViewEvents();

            PlasticTableColumnSettings.Save(
                PlasticGuiConfig.GetConfigFile(),
                mSerializationName,
                mColumnFit.ColumnWeights,
                mTreeView.columns,
                mTreeView.sortedColumns,
                mDefaultSortColumnName);
        }

        internal void FillItems(IPlasticTree treeModel)
        {
            FillItemsAndSelectRows(treeModel, null);
        }

        public void FillItemsAndSelectRows(
            IPlasticTree treeModel,
            List<IPlasticTreeNode> itemsToSelect,
            Filter currentFilter)
        {
            if (currentFilter != null)
            {
                treeModel.Filter(currentFilter, mColumnDisplayNames);

                if (mAfterFilterAppliedAction != null)
                    mAfterFilterAppliedAction(currentFilter);
            }

            SortModel(treeModel);

            FillItemsAndSelectRows(treeModel, itemsToSelect);
        }

        internal void FillItemsAndSelectRows(
            IPlasticTree treeModel,
            List<IPlasticTreeNode> itemsToSelect)
        {
            if (itemsToSelect == null || itemsToSelect.Count == 0)
                itemsToSelect = GetAllSelection();

            int previousFirstSelectedIndex = DataGridOperations.GetFirstSelectedRow(mTreeView);

            mTreeModel = treeModel;

            mTreeView.SetRootItems(mNodeIds.BuildTreeViewItems(treeModel));
            mTreeView.Rebuild();

            ApplyColumnHeadersVisibility();
            ApplyExpandFunc();
            RefreshHeaderToggle();

            SetSelectedRows(itemsToSelect, previousFirstSelectedIndex);

            mSelectedRowHighlight.Refresh();
        }

        internal void SelectNodes(List<IPlasticTreeNode> nodesToSelect)
        {
            SelectRows(nodesToSelect, -1);

            int firstSelectedIndex = DataGridOperations.GetFirstSelectedRow(mTreeView);

            if (firstSelectedIndex == -1)
                return;

            mTreeView.ScrollToItem(firstSelectedIndex);
        }

        internal bool SelectFirstRowThatMatches(
            Func<IPlasticTreeNode, bool> matchFunc,
            bool bNotify = true)
        {
            int visibleRowsCount = mTreeView.viewController.GetItemsCount();

            for (int i = 0; i < visibleRowsCount; i++)
            {
                if (!matchFunc(GetNodeForIndex(i)))
                    continue;

                if (bNotify)
                    mTreeView.SetSelection(i);
                else
                    mTreeView.SetSelectionWithoutNotify(new int[] { i });

                return true;
            }

            return false;
        }

        internal bool HasSelectedRows()
        {
            return GetSelectedRowsCount() > 0;
        }

        internal int GetSelectedRowsCount()
        {
            return DataGridOperations.GetSelectedRowsCount(mTreeView);
        }

        internal List<IPlasticTreeNode> GetAllSelection()
        {
            return GetSelectedNodes<IPlasticTreeNode>();
        }

        internal T GetSelectedNode<T>() where T : class
        {
            return DataGridOperations.GetFirstSelectedNode<T>(mTreeView);
        }

        internal List<T> GetSelectedNodes<T>() where T : class
        {
            return DataGridOperations.GetSelectedNodes<T>(mTreeView);
        }

        internal void ExpandAll()
        {
            mTreeView.ExpandAll();
        }

        internal void CollapseAll()
        {
            mTreeView.CollapseAll();
        }

        internal void ExpandNode(IPlasticTreeNode node)
        {
            int id;

            if (!mNodeIds.TryGetId(node, out id))
                return;

            mTreeView.ExpandItem(id);
        }

        internal void CollapseNode(IPlasticTreeNode node)
        {
            int id;

            if (!mNodeIds.TryGetId(node, out id))
                return;

            mTreeView.CollapseItem(id);
        }

        internal bool IsExpanded(IPlasticTreeNode node)
        {
            int id;

            if (!mNodeIds.TryGetId(node, out id))
                return false;

            return mTreeView.viewController.IsExpanded(id);
        }

        internal void RefreshRows()
        {
            mTreeView.RefreshItems();
        }

        internal void RefreshCheckedStates()
        {
            mTreeView.RefreshItems();
            RefreshHeaderToggle();
        }

        internal void FocusTree()
        {
            mTreeView.Q<ScrollView>().contentContainer.Focus();
        }

        internal IEnumerable<string> GetExpandedNodeKeys()
        {
            List<string> result = new List<string>();

            foreach (int id in mNodeIds.GetAllIds())
            {
                if (mTreeView.viewController.IsExpanded(id))
                    result.Add(mNodeIds.GetKey(id));
            }

            return result;
        }

        internal void ExpandNodeKeys(IEnumerable<string> nodeKeys)
        {
            foreach (string nodeKey in nodeKeys)
            {
                int id;

                if (mNodeIds.TryGetId(nodeKey, out id))
                    mTreeView.ExpandItem(id);
            }
        }

        internal int GetIdForNodeKey(string nodeKey)
        {
            int id;

            if (mNodeIds.TryGetId(nodeKey, out id))
                return id;

            return -1;
        }

        internal void SetColumnTitle(string columnName, string title)
        {
            Column column = mTreeView.columns[columnName];

            if (column == null)
                return;

            bool bIsCheckableColumn = columnName == mCheckableColumnName;

            if (bIsCheckableColumn)
                mCheckableColumnTitle = title;

            column.title = UnityMenuItem.EscapedText(title);

            if (bIsCheckableColumn && mHeaderCheckLabel != null)
                mHeaderCheckLabel.text = title;
        }

        Columns BuildColumns(PlasticTableColumn[] columns)
        {
            Columns result = new Columns();

            for (int i = 0; i < columns.Length; i++)
            {
                PlasticTableColumn column = columns[i];
                string columnKey = column.NameKey;

                Column uiColumn = PlasticTableColumnBuilder.Build(
                    column, bIsOptional: i != 0, bIsSortable: true);

                if (PlasticTableCellBuilder.HasCheckBoxRender(column))
                {
                    mCheckableColumnName = columnKey;
                    mbCheckableColumnHasIcon = PlasticTableCellBuilder.HasIconRender(column);
                    uiColumn.optional = false;
                    uiColumn.makeCell = MakeCheckableCell;
                    uiColumn.bindCell = BindCheckableCell;
                    uiColumn.makeHeader = MakeCheckableHeader;
                    uiColumn.bindHeader = header => BindCheckableHeader(header, uiColumn);
                }
                else
                {
                    PlasticTableCellBuilder.SetCells(
                        uiColumn,
                        column,
                        index => mCellFunc(columnKey, GetNodeForIndex(index)),
                        index => mSelectedRowHighlight.IsRowHighlighted(index),
                        cell => mHeaderTitleAlignment.AlignCell(cell));
                }

                result.Add(uiColumn);
            }

            return result;
        }

        VisualElement MakeCheckableCell()
        {
            return PlasticTableCellBuilder.MakeCheckableCell<IPlasticTreeNode>(
                MAIN_LABEL_NAME,
                mbCheckableColumnHasIcon,
                mSelectionActivator.OnSelectionActivated);
        }

        void BindCheckableCell(VisualElement cell, int index)
        {
            IPlasticTreeNode node = GetNodeForIndex(index);

            PlasticTableCellBuilder.BindCheckableCell(
                cell,
                node,
                CheckableItems.GetIsCheckedValue(node),
                MAIN_LABEL_NAME,
                mbCheckableColumnHasIcon,
                mCellFunc(mCheckableColumnName, node),
                mSelectedRowHighlight.IsRowHighlighted(index));
        }

        VisualElement MakeCheckableHeader()
        {
            VisualElement header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;

            Toggle toggle = new Toggle();
            toggle.RegisterValueChangedCallback(evt =>
            {
                mSelectionActivator.OnCheckUncheckAllStateChanged(evt.newValue);
            });

            header.Add(toggle);
            header.Add(new Label());
            header.userData = toggle;

            return header;
        }

        void BindCheckableHeader(VisualElement header, Column column)
        {
            mHeaderCheckToggle = (Toggle)header.userData;
            mHeaderCheckLabel = header.Q<Label>();
            mHeaderCheckLabel.text = mCheckableColumnTitle ?? column.title;
            RefreshHeaderToggle();
        }

        void RefreshHeaderToggle()
        {
            if (mHeaderCheckToggle == null || mSelectionActivator == null)
                return;

            bool? state = mSelectionActivator.GetCheckUncheckAllState();

            mHeaderCheckToggle.SetValueWithoutNotify(state == true);
            mHeaderCheckToggle.showMixedValue = state == null;
        }

        void RefreshCheckedStatesAndNotify()
        {
            RefreshCheckedStates();

            if (mCheckedStatesChangedAction != null)
                mCheckedStatesChangedAction();
        }

        void RegisterTreeViewEvents()
        {
            mTreeView.columnSortingChanged += OnColumnSortingChanged;
            mColumnFit.RegisterEvents();
            mSelectedRowHighlight.RegisterEvents();
            mHeaderTitleAlignment.RegisterEvents();
            mHeaderLastColumnBorder.RegisterEvents();

            if (mAfterExpandChangedAction != null)
                mTreeView.itemExpandedChanged += OnItemExpandedChanged;
        }

        void UnRegisterTreeViewEvents()
        {
            mTreeView.columnSortingChanged -= OnColumnSortingChanged;
            mColumnFit.UnRegisterEvents();
            mSelectedRowHighlight.UnRegisterEvents();
            mHeaderTitleAlignment.UnRegisterEvents();
            mHeaderLastColumnBorder.UnRegisterEvents();

            if (mAfterExpandChangedAction != null)
                mTreeView.itemExpandedChanged -= OnItemExpandedChanged;
        }

        static string FindColumnDisplayName(
            PlasticTableColumn[] columns, string columnKey)
        {
            foreach (PlasticTableColumn column in columns)
            {
                if (column.NameKey == columnKey)
                    return column.Name;
            }

            return columnKey;
        }

        void ApplyExpandFunc()
        {
            if (mExpandFunc == null)
                return;

            foreach (int id in mNodeIds.GetAllIds())
            {
                if (mExpandFunc(mTreeModel, mNodeIds.GetNode(id)))
                    mTreeView.ExpandItem(id);
            }
        }

        void SetSelectedRows(List<IPlasticTreeNode> itemsToSelect, int defaultRow)
        {
            if (itemsToSelect.Count == 0)
            {
                if (mDefaultSelectionFunc != null)
                    SelectFirstRowThatMatches(mDefaultSelectionFunc, bNotify: false);

                return;
            }

            if (SelectRows(itemsToSelect, -1, bNotify: false))
                return;

            if (defaultRow == -1)
                return;

            int visibleRowsCount = mTreeView.viewController.GetItemsCount();

            if (visibleRowsCount == 0)
                return;

            mTreeView.SetSelectionWithoutNotify(
                new int[] { Math.Min(defaultRow, visibleRowsCount - 1) });
        }

        bool SelectRows(
            List<IPlasticTreeNode> itemsToSelect,
            int previousFirstSelectedIndex,
            bool bNotify = true)
        {
            List<int> idsToSelect = new List<int>();

            foreach (IPlasticTreeNode node in itemsToSelect)
            {
                int id;

                if (!mNodeIds.TryGetId(node, out id))
                    continue;

                idsToSelect.Add(id);
                ExpandAncestors(node);
            }

            if (idsToSelect.Count > 0)
            {
                if (bNotify)
                    mTreeView.SetSelectionById(idsToSelect);
                else
                    mTreeView.SetSelectionByIdWithoutNotify(idsToSelect);

                return true;
            }

            if (previousFirstSelectedIndex == -1)
                return false;

            int visibleRowsCount = mTreeView.viewController.GetItemsCount();

            if (visibleRowsCount == 0)
                return false;

            int indexToSelect =
                Math.Min(previousFirstSelectedIndex, visibleRowsCount - 1);

            if (bNotify)
                mTreeView.SetSelection(indexToSelect);
            else
                mTreeView.SetSelectionWithoutNotify(new int[] { indexToSelect });

            return true;
        }

        void ApplyColumnHeadersVisibility()
        {
            VisualElement headerContainer = mTreeView.Q(
                className: MultiColumnController.headerContainerUssClassName);

            if (headerContainer == null)
                return;

            headerContainer.style.height = mbShowColumnHeaders ? StyleKeyword.Null : 0;
            headerContainer.style.borderTopWidth = mbShowColumnHeaders ? StyleKeyword.Null : 0;
            headerContainer.style.borderBottomWidth = mbShowColumnHeaders ? StyleKeyword.Null : 0;
            headerContainer.style.overflow = mbShowColumnHeaders ?
                StyleKeyword.Null : Overflow.Hidden;
        }

        void ExpandAncestors(IPlasticTreeNode node)
        {
            IPlasticTreeNode current = node.GetParent();

            while (current != null)
            {
                ExpandNode(current);
                current = current.GetParent();
            }
        }

        void SelectOnlyNode(IPlasticTreeNode node)
        {
            int id;

            if (!mNodeIds.TryGetId(node, out id))
                return;

            mTreeView.SetSelectionById(id);
        }

        void OnColumnSortingChanged()
        {
            if (!(mTreeModel is ITreeSortable))
                return;

            SortModel(mTreeModel);
            FillItemsAndSelectRows(mTreeModel, null);
        }

        void SortModel(IPlasticTree treeModel)
        {
            ITreeSortable sortableModel = treeModel as ITreeSortable;

            if (sortableModel == null)
                return;

            string sortedColumnName = mDefaultSortColumnName;
            bool bSortAscending = true;

            foreach (SortColumnDescription description in mTreeView.sortedColumns)
            {
                sortedColumnName = description.column.name;
                bSortAscending = description.direction == SortDirection.Ascending;
                break;
            }

            if (sortedColumnName == null)
                return;

            sortableModel.Sort(
                FindColumnDisplayName(mColumns, sortedColumnName), bSortAscending);
        }

        void OnItemExpandedChanged(TreeViewExpansionChangedArgs args)
        {
            IPlasticTreeNode node;

            if (!mNodeIds.TryGetNode(args.id, out node))
                return;

            mAfterExpandChangedAction(node, args.isExpanded);
        }

        IPlasticTreeNode GetNodeForIndex(int index)
        {
            return mTreeView.GetItemDataForIndex<IPlasticTreeNode>(index);
        }

        List<IPlasticTreeNode> GetRootNodes()
        {
            List<IPlasticTreeNode> result = new List<IPlasticTreeNode>();

            if (mTreeModel == null)
                return result;

            foreach (IPlasticTreeNode node in mTreeModel.GetNodes())
                result.Add(node);

            return result;
        }

        bool mbShowColumnHeaders = true;
        bool mbCheckableColumnHasIcon;
        IPlasticTree mTreeModel;
        Toggle mHeaderCheckToggle;
        Label mHeaderCheckLabel;
        string mCheckableColumnName;
        string mCheckableColumnTitle;

        readonly MultiColumnTreeView mTreeView;
        readonly PlasticTreeNodeIds mNodeIds;
        readonly SelectionActivator mSelectionActivator;
        readonly PlasticTableColumnFit mColumnFit;
        readonly SelectedRowHighlight mSelectedRowHighlight;
        readonly HeaderTitleAlignment mHeaderTitleAlignment;
        readonly HeaderLastColumnBorder mHeaderLastColumnBorder;
        readonly Func<string, IPlasticTreeNode, PlasticTableCell> mCellFunc;
        readonly Func<IPlasticTree, IPlasticTreeNode, bool> mExpandFunc;
        readonly Func<IPlasticTreeNode, bool> mDefaultSelectionFunc;
        readonly Action mCheckedStatesChangedAction;
        readonly Action<IPlasticTreeNode, bool> mAfterExpandChangedAction;
        readonly string mDefaultSortColumnName;
        readonly Action<Filter> mAfterFilterAppliedAction;
        readonly string mSerializationName;
        readonly PlasticTableColumn[] mColumns;
        readonly List<string> mColumnDisplayNames;
    }
}
