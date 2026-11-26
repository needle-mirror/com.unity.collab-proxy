using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Unity.PlasticSCM.Editor.UI;

namespace Unity.PlasticSCM.Editor
{
    internal class SidebarItem : VisualElement
    {
        internal Label Label { get { return mLabel; } }
        internal Label CountBadge { get { return mCountBadge; } }

        internal SidebarItem()
        {
            BuildComponents();
        }

        internal void Update(Texture icon, string text)
        {
            mIcon.image = icon;
            mLabel.text = text;
        }

        internal void UpdateCountBadge(int count)
        {
            mCountBadge.text = count.ToString();
            mCountBadge.style.display = count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void BuildComponents()
        {
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;
            style.height = EditorGUIUtility.singleLineHeight;
            style.paddingLeft = LEFT_MARGIN;

            mIcon = new Image();
            mIcon.style.width = ICON_SIZE;
            mIcon.style.height = ICON_SIZE;
            mIcon.style.flexShrink = 0;
            mIcon.style.marginRight = ICON_MARGIN;

            GUIStyle labelStyle = UnityStyles.ControlLabel;

            mLabel = new Label();
            mLabel.style.flexGrow = 1;
            mLabel.style.flexShrink = 1;
            mLabel.style.minWidth = 0;
            mLabel.style.overflow = Overflow.Hidden;
            mLabel.style.whiteSpace = WhiteSpace.NoWrap;
            mLabel.style.marginLeft = 0;
            mLabel.style.marginRight = 0;
            mLabel.style.paddingLeft = labelStyle.padding.left;
            mLabel.style.paddingRight = labelStyle.padding.right;
            mLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
            mLabel.style.color = UnityStyles.Colors.SidebarLabel;

            mCountBadge = BuildCountBadge();
            mCountBadge.style.display = DisplayStyle.None;

            Add(mIcon);
            Add(mLabel);
            Add(mCountBadge);
        }

        static Label BuildCountBadge()
        {
            GUIStyle badgeStyle = UnityStyles.CountBadge;

            Label result = new Label();
            result.style.flexShrink = 0;
            result.style.height = badgeStyle.fixedHeight;
            result.style.marginLeft = COUNT_BADGE_MARGIN;
            result.style.marginRight = RIGHT_MARGIN;
            result.style.paddingLeft = badgeStyle.padding.left;
            result.style.paddingRight = badgeStyle.padding.right;
            result.style.paddingTop = 0;
            result.style.paddingBottom = 0;
            result.style.fontSize = badgeStyle.fontSize;
            result.style.color = badgeStyle.normal.textColor;
            result.style.unityTextAlign = TextAnchor.MiddleCenter;
            result.style.backgroundColor = UnityStyles.Colors.CountBadgeBackground;

            float cornerRadius = badgeStyle.fixedHeight / 2;
            result.style.borderTopLeftRadius = cornerRadius;
            result.style.borderTopRightRadius = cornerRadius;
            result.style.borderBottomLeftRadius = cornerRadius;
            result.style.borderBottomRightRadius = cornerRadius;
            return result;
        }

        Image mIcon;
        Label mLabel;
        Label mCountBadge;

        internal const int LEFT_MARGIN = 15;
        internal const int ICON_SIZE = 16;
        internal const int ICON_MARGIN = 4;
        internal const int RIGHT_MARGIN = 5;
        internal const int COUNT_BADGE_MARGIN = 4;
    }
}
