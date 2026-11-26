using System.Collections.Generic;

using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.UI.UIElements.DataGrid
{
    internal static class DataGridOperations
    {
        internal static int GetSelectedRowsCount(BaseVerticalCollectionView view)
        {
            int result = 0;

            foreach (int index in view.selectedIndices)
                result++;

            return result;
        }

        internal static int GetFirstSelectedRow(BaseVerticalCollectionView view)
        {
            foreach (int index in view.selectedIndices)
                return index;

            return -1;
        }

        internal static T GetFirstSelectedNode<T>(BaseVerticalCollectionView view)
            where T : class
        {
            foreach (object selectedItem in view.selectedItems)
            {
                T node = selectedItem as T;

                if (node != null)
                    return node;
            }

            return null;
        }

        internal static List<T> GetSelectedNodes<T>(BaseVerticalCollectionView view)
            where T : class
        {
            List<T> result = new List<T>();

            foreach (object selectedItem in view.selectedItems)
            {
                T node = selectedItem as T;

                if (node != null)
                    result.Add(node);
            }

            return result;
        }
    }
}
