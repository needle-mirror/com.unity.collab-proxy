using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.UI.UIElements.DataGrid
{
    internal class StripedRowsBackground : VisualElement
    {
        internal StripedRowsBackground(BaseVerticalCollectionView collectionView)
        {
            mCollectionView = collectionView;
            mScrollView = collectionView.Q<ScrollView>();

            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0;
            style.top = 0;
            style.right = 0;
            style.bottom = 0;

            mScrollView.contentViewport.Insert(0, this);
        }

        internal void RegisterEvents()
        {
            generateVisualContent += OnGenerateVisualContent;
            mScrollView.verticalScroller.valueChanged += OnVerticalScrollerValueChanged;
        }

        internal void UnRegisterEvents()
        {
            generateVisualContent -= OnGenerateVisualContent;
            mScrollView.verticalScroller.valueChanged -= OnVerticalScrollerValueChanged;
        }

        internal static void CalculateStripeRects(
            float width,
            float height,
            float rowHeight,
            float scrollOffset,
            List<Rect> stripeRects)
        {
            stripeRects.Clear();

            if (rowHeight <= 0)
                return;

            int firstRow = Mathf.FloorToInt(scrollOffset / rowHeight);

            for (int row = firstRow; row * rowHeight - scrollOffset < height; row++)
            {
                if (row % 2 != 0)
                    continue;

                stripeRects.Add(new Rect(0, row * rowHeight - scrollOffset, width, rowHeight));
            }
        }

        void OnVerticalScrollerValueChanged(float value)
        {
            MarkDirtyRepaint();
        }

        void OnGenerateVisualContent(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            painter.fillColor = UnityStyles.Colors.TreeViewAlternateRowBackground;

            CalculateStripeRects(
                contentRect.width,
                contentRect.height,
                mCollectionView.fixedItemHeight,
                mScrollView.scrollOffset.y,
                mStripeRects);

            foreach (Rect stripe in mStripeRects)
            {
                painter.BeginPath();
                painter.MoveTo(new Vector2(stripe.xMin, stripe.yMin));
                painter.LineTo(new Vector2(stripe.xMax, stripe.yMin));
                painter.LineTo(new Vector2(stripe.xMax, stripe.yMax));
                painter.LineTo(new Vector2(stripe.xMin, stripe.yMax));
                painter.ClosePath();
                painter.Fill();
            }
        }

        readonly List<Rect> mStripeRects = new List<Rect>();
        readonly BaseVerticalCollectionView mCollectionView;
        readonly ScrollView mScrollView;
    }
}
