using System.Collections.Generic;

using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.UI.Markdown
{
    internal class MarkdownTooltipContent : VisualElement
    {
        internal MarkdownTooltipContent()
        {
            BuildComponents();
        }

        internal void ShowBlocks(List<MarkdownBlock> blocks)
        {
            mPreview.ShowBlocks(blocks);
        }

        internal void OnDisable()
        {
            mPreview.OnDisable();
        }

        void BuildComponents()
        {
            mPreview = new MarkdownPreview();
            mPreview.style.maxWidth = MAX_WIDTH;
            mPreview.style.maxHeight = MAX_HEIGHT;

            style.paddingLeft = PADDING;
            style.paddingRight = PADDING;
            style.paddingTop = PADDING;
            style.paddingBottom = PADDING;
            style.borderLeftWidth = BORDER_WIDTH;
            style.borderRightWidth = BORDER_WIDTH;
            style.borderTopWidth = BORDER_WIDTH;
            style.borderBottomWidth = BORDER_WIDTH;
            style.borderLeftColor = UnityStyles.Colors.BarBorder;
            style.borderRightColor = UnityStyles.Colors.BarBorder;
            style.borderTopColor = UnityStyles.Colors.BarBorder;
            style.borderBottomColor = UnityStyles.Colors.BarBorder;
            Add(mPreview);
        }

        MarkdownPreview mPreview;

        internal const float MAX_WIDTH = 480;
        internal const float MAX_HEIGHT = 360;
        internal const float PADDING = 12;
        internal const float BORDER_WIDTH = 1;
    }
}
