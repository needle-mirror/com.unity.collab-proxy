using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.UI.UIElements.DataGrid
{
    internal class HeaderTitleAlignment
    {
        internal HeaderTitleAlignment(BaseVerticalCollectionView view)
        {
            mView = view;
        }

        internal void AlignCell(VisualElement cell)
        {
            cell.style.paddingLeft = mbColumnHeadersVisible ? mHeaderTitleOffset : 0;
        }

        internal void SetColumnHeadersVisible(bool bVisible)
        {
            mbColumnHeadersVisible = bVisible;
        }

        internal void RegisterEvents()
        {
            mView.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        }

        internal void UnRegisterEvents()
        {
            mView.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);

            VisualElement headerContainer = GetHeaderContainer(mView);

            if (headerContainer != null)
                headerContainer.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        }

        void OnGeometryChanged(GeometryChangedEvent evt)
        {
            VisualElement headerContainer = GetHeaderContainer(mView);

            if (headerContainer != null)
                headerContainer.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);

            float headerTitleOffset;

            if (!TryGetHeaderTitleOffset(mView, out headerTitleOffset))
                return;

            if (headerTitleOffset == mHeaderTitleOffset)
                return;

            mHeaderTitleOffset = headerTitleOffset;

            mView.RefreshItems();
        }

        static bool TryGetHeaderTitleOffset(VisualElement view, out float offset)
        {
            offset = 0;

            VisualElement headerContainer = GetHeaderContainer(view);

            if (headerContainer == null ||
                headerContainer.resolvedStyle.height == 0)
                return false;

            foreach (VisualElement headerColumn in view.Query(
                         className: HEADER_COLUMN_CLASS_NAME).Build())
            {
                if (headerColumn.resolvedStyle.display == DisplayStyle.None)
                    continue;

                Label title = headerColumn.Q<Label>(className: HEADER_COLUMN_TITLE_CLASS_NAME);

                if (title == null)
                    continue;

                float titleOffset = title.worldBound.xMin - headerColumn.worldBound.xMin;

                if (float.IsNaN(titleOffset))
                    continue;

                offset = titleOffset;
                return true;
            }

            return false;
        }

        static VisualElement GetHeaderContainer(VisualElement view)
        {
            return view.Q(className: MultiColumnController.headerContainerUssClassName);
        }

        float mHeaderTitleOffset = DEFAULT_HEADER_TITLE_OFFSET;
        bool mbColumnHeadersVisible = true;

        readonly BaseVerticalCollectionView mView;

        const int DEFAULT_HEADER_TITLE_OFFSET = 6;

        const string HEADER_COLUMN_CLASS_NAME = "unity-multi-column-header__column";
        const string HEADER_COLUMN_TITLE_CLASS_NAME = "unity-multi-column-header__column__title";
    }
}
