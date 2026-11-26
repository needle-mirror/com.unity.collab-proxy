using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Common;
using PlasticGui;

namespace Unity.PlasticSCM.Editor.UI.UIElements
{
    internal class EmptyStateMessagePanel : VisualElement
    {
        internal string Text { get { return mText; } }
        internal Button ResetFiltersButton { get { return mResetFiltersButton; } }
        internal Button PrimaryActionButton { get { return mPrimaryActionButton; } }
        internal Image OkIcon { get { return mOkIcon; } }
        internal IList<Button> Links { get { return mLinks; } }
        internal Button ImageActionButton { get { return mImageActionButton; } }
        internal Button ExplanationLinkButton { get { return mExplanationLinkButton; } }

        internal EmptyStateMessagePanel()
            : this(null)
        {
        }

        internal EmptyStateMessagePanel(Action resetFiltersAction)
        {
            mOkIcon = new Image();
            mExplanationRow = new VisualElement();
            mMultiLinkRow = new VisualElement();
            mActionRow = new VisualElement();

            InitializeLayoutAndStyles();

            BuildComponents(resetFiltersAction);
        }

        internal bool IsEmpty()
        {
            return string.IsNullOrEmpty(mText);
        }

        internal void UpdateContent(
            string text,
            bool bDrawOkIcon = false,
            MultiLinkLabelData multiLinkLabelData = null)
        {
            ClearContent();

            mText = text;
            mOkIcon.SetVisible(bDrawOkIcon);

            mExplanationRow.Add(CreateLabel(text, UnityConstants.EMPTY_STATE_HORIZONTAL_PADDING));

            if (multiLinkLabelData == null)
                return;

            mMultiLinkRow.Add(CreateMultiLinkLabel(multiLinkLabelData, mLinks));
            mMultiLinkRow.SetVisible(true);
        }

        internal void UpdateContentWithExplanation(string title, string explanation)
        {
            ClearContent();

            mText = title + "\n" + explanation;
            mOkIcon.SetVisible(false);

            Label explanationLabel = CreateLabel(
                explanation, UnityConstants.EMPTY_STATE_HORIZONTAL_PADDING);
            explanationLabel.style.color = UnityStyles.Colors.SecondaryLabel;

            VisualElement textColumn = new VisualElement();
            textColumn.pickingMode = PickingMode.Ignore;
            textColumn.style.flexShrink = 1;
            textColumn.Add(CreateLabel(title, UnityConstants.EMPTY_STATE_HORIZONTAL_PADDING));
            textColumn.Add(explanationLabel);

            mExplanationRow.Add(textColumn);
        }

        internal void UpdateContentWithLinks(MultiLinkLabelData explanation, bool bDrawOkIcon)
        {
            ClearContent();

            mText = string.Format(explanation.Text, explanation.LinkNames.ToArray());
            mOkIcon.SetVisible(bDrawOkIcon);

            VisualElement multiLinkLabel = CreateMultiLinkLabel(explanation, mLinks);
            multiLinkLabel.style.paddingLeft = UnityConstants.EMPTY_STATE_HORIZONTAL_PADDING;
            multiLinkLabel.style.paddingRight = UnityConstants.EMPTY_STATE_HORIZONTAL_PADDING;

            mExplanationRow.Add(multiLinkLabel);
        }

        internal void UpdateContentWithIcon(Texture icon, string text)
        {
            ClearContent();

            mText = text;
            mOkIcon.image = icon;
            mOkIcon.SetVisible(true);

            mExplanationRow.Add(CreateLabel(text, UnityConstants.EMPTY_STATE_HORIZONTAL_PADDING));
        }

        internal void SetResetFiltersButtonVisibility(bool bIsVisible)
        {
            if (mResetFiltersButton == null)
                return;

            mResetFiltersButton.SetVisible(bIsVisible);
        }

        internal void SetPrimaryAction(string text, Action clickHandler)
        {
            mPrimaryActionButton = ControlBuilder.Button.CreateButton(text, clickHandler);
            mPrimaryActionButton.style.marginTop = ACTION_BUTTON_TOP_MARGIN;

            mActionRow.Insert(0, mPrimaryActionButton);
        }

        internal void SetImageAction(Texture image, string tooltip, Action action)
        {
            RemoveImageAction();

            mImageActionButton = ControlBuilder.Button.CreateImageButton(image, tooltip, action);
            mImageActionButton.style.width = IMAGE_ACTION_BUTTON_WIDTH;
            mImageActionButton.style.height = IMAGE_ACTION_BUTTON_HEIGHT;
            mImageActionButton.style.flexShrink = 0;
            mImageActionButton.style.marginLeft = 0;
            mImageActionButton.style.marginRight = 0;
            mImageActionButton.style.marginTop = IMAGE_ACTION_BUTTON_TOP_MARGIN;
            mImageActionButton.style.marginBottom = 0;
            mImageActionButton.style.paddingLeft = 0;
            mImageActionButton.style.paddingRight = 0;
            mImageActionButton.style.paddingTop = 2;
            mImageActionButton.style.paddingBottom = 2;

            mExplanationRow.Add(mImageActionButton);
        }

        internal void SetExplanationLink(string linkText, Action action)
        {
            RemoveExplanationLink();

            Button link = ControlBuilder.Button.CreateLinkLabel(linkText, action);
            link.style.fontSize = UnityConstants.EMPTY_STATE_FONT_SIZE;
            link.style.paddingLeft = UnityConstants.EMPTY_STATE_HORIZONTAL_PADDING;
            link.style.paddingRight = UnityConstants.EMPTY_STATE_HORIZONTAL_PADDING;
            link.style.paddingTop = UnityConstants.EMPTY_STATE_VERTICAL_PADDING;
            link.style.paddingBottom = UnityConstants.EMPTY_STATE_VERTICAL_PADDING;

            mExplanationLinkButton = link;
            Add(mExplanationLinkButton);
        }

        void ClearContent()
        {
            mText = null;

            mOkIcon.image = Images.GetStatusBarSuccessIcon();

            mExplanationRow.Clear();
            mExplanationRow.Add(mOkIcon);

            mMultiLinkRow.Clear();
            mMultiLinkRow.SetVisible(false);

            mLinks.Clear();

            mImageActionButton = null;

            RemoveExplanationLink();
        }

        void RemoveImageAction()
        {
            if (mImageActionButton == null)
                return;

            mExplanationRow.Remove(mImageActionButton);
            mImageActionButton = null;
        }

        void RemoveExplanationLink()
        {
            if (mExplanationLinkButton == null)
                return;

            Remove(mExplanationLinkButton);
            mExplanationLinkButton = null;
        }

        void InitializeLayoutAndStyles()
        {
            style.position = Position.Absolute;
            style.left = 0;
            style.right = 0;
            style.top = 0;
            style.bottom = 0;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;

            pickingMode = PickingMode.Ignore;
        }

        void BuildComponents(Action resetFiltersAction)
        {
            mOkIcon.image = Images.GetStatusBarSuccessIcon();
            mOkIcon.pickingMode = PickingMode.Ignore;
            mOkIcon.style.width = OK_ICON_SIZE;
            mOkIcon.style.height = OK_ICON_SIZE;
            mOkIcon.style.flexShrink = 0;
            mOkIcon.style.paddingLeft = OK_ICON_HORIZONTAL_PADDING;
            mOkIcon.style.paddingRight = OK_ICON_HORIZONTAL_PADDING;
            mOkIcon.style.marginLeft = OK_ICON_HORIZONTAL_MARGIN;
            mOkIcon.style.marginRight = OK_ICON_HORIZONTAL_MARGIN;
            mOkIcon.SetVisible(false);

            mExplanationRow.pickingMode = PickingMode.Ignore;
            mExplanationRow.style.flexDirection = FlexDirection.Row;
            mExplanationRow.style.alignItems = Align.Center;
            mExplanationRow.style.maxWidth = Length.Percent(100);
            mExplanationRow.Add(mOkIcon);

            mMultiLinkRow.pickingMode = PickingMode.Ignore;
            mMultiLinkRow.style.flexDirection = FlexDirection.Row;
            mMultiLinkRow.style.maxWidth = Length.Percent(100);
            mMultiLinkRow.SetVisible(false);

            mActionRow.pickingMode = PickingMode.Ignore;
            mActionRow.style.flexDirection = FlexDirection.Row;
            mActionRow.style.justifyContent = Justify.Center;

            Add(mExplanationRow);
            Add(mMultiLinkRow);
            Add(mActionRow);

            if (resetFiltersAction == null)
                return;

            mResetFiltersButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.ResetFilters.GetString(),
                resetFiltersAction);
            mResetFiltersButton.style.marginTop = ACTION_BUTTON_TOP_MARGIN;

            mActionRow.Add(mResetFiltersButton);
        }

        static VisualElement CreateMultiLinkLabel(
            MultiLinkLabelData data,
            List<Button> links)
        {
            return ControlBuilder.Label.CreateMultiLinkLabel(
                data,
                CreateMultiLinkText,
                CreateMultiLinkButton,
                links);
        }

        static Label CreateMultiLinkText(string text)
            {
            Label result = CreateLabel(text, 0);
            result.style.whiteSpace = WhiteSpace.PreWrap;
            return result;
            }

        static Button CreateMultiLinkButton(string text, Action openLink)
        {
            Button result = ControlBuilder.Button.CreateLinkLabel(text, openLink);
            result.style.fontSize = UnityConstants.EMPTY_STATE_FONT_SIZE;
            result.style.marginTop = MULTI_LINK_VERTICAL_MARGIN;
            result.style.marginBottom = MULTI_LINK_VERTICAL_MARGIN;
            return result;
        }

        static Label CreateLabel(string text, int horizontalPadding)
        {
            Label result = new Label(text);
            result.pickingMode = PickingMode.Ignore;
            result.style.unityTextAlign = TextAnchor.MiddleCenter;
            result.style.whiteSpace = WhiteSpace.Normal;
            result.style.flexShrink = 1;
            result.style.fontSize = UnityConstants.EMPTY_STATE_FONT_SIZE;
            result.style.color = UnityStyles.Colors.DefaultText;
            result.style.marginLeft = 0;
            result.style.marginRight = 0;
            result.style.paddingLeft = horizontalPadding;
            result.style.paddingRight = horizontalPadding;
            result.style.paddingTop = UnityConstants.EMPTY_STATE_VERTICAL_PADDING;
            result.style.paddingBottom = UnityConstants.EMPTY_STATE_VERTICAL_PADDING;
            return result;
        }

        string mText;
        Button mResetFiltersButton;
        Button mPrimaryActionButton;
        Button mImageActionButton;
        Button mExplanationLinkButton;

        readonly List<Button> mLinks = new List<Button>();
        readonly Image mOkIcon;
        readonly VisualElement mExplanationRow;
        readonly VisualElement mMultiLinkRow;
        readonly VisualElement mActionRow;

        const int OK_ICON_SIZE = 16;
        const int OK_ICON_HORIZONTAL_PADDING = 1;
        const int OK_ICON_HORIZONTAL_MARGIN = 3;
        const int IMAGE_ACTION_BUTTON_WIDTH = 28;
        const int IMAGE_ACTION_BUTTON_HEIGHT = 22;
        const int IMAGE_ACTION_BUTTON_TOP_MARGIN = 3;
        const int MULTI_LINK_VERTICAL_MARGIN = 3;
        const int ACTION_BUTTON_TOP_MARGIN = 20;
    }
}
