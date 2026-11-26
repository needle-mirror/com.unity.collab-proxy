using UnityEngine;
using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.UI.UIElements
{
    internal class BadgePanel : VisualElement
    {
        internal Image Icon { get { return mIcon; } }
        internal Label TextLabel { get { return mTextLabel; } }

        internal BadgePanel()
        {
            BuildComponents(out mIcon, out mTextLabel);
        }

        internal void SetData(Texture icon, string text, Color color)
        {
            mIcon.image = icon;
            mIcon.SetVisible(icon != null);

            mTextLabel.text = text;
            this.SetVisible(!string.IsNullOrEmpty(text));

            RefreshColors(color);
        }

        internal float MeasureWidth(Texture icon, string text)
        {
            Vector2 textSize = mTextLabel.MeasureTextSize(
                text, 0, MeasureMode.Undefined, 0, MeasureMode.Undefined);

            if (float.IsNaN(textSize.x))
                return 0;

            float iconWidth = icon != null ? ICON_SIZE + ICON_MARGIN_RIGHT : 0;

            return iconWidth + textSize.x + 2 * (HORIZONTAL_PADDING + BORDER_WIDTH);
        }

        void RefreshColors(Color color)
        {
            style.borderTopColor = color;
            style.borderBottomColor = color;
            style.borderLeftColor = color;
            style.borderRightColor = color;
            mTextLabel.style.color = color;
        }

        void BuildComponents(out Image icon, out Label textLabel)
        {
            style.flexDirection = FlexDirection.Row;
            style.flexShrink = 0;
            style.alignItems = Align.Center;
            style.alignSelf = Align.Center;
            style.height = HEIGHT;
            style.paddingLeft = HORIZONTAL_PADDING;
            style.paddingRight = HORIZONTAL_PADDING;
            style.borderTopWidth = BORDER_WIDTH;
            style.borderBottomWidth = BORDER_WIDTH;
            style.borderLeftWidth = BORDER_WIDTH;
            style.borderRightWidth = BORDER_WIDTH;
            style.borderTopLeftRadius = CORNER_RADIUS;
            style.borderTopRightRadius = CORNER_RADIUS;
            style.borderBottomLeftRadius = CORNER_RADIUS;
            style.borderBottomRightRadius = CORNER_RADIUS;
            this.SetVisible(false);

            icon = new Image();
            icon.scaleMode = ScaleMode.ScaleToFit;
            icon.style.width = ICON_SIZE;
            icon.style.height = ICON_SIZE;
            icon.style.flexShrink = 0;
            icon.style.marginRight = ICON_MARGIN_RIGHT;
            icon.SetVisible(false);

            textLabel = new Label();
            textLabel.style.fontSize = FONT_SIZE;
            textLabel.style.flexGrow = 1;
            textLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            textLabel.style.paddingLeft = 0;
            textLabel.style.paddingRight = 0;
            textLabel.style.marginLeft = 0;
            textLabel.style.marginRight = 0;
            textLabel.style.paddingTop = 0;
            textLabel.style.paddingBottom = 0;
            textLabel.style.marginTop = 0;
            textLabel.style.marginBottom = 0;

            Add(icon);
            Add(textLabel);
        }

        readonly Image mIcon;
        readonly Label mTextLabel;

        const float HEIGHT = 16;
        const float FONT_SIZE = 11;
        const float BORDER_WIDTH = 1;
        const float CORNER_RADIUS = 3;
        const float HORIZONTAL_PADDING = 4;
        const float ICON_SIZE = 12;
        const float ICON_MARGIN_RIGHT = 3;
    }
}
