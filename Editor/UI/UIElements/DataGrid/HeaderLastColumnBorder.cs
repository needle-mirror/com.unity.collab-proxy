using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.UI.UIElements.DataGrid
{
    internal class HeaderLastColumnBorder
    {
        internal HeaderLastColumnBorder(BaseVerticalCollectionView view)
        {
            mView = view;
        }

        internal void RegisterEvents()
        {
            mView.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        }

        internal void UnRegisterEvents()
        {
            mView.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);

            foreach (VisualElement headerColumn in GetHeaderColumns(mView))
                headerColumn.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        }

        void OnGeometryChanged(GeometryChangedEvent evt)
        {
            VisualElement lastColumn = null;

            foreach (VisualElement headerColumn in GetHeaderColumns(mView))
            {
                headerColumn.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);

                if (headerColumn.resolvedStyle.display == DisplayStyle.None)
                    continue;

                if (lastColumn == null || headerColumn.layout.x > lastColumn.layout.x)
                    lastColumn = headerColumn;
            }

            foreach (VisualElement headerColumn in GetHeaderColumns(mView))
                SetRightBorder(headerColumn, headerColumn != lastColumn);
        }

        static UQueryState<VisualElement> GetHeaderColumns(VisualElement view)
        {
            return view.Query(className: HEADER_COLUMN_CLASS_NAME).Build();
        }

        static void SetRightBorder(VisualElement headerColumn, bool bIsVisible)
        {
            StyleFloat borderRightWidth = bIsVisible ?
                new StyleFloat(StyleKeyword.Null) :
                new StyleFloat(0f);

            if (headerColumn.style.borderRightWidth == borderRightWidth)
                return;

            headerColumn.style.borderRightWidth = borderRightWidth;
        }

        readonly BaseVerticalCollectionView mView;

        const string HEADER_COLUMN_CLASS_NAME = "unity-multi-column-header__column";
    }
}
