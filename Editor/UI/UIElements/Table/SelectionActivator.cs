using System;
using System.Collections.Generic;

using PlasticGui;
using PlasticGui.WorkspaceWindow;

namespace Unity.PlasticSCM.Editor.UI.UIElements.Table
{
    internal class SelectionActivator<T> where T : class
    {
        internal SelectionActivator(
            CheckedStateManager<T> checkedStateManager,
            Func<T, string> getNodeNameFunc,
            Func<List<T>> getSelectedRowsFunc,
            Func<IList<T>> getRowsFunc,
            Action<T> selectOnlyRowAction,
            Action refreshAction)
        {
            mCheckedStateManager = checkedStateManager;
            mGetSelectedRowsFunc = getSelectedRowsFunc;
            mGetRowsFunc = getRowsFunc;
            mSelectOnlyRowAction = selectOnlyRowAction;
            mRefreshAction = refreshAction;

            if (getNodeNameFunc != null)
                mFindMetaPairFunc = BuildMetaPairFinderFunction.ForTable(getNodeNameFunc);
        }

        internal void OnSelectionActivated(T row)
        {
            SelectOnlyRowIfOutsideSelection(row);

            bool isChecked = !mCheckedStateManager.GetCheckedValue(row);

            foreach (T selectedRow in mGetSelectedRowsFunc())
                SetCheckedValue(selectedRow, isChecked);

            mRefreshAction();
        }

        internal void SetCheckBoxStates(IEnumerable<T> rows, bool isChecked)
        {
            foreach (T row in rows)
                mCheckedStateManager.Update(row, isChecked);

            mRefreshAction();
        }

        internal void OnCheckUncheckAllStateChanged(bool isChecked)
        {
            SetCheckBoxStates(mGetRowsFunc(), isChecked);
        }

        internal bool GetCheckUncheckAllState()
        {
            IList<T> rows = mGetRowsFunc();

            if (rows.Count == 0)
                return false;

            foreach (T row in rows)
            {
                if (!mCheckedStateManager.GetCheckedValue(row))
                    return false;
            }

            return true;
        }

        void SetCheckedValue(T row, bool isChecked)
        {
            mCheckedStateManager.Update(row, isChecked);

            if (mFindMetaPairFunc == null)
                return;

            T metaPair = mFindMetaPairFunc(mGetRowsFunc(), row);

            if (metaPair == null)
                return;

            mCheckedStateManager.Update(metaPair, isChecked);
        }

        void SelectOnlyRowIfOutsideSelection(T row)
        {
            if (mGetSelectedRowsFunc().Contains(row))
                return;

            mSelectOnlyRowAction(row);
        }

        readonly CheckedStateManager<T> mCheckedStateManager;
        readonly Func<IEnumerable<T>, T, T> mFindMetaPairFunc;
        readonly Func<List<T>> mGetSelectedRowsFunc;
        readonly Func<IList<T>> mGetRowsFunc;
        readonly Action<T> mSelectOnlyRowAction;
        readonly Action mRefreshAction;
    }
}
