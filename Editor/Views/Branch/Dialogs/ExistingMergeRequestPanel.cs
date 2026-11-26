using UnityEngine;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Views.Branches.Dialogs
{
    internal class ExistingMergeRequestPanel : VisualElement
    {
        internal interface IActions
        {
            void OnViewMergeRequestClicked();
            void OnCloseMergeRequestClicked();
        }

        internal Image PanelIcon { get { return mPanelIcon; } }
        internal Label TitleLabel { get { return mTitleLabel; } }
        internal Image SubtitleIcon { get { return mSubtitleIcon; } }
        internal Label SubtitleLabel { get { return mSubtitleLabel; } }
        internal SplitButton ViewSplitButton { get { return mViewSplitButton; } }
        internal Button ViewPlainButton { get { return mViewPlainButton; } }

        internal ExistingMergeRequestPanel(IActions actions)
        {
            mActions = actions;

            BuildComponents(
                out mPanelIcon,
                out mTitleLabel,
                out mSubtitleIcon,
                out mSubtitleLabel,
                out mViewSplitButton,
                out mViewPlainButton);

            RegisterEvents();
        }

        internal void Hide()
        {
            style.display = DisplayStyle.None;
        }

        internal void ShowActiveMergeRequestWarning(ReviewInfo mergeRequest)
        {
            ApplyStyle(PanelState.ActiveWarning);
            SetContent(mergeRequest);
        }

        internal void ShowInactiveMergeRequestInfo(ReviewInfo mergeRequest)
        {
            ApplyStyle(PanelState.InactiveInfo);
            SetContent(mergeRequest);
        }

        internal void ShowMergeRequestClosedSuccess(ReviewInfo closedMergeRequest)
        {
            ApplyStyle(PanelState.Success);
            mTitleLabel.text =
                PlasticLocalization.Name.MergeRequestClosedSuccessTitle.GetString();
            mSubtitleIcon.image = GetStatusIcon(MergeRequestStatus.Closed);
            mSubtitleLabel.text = closedMergeRequest.Title;
            style.display = DisplayStyle.Flex;
        }

        internal void OnDisable()
        {
            UnRegisterEvents();
            mViewSplitButton.OnDisable();
        }

        void RegisterEvents()
        {
            mViewPlainButton.clicked += ViewButton_Clicked;
        }

        void UnRegisterEvents()
        {
            mViewPlainButton.clicked -= ViewButton_Clicked;
        }

        void SetContent(ReviewInfo mergeRequest)
        {
            mTitleLabel.text =
                PlasticLocalization.Name.ExistingMergeRequestWarningTitle.GetString();
            mSubtitleIcon.image = GetStatusIcon(mergeRequest.MergeRequestStatus);
            mSubtitleLabel.text = mergeRequest.Title;
            style.display = DisplayStyle.Flex;
        }

        void ApplyStyle(PanelState state)
        {
            switch (state)
            {
                case PanelState.ActiveWarning:
                    mPanelIcon.image = Images.GetWarnIcon();
                    mViewSplitButton.style.display = DisplayStyle.Flex;
                    mViewPlainButton.style.display = DisplayStyle.None;
                    return;

                case PanelState.InactiveInfo:
                    mPanelIcon.image = Images.GetInfoIcon();
                    mViewSplitButton.style.display = DisplayStyle.None;
                    mViewPlainButton.style.display = DisplayStyle.Flex;
                    return;

                case PanelState.Success:
                    mPanelIcon.image = Images.GetStatusBarSuccessIcon();
                    mViewSplitButton.style.display = DisplayStyle.None;
                    mViewPlainButton.style.display = DisplayStyle.None;
                    return;
            }
        }

        void ViewButton_Clicked()
        {
            mActions.OnViewMergeRequestClicked();
        }

        void PopulateViewMenu(DropdownMenu menu)
        {
            menu.AppendAction(
                PlasticLocalization.Name.CloseExistingMergeRequestMenuItem.GetString(),
                action => mActions.OnCloseMergeRequestClicked());
        }

        void BuildComponents(
            out Image panelIcon,
            out Label titleLabel,
            out Image subtitleIcon,
            out Label subtitleLabel,
            out SplitButton viewSplitButton,
            out Button viewPlainButton)
        {
            panelIcon = BuildIcon();
            panelIcon.style.marginRight = 2 * ControlBuilder.Margin.DEFAULT;

            titleLabel = new Label();
            titleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            titleLabel.style.paddingLeft = 0;
            titleLabel.style.marginLeft = 0;

            subtitleIcon = BuildIcon();

            subtitleLabel = new Label();
            subtitleLabel.style.color = UnityStyles.Colors.SecondaryLabel;
            subtitleLabel.style.flexShrink = 1;
            subtitleLabel.style.overflow = Overflow.Hidden;
            subtitleLabel.style.textOverflow = TextOverflow.Ellipsis;
            subtitleLabel.style.marginLeft = ControlBuilder.Margin.DEFAULT;

            VisualElement subtitleRow = EntriesPacker.CreateHPanel(subtitleIcon, subtitleLabel);
            subtitleRow.style.alignItems = Align.Center;
            subtitleRow.style.marginTop = ControlBuilder.Margin.DEFAULT;

            VisualElement textSection = EntriesPacker.CreateVPanel(titleLabel, subtitleRow);
            textSection.style.flexGrow = 1;
            textSection.style.flexShrink = 1;
            textSection.style.overflow = Overflow.Hidden;

            viewSplitButton = ControlBuilder.Button.CreateSplitButton(
                PlasticLocalization.Name.ViewMergeRequestButton.GetString(),
                ViewButton_Clicked,
                PopulateViewMenu);
            viewSplitButton.style.flexShrink = 0;
            viewSplitButton.style.marginLeft = 2 * ControlBuilder.Margin.DEFAULT;

            viewPlainButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.ViewMergeRequestButton.GetString(), null);
            viewPlainButton.style.flexShrink = 0;
            viewPlainButton.style.marginLeft = 2 * ControlBuilder.Margin.DEFAULT;
            viewPlainButton.style.display = DisplayStyle.None;

            style.display = DisplayStyle.None;
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;
            style.marginTop = ControlBuilder.Margin.DEFAULT;
            style.paddingLeft = 2 * ControlBuilder.Margin.DEFAULT;
            style.paddingRight = 2 * ControlBuilder.Margin.DEFAULT;
            style.paddingTop = 2 * ControlBuilder.Margin.DEFAULT;
            style.paddingBottom = 2 * ControlBuilder.Margin.DEFAULT;
            style.backgroundColor = UnityStyles.Colors.BackgroundLighter;
            style.borderTopWidth = 1;
            style.borderBottomWidth = 1;
            style.borderLeftWidth = 1;
            style.borderRightWidth = 1;
            style.borderTopColor = UnityStyles.Colors.BarBorder;
            style.borderBottomColor = UnityStyles.Colors.BarBorder;
            style.borderLeftColor = UnityStyles.Colors.BarBorder;
            style.borderRightColor = UnityStyles.Colors.BarBorder;
            style.borderTopLeftRadius = 3;
            style.borderTopRightRadius = 3;
            style.borderBottomLeftRadius = 3;
            style.borderBottomRightRadius = 3;

            Add(panelIcon);
            Add(textSection);
            Add(viewSplitButton);
            Add(viewPlainButton);
        }

        static Image BuildIcon()
        {
            Image result = new Image();
            result.scaleMode = ScaleMode.ScaleToFit;
            result.style.width = ICON_SIZE;
            result.style.height = ICON_SIZE;
            result.style.flexShrink = 0;
            return result;
        }

        static Texture GetStatusIcon(MergeRequestStatus status)
        {
            switch (status)
            {
                case MergeRequestStatus.Draft:
                    return Images.GetMergeRequestDraftIcon();
                case MergeRequestStatus.Closed:
                    return Images.GetMergeRequestClosedIcon();
                case MergeRequestStatus.Merged:
                    return Images.GetMergeRequestMergedIcon();
                default:
                    return Images.GetMergeRequestOpenIcon();
            }
        }

        enum PanelState
        {
            ActiveWarning,
            InactiveInfo,
            Success,
        }

        readonly IActions mActions;

        readonly Image mPanelIcon;
        readonly Label mTitleLabel;
        readonly Image mSubtitleIcon;
        readonly Label mSubtitleLabel;
        readonly SplitButton mViewSplitButton;
        readonly Button mViewPlainButton;

        const int ICON_SIZE = 16;
    }
}
