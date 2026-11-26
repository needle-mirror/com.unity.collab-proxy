using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Attributes;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.Views.Attributes;
using Unity.PlasticSCM.Editor.Views.Properties;

namespace Unity.PlasticSCM.Editor.Inspector.Properties.Attributes
{
    internal class AttributePanel : VisualElement, AttributePanelOperations.IAttributePanel
    {
        internal interface IAttributesPanel
        {
            void RemovePanel(AttributePanel attributePanel);
        }

        internal interface IMarkdownTooltipHost
        {
            MarkdownAttributeTooltipPopup CreateMarkdownTooltipPopup();
        }

        internal Button EditButton { get { return mEditButton; } }
        internal Button RemoveButton { get { return mRemoveButton; } }
        internal VisualElement Separator { get { return mSeparator; } }
        internal UnityEngine.UIElements.Label TextLabel { get { return mTextLabel; } }
        internal MarkdownAttributeTooltipPopup MarkdownTooltipPopupForTesting
        {
            get { return mMarkdownTooltipPopup; }
        }

        internal AttributePanel(
            RepositorySpec repSpec,
            AttributeRealizationInfo attribute,
            IProgressControls progressControls,
            IAttributesPanel attributesPanel,
            IWorkspaceWindow workspaceWindow,
            EditorWindow window)
        {
            mRepSpec = repSpec;
            mAttribute = attribute;
            mProgressControls = progressControls;
            mAttributesPanel = attributesPanel;
            mWorkspaceWindow = workspaceWindow;
            mWindow = window;

            Color solidColor = AttributeColor.FromAttributeName(mAttribute.AttributeName);
            mNameForegroundColor = solidColor;
            mOutlineColor = new Color(solidColor.r, solidColor.g, solidColor.b, OUTLINE_ALPHA);
            mFillColor = new Color(solidColor.r, solidColor.g, solidColor.b, FILL_ALPHA);

            BuildComponents();

            RegisterEvents();

            UpdateText();
            UpdateTooltip();
        }

        internal void OnEnable()
        {
            RegisterEvents();
        }

        internal void OnDisable()
        {
            UnRegisterEvents();
        }

        internal void Dispose()
        {
            DisposeMarkdownTooltipPopup();
        }

        void AttributePanelOperations.IAttributePanel.DisableEditionMode()
        {
            mAttribute.Value = mEditAttributeValue;

            UpdateText();
            UpdateTooltip();

            PropertiesRefreshNotifier.Notify();
        }

        void AttributePanelOperations.IAttributePanel.Remove()
        {
            mAttributesPanel.RemovePanel(this);

            PropertiesRefreshNotifier.Notify();
        }

        void RegisterEvents()
        {
            mEditButton.clicked += EditButton_Clicked;
            mRemoveButton.clicked += RemoveButton_Clicked;

            mTextLabel.RegisterCallback<PointerEnterEvent>(TextLabel_OnPointerEnter);
            mTextLabel.RegisterCallback<PointerLeaveEvent>(TextLabel_OnPointerLeave);
        }

        void UnRegisterEvents()
        {
            mEditButton.clicked -= EditButton_Clicked;
            mRemoveButton.clicked -= RemoveButton_Clicked;

            mTextLabel.UnregisterCallback<PointerEnterEvent>(TextLabel_OnPointerEnter);
            mTextLabel.UnregisterCallback<PointerLeaveEvent>(TextLabel_OnPointerLeave);
        }

        void TextLabel_OnPointerEnter(PointerEnterEvent evt)
        {
            if (!MarkdownDetector.IsMarkdown(mAttribute.Value))
                return;

            if (mMarkdownTooltipPopup == null)
            {
                IMarkdownTooltipHost tooltipHost =
                    GetFirstAncestorOfType<IMarkdownTooltipHost>();

                if (tooltipHost == null)
                    return;

                mMarkdownTooltipPopup = tooltipHost.CreateMarkdownTooltipPopup();
                mMarkdownTooltipPopup.UpdateValue(mAttribute.Value);
            }

            mMarkdownTooltipPopup.OnTextPointerEntered(evt.position);
        }

        void TextLabel_OnPointerLeave(PointerLeaveEvent evt)
        {
            if (mMarkdownTooltipPopup == null)
                return;

            mMarkdownTooltipPopup.OnTextPointerLeft();
        }

        void EditButton_Clicked()
        {
            if (mMarkdownTooltipPopup != null)
                mMarkdownTooltipPopup.Close();

            EditorApplication.delayCall += EditAttribute;
        }

        void RemoveButton_Clicked()
        {
            AttributePanelOperations.DeleteAttribute(
                mRepSpec, mAttribute, mProgressControls, this);
        }

        void EditAttribute()
        {
            ApplyAttributeData applyAttributeData =
                AttributeDataDialog.BuildForEditAttributeRealization(
                    mAttribute, mRepSpec, mWorkspaceWindow, mWindow);

            if (!applyAttributeData.Result)
                return;

            mEditAttributeValue = applyAttributeData.AttributeValue;

            AttributePanelOperations.ChangeAttributeValue(
                mRepSpec, mAttribute, applyAttributeData.AttributeValue,
                mProgressControls, this);
        }

        void UpdateText()
        {
            mTextLabel.text = string.Format(
                "<b><color={0}>{1}:</color></b> <noparse>{2}</noparse>",
                GetHexString(mNameForegroundColor),
                mAttribute.AttributeName,
                CommentFormatter.GetFormattedComment(mAttribute.Value));
        }

        void UpdateTooltip()
        {
            string value = mAttribute.Value;

            if (!MarkdownDetector.IsMarkdown(value))
            {
                tooltip = string.Format("{0}: {1}", mAttribute.AttributeName, value);
                DisposeMarkdownTooltipPopup();
                return;
            }

            tooltip = string.Empty;

            if (mMarkdownTooltipPopup == null)
                return;

            mMarkdownTooltipPopup.UpdateValue(value);
        }

        void DisposeMarkdownTooltipPopup()
        {
            if (mMarkdownTooltipPopup == null)
                return;

            mMarkdownTooltipPopup.Dispose();
            mMarkdownTooltipPopup = null;
        }

        void BuildComponents()
        {
            style.flexDirection = FlexDirection.Row;
            style.marginLeft = MARGIN;
            style.marginRight = MARGIN;
            style.marginTop = MARGIN;
            style.marginBottom = MARGIN;
            style.borderLeftWidth = BORDER_WIDTH;
            style.borderRightWidth = BORDER_WIDTH;
            style.borderTopWidth = BORDER_WIDTH;
            style.borderBottomWidth = BORDER_WIDTH;
            style.borderLeftColor = mOutlineColor;
            style.borderRightColor = mOutlineColor;
            style.borderTopColor = mOutlineColor;
            style.borderBottomColor = mOutlineColor;
            style.backgroundColor = mFillColor;

            mTextLabel = new UnityEngine.UIElements.Label();
            mTextLabel.style.whiteSpace = WhiteSpace.NoWrap;
            mTextLabel.style.overflow = Overflow.Hidden;
            mTextLabel.style.textOverflow = TextOverflow.Ellipsis;
            mTextLabel.displayTooltipWhenElided = false;
            mTextLabel.style.minWidth = 0;
            mTextLabel.style.marginLeft = 0;
            mTextLabel.style.marginRight = 0;
            mTextLabel.style.marginTop = 0;
            mTextLabel.style.marginBottom = 0;
            mTextLabel.style.paddingLeft = TEXT_PADDING_HORIZONTAL;
            mTextLabel.style.paddingRight = TEXT_PADDING_HORIZONTAL;
            mTextLabel.style.paddingTop = TEXT_PADDING_VERTICAL;
            mTextLabel.style.paddingBottom = TEXT_PADDING_VERTICAL;

            mEditButton = CreateIconButton(Images.GetEditIcon());

            mSeparator = new VisualElement();
            mSeparator.style.width = SEPARATOR_WIDTH;
            mSeparator.style.marginLeft = SEPARATOR_MARGIN;
            mSeparator.style.marginRight = SEPARATOR_MARGIN;
            mSeparator.style.backgroundColor = mOutlineColor;

            mRemoveButton = CreateIconButton(Images.GetCloseIcon());
            mRemoveButton.style.marginRight = REMOVE_BUTTON_MARGIN_RIGHT;

            VisualElement buttonsPanel = new VisualElement();
            buttonsPanel.style.flexDirection = FlexDirection.Row;
            buttonsPanel.style.flexShrink = 0;
            buttonsPanel.Add(mEditButton);
            buttonsPanel.Add(mSeparator);
            buttonsPanel.Add(mRemoveButton);

            Add(mTextLabel);
            Add(buttonsPanel);
        }

        static Button CreateIconButton(Texture image)
        {
            Button result = ControlBuilder.Button.CreateImageButton(image, null, null);
            result.style.width = ICON_BUTTON_SIZE;
            result.style.height = ICON_BUTTON_SIZE;
            result.style.flexShrink = 0;
            result.style.alignSelf = Align.Center;
            result.style.marginLeft = 0;
            result.style.marginRight = 0;
            result.style.marginTop = 0;
            result.style.marginBottom = 0;
            result.style.paddingLeft = 0;
            result.style.paddingRight = 0;
            result.style.paddingTop = 0;
            result.style.paddingBottom = 0;
            result.style.borderLeftWidth = 0;
            result.style.borderRightWidth = 0;
            result.style.borderTopWidth = 0;
            result.style.borderBottomWidth = 0;
            result.style.backgroundColor = Color.clear;

            return result;
        }

        static string GetHexString(Color color)
        {
            return string.Format(
                "#{0}{1}{2}{3}",
                ((int)(color.r * 255)).ToString("X2"),
                ((int)(color.g * 255)).ToString("X2"),
                ((int)(color.b * 255)).ToString("X2"),
                ((int)(color.a * 255)).ToString("X2"));
        }

        string mEditAttributeValue;
        MarkdownAttributeTooltipPopup mMarkdownTooltipPopup;

        UnityEngine.UIElements.Label mTextLabel;
        Button mEditButton;
        VisualElement mSeparator;
        Button mRemoveButton;

        readonly Color mNameForegroundColor;
        readonly Color mOutlineColor;
        readonly Color mFillColor;

        readonly RepositorySpec mRepSpec;
        readonly AttributeRealizationInfo mAttribute;
        readonly IProgressControls mProgressControls;
        readonly IAttributesPanel mAttributesPanel;
        readonly IWorkspaceWindow mWorkspaceWindow;
        readonly EditorWindow mWindow;

        internal const float TEXT_PADDING_HORIZONTAL = 5;
        internal const float TEXT_PADDING_VERTICAL = 2;
        internal const float ICON_BUTTON_SIZE = 16;
        internal const float SEPARATOR_WIDTH = 1;
        internal const float SEPARATOR_MARGIN = 4;
        internal const float MARGIN = 2;
        internal const float BORDER_WIDTH = 1;

        const float REMOVE_BUTTON_MARGIN_RIGHT = 2;
        const float OUTLINE_ALPHA = 0.5f;
        const float FILL_ALPHA = 0.1f;
    }
}
