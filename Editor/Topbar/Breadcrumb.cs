using System;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using PlasticGui;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Topbar
{
    internal class Breadcrumb : VisualElement
    {
        internal Image Icon { get { return mIcon; } }
        internal Label Text { get { return mText; } }
        internal VisualElement Background { get { return mBackground; } }
        internal VisualElement Arrow { get { return mArrow; } }

        internal Breadcrumb()
        {
            CreateGUI();

            RegisterTextEvents();
        }

        internal void OnEnable()
        {
            RegisterTextEvents();
        }

        internal void OnDisable()
        {
            UnRegisterTextEvents();
        }

        internal void SetWorkingObject(
            string workingObjectType,
            string workingObjectName,
            string workingObjectFullSpec)
        {
            mWorkingObjectFullSpec = workingObjectFullSpec;

            mIcon.image = GetWorkingObjectIcon(workingObjectType);
            mText.text = workingObjectName;

            UpdateTooltip();

            this.SetVisible(!string.IsNullOrEmpty(workingObjectName));
        }

        internal void SetComment(string workingObjectComment)
        {
            mWorkingObjectComment = workingObjectComment;

            UpdateTooltip();
        }

        void RegisterTextEvents()
        {
            mText.AddManipulator(mCopyMenuManipulator);
        }

        void UnRegisterTextEvents()
        {
            mText.RemoveManipulator(mCopyMenuManipulator);
        }

        void Text_ContextualMenuPopulate(ContextualMenuPopulateEvent evt)
        {
            evt.menu.AppendAction(
                PlasticLocalization.Name.Copy.GetString(),
                action => EditorGUIUtility.systemCopyBuffer = mWorkingObjectFullSpec);
        }

        void Arrow_GenerateVisualContent(MeshGenerationContext context)
        {
            Rect rect = mArrow.contentRect;

            Vector2 topLeft = new Vector2(rect.xMin, rect.yMin);
            Vector2 bottomLeft = new Vector2(rect.xMin, rect.yMax);
            Vector2 middleRight = new Vector2(rect.xMax, rect.center.y);

            Painter2D painter = context.painter2D;

            painter.strokeColor = UnityStyles.Colors.BarBorder;
            painter.lineWidth = ARROW_LINE_WIDTH;
            painter.BeginPath();
            painter.MoveTo(topLeft);
            painter.LineTo(middleRight);
            painter.LineTo(bottomLeft);
            painter.Stroke();
        }

        void UpdateTooltip()
        {
            string tooltip = mWorkingObjectFullSpec;

            if (!string.IsNullOrEmpty(mWorkingObjectComment))
                tooltip += Environment.NewLine + mWorkingObjectComment;

            mText.tooltip = tooltip;
        }

        void CreateGUI()
        {
            style.flexDirection = FlexDirection.Row;
            style.flexShrink = 0;

            mIcon = new Image();
            mIcon.scaleMode = ScaleMode.ScaleToFit;
            mIcon.style.width = UnityConstants.STATUS_BAR_ICON_SIZE;
            mIcon.style.height = UnityConstants.STATUS_BAR_ICON_SIZE;
            mIcon.style.flexShrink = 0;

            mText = new Label();
            mText.style.marginLeft = TEXT_LEFT_MARGIN;
            mText.style.marginRight = 0;
            mText.style.paddingLeft = 0;
            mText.style.paddingRight = 0;
            mText.style.marginBottom = TEXT_BOTTOM_MARGIN;
            mText.style.unityTextAlign = TextAnchor.MiddleLeft;
            mText.style.color = UnityStyles.Colors.TreeLabel;

            mCopyMenuManipulator = new ContextualMenuManipulator(Text_ContextualMenuPopulate);

            mBackground = EntriesPacker.CreateHPanel(mIcon, mText);
            mBackground.style.alignItems = Align.Center;
            mBackground.style.paddingLeft = LEFT_PADDING;
            mBackground.style.paddingRight = RIGHT_PADDING;
            mBackground.style.backgroundColor = UnityStyles.Colors.ToolbarBackground;

            mArrow = new VisualElement();
            mArrow.style.width = ARROW_WIDTH;
            mArrow.style.flexShrink = 0;
            mArrow.generateVisualContent += Arrow_GenerateVisualContent;

            Add(mBackground);
            Add(mArrow);

            this.SetVisible(false);
        }

        static Texture GetWorkingObjectIcon(string workingObjectType)
        {
            if (workingObjectType == PlasticLocalization.Name.Changeset.GetString())
                return Images.GetChangesetsIcon();

            if (workingObjectType == PlasticLocalization.Name.Label.GetString())
                return Images.GetLabelIcon();

            return Images.GetBranchIcon();
        }

        string mWorkingObjectFullSpec;
        string mWorkingObjectComment;

        Image mIcon;
        Label mText;
        ContextualMenuManipulator mCopyMenuManipulator;
        VisualElement mBackground;
        VisualElement mArrow;

        const int LEFT_PADDING = 6;
        const int RIGHT_PADDING = 6;
        const int TEXT_LEFT_MARGIN = 3;
        const int TEXT_BOTTOM_MARGIN = 1;
        const int ARROW_WIDTH = 10;
        const float ARROW_LINE_WIDTH = 1.5f;
    }
}
