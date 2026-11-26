using System;

using UnityEngine;
using UnityEngine.UIElements;

using Unity.PlasticSCM.Editor.UI;

namespace Unity.PlasticSCM.Editor.Toolbar.PopupWindow
{
    internal class MenuItemPanel : VisualElement
    {
        internal const int HEIGHT = 26;

        internal Image Icon { get { return mIcon; } }
        internal Label TextLabel { get { return mTextLabel; } }
        internal Label ShortcutLabel { get { return mShortcutLabel; } }

        internal MenuItemPanel(
            string text,
            Texture icon,
            string shortcut,
            Action clickAction)
        {
            mClickAction = clickAction;

            BuildComponents(
                text,
                icon,
                shortcut,
                out mIcon,
                out mTextLabel,
                out mShortcutLabel);
        }

        internal void RegisterEvents()
        {
            RegisterCallback<ClickEvent>(OnClicked);
            RegisterCallback<PointerEnterEvent>(OnPointerEnter);
            RegisterCallback<PointerLeaveEvent>(OnPointerLeave);
        }

        internal void UnRegisterEvents()
        {
            UnregisterCallback<ClickEvent>(OnClicked);
            UnregisterCallback<PointerEnterEvent>(OnPointerEnter);
            UnregisterCallback<PointerLeaveEvent>(OnPointerLeave);
        }

        void OnClicked(ClickEvent e)
        {
            if (e.button != (int)MouseButton.LeftMouse)
                return;

            mClickAction();
        }

        void OnPointerEnter(PointerEnterEvent e)
        {
            SetHovered(true);
        }

        void OnPointerLeave(PointerLeaveEvent e)
        {
            SetHovered(false);
        }

        void SetHovered(bool bIsHovered)
        {
            style.backgroundColor = bIsHovered ?
                new StyleColor(UnityStyles.Colors.PopupItemHoverBackground) :
                new StyleColor(StyleKeyword.Null);

            mTextLabel.style.color = bIsHovered ?
                UnityStyles.Colors.LineSelectionText :
                UnityStyles.Colors.DefaultText;

            if (mShortcutLabel == null)
                return;

            mShortcutLabel.style.color = bIsHovered ?
                UnityStyles.Colors.LineSelectionText :
                GetShortcutColor();
        }

        void BuildComponents(
            string text,
            Texture icon,
            string shortcut,
            out Image iconImage,
            out Label textLabel,
            out Label shortcutLabel)
        {
            iconImage = null;
            shortcutLabel = null;

            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;
            style.height = HEIGHT;
            style.flexShrink = 0;

            if (icon != null)
            {
                iconImage = new Image();
                iconImage.image = icon;
                iconImage.pickingMode = PickingMode.Ignore;
                iconImage.style.width = ICON_SIZE;
                iconImage.style.height = ICON_SIZE;
                iconImage.style.flexShrink = 0;
                iconImage.style.marginLeft = PADDING;
                Add(iconImage);
            }

            textLabel = CreateLabel(text, UnityStyles.Colors.DefaultText);
            textLabel.style.flexGrow = 1;
            textLabel.style.flexShrink = 1;
            textLabel.style.minWidth = 0;
            textLabel.style.paddingLeft = icon != null ? ICON_TEXT_SPACING : PADDING;
            Add(textLabel);

            if (string.IsNullOrEmpty(shortcut))
                return;

            shortcutLabel = CreateLabel(shortcut, GetShortcutColor());
            shortcutLabel.style.flexShrink = 0;
            shortcutLabel.style.unityTextAlign = TextAnchor.MiddleRight;
            shortcutLabel.style.paddingLeft = PADDING;
            shortcutLabel.style.paddingRight = PADDING;
            Add(shortcutLabel);
        }

        static Label CreateLabel(string text, Color color)
        {
            Label result = new Label(text);
            result.pickingMode = PickingMode.Ignore;
            result.style.color = color;
            result.style.unityTextAlign = TextAnchor.MiddleLeft;
            result.style.whiteSpace = WhiteSpace.NoWrap;
            result.style.overflow = Overflow.Hidden;
            result.style.textOverflow = TextOverflow.Ellipsis;
            result.style.marginLeft = 0;
            result.style.marginRight = 0;
            result.style.paddingRight = 0;
            return result;
        }

        static Color GetShortcutColor()
        {
            Color result = UnityStyles.Colors.DefaultText;
            result.a = SHORTCUT_ALPHA;
            return result;
        }

        readonly Image mIcon;
        readonly Label mTextLabel;
        readonly Label mShortcutLabel;

        readonly Action mClickAction;

        const int ICON_SIZE = 16;
        const int PADDING = 8;
        const int ICON_TEXT_SPACING = 2;
        const float SHORTCUT_ALPHA = 0.6f;
    }
}
