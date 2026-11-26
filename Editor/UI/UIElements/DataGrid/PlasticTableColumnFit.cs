using System.Collections.Generic;

using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.UI.UIElements.DataGrid
{
    internal class PlasticTableColumnFit
    {
        internal IReadOnlyDictionary<string, float> ColumnWeights { get { return mColumnWeights; } }

        internal PlasticTableColumnFit(
            Columns uiColumns,
            VisualElement collectionView,
            VisualElement viewport,
            Dictionary<string, float> columnWeights,
            ColumnsFit columnsFit)
        {
            mColumns = uiColumns;
            mCollectionView = collectionView;
            mViewport = viewport;
            mColumnWeights = columnWeights;
            mColumnsFit = columnsFit;

            if (columnsFit == ColumnsFit.None)
                SetColumnWidthsToWeights(mColumns, mColumnWeights);
        }

        internal void RegisterEvents()
        {
            mViewport.RegisterCallback<GeometryChangedEvent>(OnViewportGeometryChanged);
            mCollectionView.RegisterCallback<PointerDownEvent>(
                OnCollectionViewPointerDown, TrickleDown.TrickleDown);
            mCollectionView.RegisterCallback<PointerUpEvent>(OnCollectionViewPointerUp);
            mCollectionView.RegisterCallback<PointerCaptureOutEvent>(
                OnCollectionViewPointerCaptureOut, TrickleDown.TrickleDown);

            foreach (Column column in mColumns)
                column.propertyChanged += OnColumnPropertyChanged;
        }

        internal void UnRegisterEvents()
        {
            mViewport.UnregisterCallback<GeometryChangedEvent>(OnViewportGeometryChanged);
            mCollectionView.UnregisterCallback<PointerDownEvent>(
                OnCollectionViewPointerDown, TrickleDown.TrickleDown);
            mCollectionView.UnregisterCallback<PointerUpEvent>(OnCollectionViewPointerUp);
            mCollectionView.UnregisterCallback<PointerCaptureOutEvent>(
                OnCollectionViewPointerCaptureOut, TrickleDown.TrickleDown);

            foreach (Column column in mColumns)
                column.propertyChanged -= OnColumnPropertyChanged;
        }

        internal void EndHeaderPointerPress()
        {
            if (!mbIsHeaderPointerPressed)
                return;

            mbIsHeaderPointerPressed = false;

            if (mHeaderDraggedColumn == null)
                return;

            Column draggedColumn = mHeaderDraggedColumn;
            mHeaderDraggedColumn = null;

            FitDraggedColumnAndUpdateWeights(draggedColumn);
        }

        void OnViewportGeometryChanged(GeometryChangedEvent evt)
        {
            if (mColumnsFit == ColumnsFit.None)
                return;

            if (evt.oldRect.width == evt.newRect.width)
                return;

            if (mHeaderDraggedColumn != null)
                return;

            FitColumnsToWidth(evt.newRect.width, null);
        }

        void OnColumnPropertyChanged(object sender, BindablePropertyChangedEventArgs args)
        {
            if (mbIsSettingColumnWidthWithoutNotify)
                return;

            Column column = (Column)sender;

            if (!mColumnWeights.ContainsKey(column.name))
                return;

            if (mColumnsFit == ColumnsFit.None)
            {
                if (args.propertyName == nameof(Column.width))
                    mColumnWeights[column.name] = column.width.value;

                return;
            }

            if (args.propertyName == nameof(Column.width))
            {
                if (mbIsHeaderPointerPressed)
                {
                    if (mHeaderDraggedColumn == null)
                        mHeaderDraggedColumn = column;

                    return;
                }

                FitDraggedColumnAndUpdateWeights(column);
                return;
            }

            if (args.propertyName == nameof(Column.visible))
                FitColumnsToWidth(GetViewportWidth(), null);
        }

        void OnCollectionViewPointerDown(PointerDownEvent evt)
        {
            EndHeaderPointerPress();

            mbIsHeaderPointerPressed =
                evt.button == (int)MouseButton.LeftMouse &&
                PlasticTableHeader.IsClickedOnHeader(evt);
        }

        void OnCollectionViewPointerUp(PointerUpEvent evt)
        {
            EndHeaderPointerPress();
        }

        void OnCollectionViewPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            EndHeaderPointerPress();
        }

        float GetViewportWidth()
        {
            return mViewport.resolvedStyle.width;
        }

        void FitColumnsToWidth(float width, Column pinnedColumn)
        {
            foreach (KeyValuePair<Column, float> columnWidth in ComputeColumnWidths(
                mColumns, mColumnWeights, width, pinnedColumn))
            {
                SetColumnWidthWithoutNotify(columnWidth.Key, columnWidth.Value);
            }
        }

        void FitDraggedColumnAndUpdateWeights(Column draggedColumn)
        {
            Dictionary<Column, float> widthsBeforeFit = GetColumnWidths(mColumns);

            FitColumnsToWidth(GetViewportWidth(), draggedColumn);

            float scale = GetWidthToWeightScale(
                mColumns,
                mColumnWeights,
                draggedColumn,
                GetColumnWidths(mColumns));

            if (scale <= 0)
            {
                scale = GetWidthToWeightScale(
                    mColumns, mColumnWeights, draggedColumn, widthsBeforeFit);
            }

            foreach (Column column in mColumns)
            {
                if (!mColumnWeights.ContainsKey(column.name))
                    continue;

                if (column == draggedColumn ||
                    (column.visible && !IsAtMinWidth(column)))
                {
                    mColumnWeights[column.name] = column.width.value;
                    continue;
                }

                if (scale > 0)
                    mColumnWeights[column.name] *= scale;
            }
        }

        void SetColumnWidthWithoutNotify(Column column, float width)
        {
            mbIsSettingColumnWidthWithoutNotify = true;

            try
            {
                column.width = width;
            }
            finally
            {
                mbIsSettingColumnWidthWithoutNotify = false;
            }
        }

        static void SetColumnWidthsToWeights(
            Columns columns,
            Dictionary<string, float> weights)
        {
            foreach (Column column in columns)
            {
                float weight;

                if (weights.TryGetValue(column.name, out weight))
                    column.width = weight;
            }
        }

        static Dictionary<Column, float> GetColumnWidths(Columns columns)
        {
            Dictionary<Column, float> result = new Dictionary<Column, float>();

            foreach (Column column in columns)
                result[column] = column.width.value;

            return result;
        }

        static float GetWidthToWeightScale(
            Columns columns,
            Dictionary<string, float> weights,
            Column draggedColumn,
            Dictionary<Column, float> columnWidths)
        {
            float totalWidth = 0;
            float totalWeight = 0;

            foreach (Column column in columns)
            {
                if (!column.visible || column == draggedColumn ||
                    !weights.ContainsKey(column.name))
                    continue;

                float width = columnWidths[column];

                if (width <= column.minWidth.value)
                    continue;

                totalWidth += width;
                totalWeight += weights[column.name];
            }

            if (totalWeight <= 0)
                return 0;

            return totalWidth / totalWeight;
        }

        static Dictionary<Column, float> ComputeColumnWidths(
            Columns columns,
            Dictionary<string, float> weights,
            float width,
            Column pinnedColumn)
        {
            if (float.IsNaN(width) || width <= 0)
                return new Dictionary<Column, float>();

            List<Column> columnsToFit = new List<Column>();

            foreach (Column column in columns)
            {
                if (column.visible && column != pinnedColumn &&
                    weights.ContainsKey(column.name))
                    columnsToFit.Add(column);
            }

            float availableWidth = width;

            if (pinnedColumn != null)
                availableWidth -= pinnedColumn.width.value;

            return DistributeWidth(columnsToFit, weights, availableWidth);
        }

        static Dictionary<Column, float> DistributeWidth(
            List<Column> columns,
            Dictionary<string, float> weights,
            float availableWidth)
        {
            Dictionary<Column, float> result = new Dictionary<Column, float>();
            List<Column> remainingColumns = new List<Column>(columns);

            while (remainingColumns.Count > 0)
            {
                float totalWeight = 0;

                foreach (Column column in remainingColumns)
                    totalWeight += weights[column.name];

                if (totalWeight <= 0)
                    return result;

                Column clampedColumn = FindColumnBelowMinWidth(
                    remainingColumns, weights, availableWidth, totalWeight);

                if (clampedColumn == null)
                {
                    float fitScale = availableWidth / totalWeight;

                    foreach (Column column in remainingColumns)
                        result[column] = fitScale * weights[column.name];

                    return result;
                }

                result[clampedColumn] = clampedColumn.minWidth.value;
                availableWidth -= clampedColumn.minWidth.value;
                remainingColumns.Remove(clampedColumn);
            }

            return result;
        }

        static Column FindColumnBelowMinWidth(
            List<Column> columns,
            Dictionary<string, float> weights,
            float availableWidth,
            float totalWeight)
        {
            foreach (Column column in columns)
            {
                if (availableWidth * weights[column.name] / totalWeight < column.minWidth.value)
                    return column;
            }

            return null;
        }

        static bool IsAtMinWidth(Column column)
        {
            return column.width.value <= column.minWidth.value;
        }

        bool mbIsSettingColumnWidthWithoutNotify;
        bool mbIsHeaderPointerPressed;
        Column mHeaderDraggedColumn;

        readonly Columns mColumns;
        readonly VisualElement mCollectionView;
        readonly VisualElement mViewport;
        readonly Dictionary<string, float> mColumnWeights;
        readonly ColumnsFit mColumnsFit;
    }
}
