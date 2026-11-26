using System;
using System.Collections.Generic;

using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.UI.UIElements.Table
{
    internal static class TableOperations
    {
        internal static List<int> GetIndicesToSelect<T>(
            BaseVerticalCollectionView listView,
            List<T> entriesToSelect,
            Func<int> getDefaultRow,
            Func<T, string> getRowKey)
            where T : class
        {
            List<int> result = FindRowIndices(listView, entriesToSelect, getRowKey);

            if (result.Count > 0)
                return result;

            return GetDefaultRowIndices(getDefaultRow(), listView.itemsSource.Count);
        }

        internal static void SetSelectedRows<T>(
            BaseVerticalCollectionView listView,
            List<int> indices,
            List<T> previousSelectedRows,
            Func<T, string> getRowKey)
            where T : class
        {
            if (indices.Count == 0)
                return;

            if (IsSameSelection(listView, indices, previousSelectedRows, getRowKey))
                listView.SetSelectionWithoutNotify(indices);
            else
                listView.SetSelection(indices);

            listView.ScrollToItem(indices[0]);
        }

        internal static List<int> FindRowIndices<T>(
            BaseVerticalCollectionView listView,
            List<T> entries,
            Func<T, string> getRowKey)
            where T : class
        {
            List<int> result = new List<int>();

            if (entries.Count == 0)
                return result;

            HashSet<string> entryKeys = GetRowKeys(entries, getRowKey);

            for (int i = 0; i < listView.itemsSource.Count; i++)
            {
                if (entryKeys.Remove(getRowKey((T)listView.itemsSource[i])))
                    result.Add(i);
            }

            return result;
        }

        internal static bool ContainsAnyRow<T>(
            IList<T> entries,
            List<T> rows,
            Func<T, string> getRowKey)
            where T : class
        {
            if (rows.Count == 0)
                return false;

            HashSet<string> rowKeys = GetRowKeys(rows, getRowKey);

            foreach (T entry in entries)
            {
                if (rowKeys.Contains(getRowKey(entry)))
                    return true;
            }

            return false;
        }

        static List<int> GetDefaultRowIndices(int defaultRow, int rowsCount)
        {
            List<int> result = new List<int>();

            if (defaultRow == -1 || rowsCount == 0)
                return result;

            result.Add(Math.Min(defaultRow, rowsCount - 1));
            return result;
        }

        static bool IsSameSelection<T>(
            BaseVerticalCollectionView listView,
            List<int> indices,
            List<T> rows,
            Func<T, string> getRowKey)
            where T : class
        {
            if (indices.Count != rows.Count)
                return false;

            HashSet<string> rowKeys = GetRowKeys(rows, getRowKey);

            foreach (int index in indices)
            {
                if (!rowKeys.Contains(getRowKey((T)listView.itemsSource[index])))
                    return false;
            }

            return true;
        }

        static HashSet<string> GetRowKeys<T>(IEnumerable<T> rows, Func<T, string> getRowKey)
        {
            HashSet<string> result = new HashSet<string>();

            foreach (T row in rows)
                result.Add(getRowKey(row));

            return result;
        }
    }
}
