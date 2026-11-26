using UnityEditor.UIElements;
using UnityEngine.UIElements;

using PlasticGui;

namespace Unity.PlasticSCM.Editor.UI.UIElements.Table
{
    internal class FilterEntry<T>
        where T : class
    {
        internal ToolbarSearchField SearchField { get { return mSearchField; } }

        internal FilterEntry(
            PlasticTable<T> table,
            VisualElement keyDownEventListener,
            bool bIsFilterDelayed = true)
        {
            mTable = table;
            mKeyDownEventListener = keyDownEventListener;
            mbIsFilterDelayed = bIsFilterDelayed;

            mRunner = new DelayedActionBySecondsRunner(
                ApplyFilter, UnityConstants.SEARCH_DELAYED_INPUT_ACTION_INTERVAL);

            mSearchField = ControlBuilder.Toolbar.CreateSearchField();
            mSearchField.style.width = UnityConstants.TOOLBAR_SEARCH_FIELD_WIDTH;
        }

        internal string GetText()
        {
            return mSearchField.value;
        }

        internal void RegisterEvents()
        {
            mSearchField.RegisterValueChangedCallback(SearchField_OnValueChanged);
            mSearchField.RegisterCallback<KeyDownEvent>(
                SearchField_OnKeyDown, TrickleDown.TrickleDown);
            mKeyDownEventListener.RegisterCallback<KeyDownEvent>(Control_KeyDown);
        }

        internal void UnRegisterEvents()
        {
            mSearchField.UnregisterValueChangedCallback(SearchField_OnValueChanged);
            mSearchField.UnregisterCallback<KeyDownEvent>(
                SearchField_OnKeyDown, TrickleDown.TrickleDown);
            mKeyDownEventListener.UnregisterCallback<KeyDownEvent>(Control_KeyDown);
        }

        void ApplyFilter()
        {
            ((IFilterableTable)mTable).ApplyFilter(new Filter(GetText()));
        }

        void SearchField_OnValueChanged(ChangeEvent<string> evt)
        {
            if (!mbIsFilterDelayed)
            {
                ApplyFilter();
                return;
            }

            mRunner.Run();
        }

        void SearchField_OnKeyDown(KeyDownEvent evt)
        {
            ToolbarSearchFieldKeys.OnSearchFieldKeyDown(
                evt, mSearchField, SearchField_OnDownOrUpArrowKeyPressed);
        }

        void Control_KeyDown(KeyDownEvent evt)
        {
            ToolbarSearchFieldKeys.OnContentKeyDown(evt, mSearchField);
        }

        void SearchField_OnDownOrUpArrowKeyPressed()
        {
            mTable.FocusTable();

            if (mTable.GetSelectedRowsCount() > 0)
                return;

            mTable.SelectFirstRow();
        }

        readonly ToolbarSearchField mSearchField;
        readonly DelayedActionBySecondsRunner mRunner;
        readonly PlasticTable<T> mTable;
        readonly VisualElement mKeyDownEventListener;
        readonly bool mbIsFilterDelayed;
    }
}
