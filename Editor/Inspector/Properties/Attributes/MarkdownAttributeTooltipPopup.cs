using UnityEngine;
using UnityEngine.UIElements;

using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Markdown;
using Unity.PlasticSCM.Editor.UI.Markdown.Parser;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Inspector.Properties.Attributes
{
    internal class MarkdownAttributeTooltipPopup
    {
        internal bool IsOpen { get { return mTooltipPopup.IsOpen; } }

        internal MarkdownAttributeTooltipPopup(VisualElement host)
        {
            mHost = host;
            mContent = new MarkdownTooltipContent();
            mContent.style.backgroundColor = UnityStyles.Colors.InspectorHeaderBackground;

            mTooltipPopup = new TooltipPopup(
                host,
                mContent,
                TooltipPopup.PlacementMode.Pointer,
                UpdateContentIfAny);
        }

        internal void UpdateValue(string value)
        {
            mValue = value;
        }

        internal void OnTextPointerEntered(Vector2 pointerPosition)
        {
            mTooltipPopup.OnAnchorPointerEntered(mHost, null, pointerPosition);
        }

        internal void OnTextPointerLeft()
        {
            mTooltipPopup.OnAnchorPointerLeft();
        }

        internal void Close()
        {
            mTooltipPopup.Close();
        }

        internal void Dispose()
        {
            mTooltipPopup.Dispose();
            mContent.OnDisable();
        }

        bool UpdateContentIfAny()
        {
            mContent.ShowBlocks(ParseMarkdown.Blocks(mValue));
            return true;
        }

        string mValue;

        readonly VisualElement mHost;
        readonly MarkdownTooltipContent mContent;
        readonly TooltipPopup mTooltipPopup;
    }
}
