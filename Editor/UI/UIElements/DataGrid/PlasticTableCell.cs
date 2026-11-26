using UnityEngine;

namespace Unity.PlasticSCM.Editor.UI.UIElements.DataGrid
{
    internal class PlasticTableCell
    {
        internal enum Alignment
        {
            Left,
            Center,
            Right
        }

        internal enum TextTrimming
        {
            None,
            Path
        }

        internal enum StyleType
        {
            Normal,
            Lighter,
            Description,
            Bold
        }

        internal enum ColorType
        {
            Regular,
            Green,
            Red,
            Disabled
        }

        internal string MainText;
        internal string Tooltip;
        internal Texture Icon;
        internal float IconSize;
        internal string IconTooltip;
        internal Texture OverlayIcon;
        internal Alignment TextAlignment;
        internal TextTrimming Trimming;
        internal StyleType MainStyle;
        internal ColorType MainColor;
        internal string SecondaryText;
        internal StyleType SecondaryStyle;
        internal ColorType SecondaryColor;
        internal Texture BadgeIcon;
        internal string BadgeText;
        internal Color BadgeColor;
        internal float BadgeWidth;
    }
}
