using System.Collections.Generic;

using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.UI.UIElements.DataGrid
{
    internal class SelectedRowHighlight
    {
        internal SelectedRowHighlight(BaseVerticalCollectionView view)
        {
            mView = view;
        }

        internal bool IsRowHighlighted(int index)
        {
            if (!HasFocus())
                return false;

            foreach (int selectedIndex in mView.selectedIndices)
            {
                if (selectedIndex == index)
                    return true;
            }

            return false;
        }

        internal void Refresh()
        {
            bool bHasFocus = HasFocus();

            mView.Query(className: BaseVerticalCollectionView.itemUssClassName).ForEach(row =>
            {
                PlasticTableCellBuilder.UpdateCellLabelColors(
                    row,
                    bHasFocus && row.ClassListContains(
                        BaseVerticalCollectionView.itemSelectedVariantUssClassName));
            });
        }

        internal void RegisterEvents()
        {
            mView.RegisterCallback<FocusInEvent>(OnFocusIn);
            mView.RegisterCallback<FocusOutEvent>(OnFocusOut);
            mView.selectedIndicesChanged += OnSelectedIndicesChanged;
        }

        internal void UnRegisterEvents()
        {
            mView.UnregisterCallback<FocusInEvent>(OnFocusIn);
            mView.UnregisterCallback<FocusOutEvent>(OnFocusOut);
            mView.selectedIndicesChanged -= OnSelectedIndicesChanged;
        }

        void OnFocusIn(FocusInEvent evt)
        {
            mView.schedule.Execute(Refresh);
        }

        void OnFocusOut(FocusOutEvent evt)
        {
            mView.schedule.Execute(Refresh);
        }

        void OnSelectedIndicesChanged(IEnumerable<int> selectedIndices)
        {
            Refresh();
        }

        bool HasFocus()
        {
            return mView.focusController != null &&
                mView.focusController.focusedElement == mView;
        }

        readonly BaseVerticalCollectionView mView;
    }
}
