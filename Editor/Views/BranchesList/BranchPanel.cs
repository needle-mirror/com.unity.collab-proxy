using System;

using UnityEngine;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Views.BranchesList
{
    internal class BranchPanel : VisualElement
    {
        internal Image Icon { get { return mIcon; } }
        internal Label NameLabel { get { return mNameLabel; } }
        internal Label CommentLabel { get { return mCommentLabel; } }
        internal Label TimeAgoLabel { get { return mTimeAgoLabel; } }

        internal BranchPanel(
            Func<string> fetchFilterText,
            Func<BranchInfo> fetchWorkingBranch,
            BranchesListPanel.IClickListener clickListener)
        {
            mFetchFilterText = fetchFilterText;
            mFetchWorkingBranch = fetchWorkingBranch;
            mClickListener = clickListener;

            BuildComponents(
                out mIcon,
                out mNameLabel,
                out mCommentLabel,
                out mTimeAgoLabel);
        }

        internal void RegisterEvents()
        {
            RegisterCallback<ClickEvent>(OnClicked);
            RegisterCallback<PointerEnterEvent>(OnPointerEnter);
            RegisterCallback<PointerLeaveEvent>(OnPointerLeave);
            mNameLabel.RegisterCallback<GeometryChangedEvent>(NameLabel_GeometryChanged);
            mCommentLabel.RegisterCallback<GeometryChangedEvent>(CommentLabel_GeometryChanged);
        }

        internal void UnRegisterEvents()
        {
            UnregisterCallback<ClickEvent>(OnClicked);
            UnregisterCallback<PointerEnterEvent>(OnPointerEnter);
            UnregisterCallback<PointerLeaveEvent>(OnPointerLeave);
            mNameLabel.UnregisterCallback<GeometryChangedEvent>(NameLabel_GeometryChanged);
            mCommentLabel.UnregisterCallback<GeometryChangedEvent>(CommentLabel_GeometryChanged);
        }

        internal void UpdateBranchInfo(BranchInfo branchInfo)
        {
            mBranchInfo = branchInfo;
            mComment = GetFormattedComment(branchInfo.Comment);

            string filterText = mFetchFilterText();

            mIcon.image = GetBranchImage(
                IsWorkingBranch(branchInfo, mFetchWorkingBranch));
            mNameLabel.text = HighlightMatch(branchInfo.Name, filterText);
            mCommentLabel.text = HighlightMatch(mComment, filterText);

            mTimeAgoLabel.text = Codice.Client.Common.Time.GetTimeAgoString(
                branchInfo.LocalTimeStamp);
            mTimeAgoLabel.tooltip = string.Format(
                "{0}, {1}",
                branchInfo.LocalTimeStamp.ToLongDateString(),
                branchInfo.LocalTimeStamp.ToLongTimeString());

            UpdateTruncationTooltip(mNameLabel, branchInfo.Name);
            UpdateTruncationTooltip(mCommentLabel, mComment);
        }

        void OnClicked(ClickEvent e)
        {
            if (e.button != (int)MouseButton.LeftMouse)
                return;

            mClickListener.OnBranchClicked(mBranchInfo);
        }

        void OnPointerEnter(PointerEnterEvent e)
        {
            SetHovered(true);
        }

        void OnPointerLeave(PointerLeaveEvent e)
        {
            SetHovered(false);
        }

        void NameLabel_GeometryChanged(GeometryChangedEvent e)
        {
            if (mBranchInfo == null)
                return;

            UpdateTruncationTooltip(mNameLabel, mBranchInfo.Name);
        }

        void CommentLabel_GeometryChanged(GeometryChangedEvent e)
        {
            if (mBranchInfo == null)
                return;

            UpdateTruncationTooltip(mCommentLabel, mComment);
        }

        void SetHovered(bool bIsHovered)
        {
            style.backgroundColor = bIsHovered ?
                new StyleColor(UnityStyles.Colors.PopupItemHoverBackground) :
                new StyleColor(StyleKeyword.Null);

            mNameLabel.style.color = bIsHovered ?
                UnityStyles.Colors.LineSelectionText :
                UnityStyles.Colors.DefaultText;

            Color secondaryColor = bIsHovered ?
                UnityStyles.Colors.LineSelectionText :
                UnityStyles.Colors.SecondaryLabel;

            mCommentLabel.style.color = secondaryColor;
            mTimeAgoLabel.style.color = secondaryColor;
        }

        void BuildComponents(
            out Image icon,
            out Label nameLabel,
            out Label commentLabel,
            out Label timeAgoLabel)
        {
            icon = new Image();
            icon.image = Images.GetBranchIcon();
            icon.style.width = ICON_SIZE;
            icon.style.height = ICON_SIZE;
            icon.style.flexShrink = 0;
            icon.style.marginLeft = PADDING;

            nameLabel = CreateTrimmedLabel(UnityStyles.Colors.DefaultText);
            nameLabel.style.paddingLeft = NAME_LEFT_PADDING;

            commentLabel = CreateTrimmedLabel(UnityStyles.Colors.SecondaryLabel);
            commentLabel.style.fontSize = MINI_LABEL_FONT_SIZE;
            commentLabel.style.paddingLeft = COMMENT_LEFT_PADDING;

            timeAgoLabel = new Label();
            timeAgoLabel.style.color = UnityStyles.Colors.SecondaryLabel;
            timeAgoLabel.style.fontSize = MINI_LABEL_FONT_SIZE;
            timeAgoLabel.style.flexShrink = 0;
            timeAgoLabel.style.unityTextAlign = TextAnchor.MiddleRight;
            timeAgoLabel.style.marginLeft = 0;
            timeAgoLabel.style.marginRight = 0;
            timeAgoLabel.style.paddingLeft = PADDING;
            timeAgoLabel.style.paddingRight = PADDING;

            VisualElement nameRow = EntriesPacker.CreateHPanel(icon, nameLabel);
            nameRow.style.alignItems = Align.Center;

            VisualElement textColumn = new VisualElement();
            textColumn.style.flexGrow = 1;
            textColumn.style.flexShrink = 1;
            textColumn.style.minWidth = 0;
            textColumn.style.justifyContent = Justify.Center;
            textColumn.Add(nameRow);
            textColumn.Add(commentLabel);

            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;
            style.height = ROW_HEIGHT;

            Add(textColumn);
            Add(timeAgoLabel);
        }

        static bool IsWorkingBranch(
            BranchInfo branchInfo,
            Func<BranchInfo> fetchWorkingBranch)
        {
            if (fetchWorkingBranch == null)
                return false;

            return branchInfo.Equals(fetchWorkingBranch());
        }

        static Texture GetBranchImage(bool bIsWorkingBranch)
        {
            return bIsWorkingBranch ?
                Images.GetCurrentBranchIcon() :
                Images.GetBranchIcon();
        }

        static Label CreateTrimmedLabel(Color color)
        {
            Label result = new Label();
            result.style.color = color;
            result.style.flexShrink = 1;
            result.style.minWidth = 0;
            result.style.marginLeft = 0;
            result.style.marginRight = 0;
            result.style.whiteSpace = WhiteSpace.NoWrap;
            result.style.overflow = Overflow.Hidden;
            result.style.textOverflow = TextOverflow.Ellipsis;
            result.displayTooltipWhenElided = false;
            return result;
        }

        static void UpdateTruncationTooltip(Label label, string text)
        {
            label.tooltip = IsTruncated(label) ? text : string.Empty;
        }

        static bool IsTruncated(Label label)
        {
            float availableWidth = label.contentRect.width;

            if (float.IsNaN(availableWidth))
                return false;

            float textWidth = label.MeasureTextSize(
                label.text,
                0, MeasureMode.Undefined,
                0, MeasureMode.Undefined).x;

            return textWidth > availableWidth;
        }

        static string GetFormattedComment(string comment)
        {
            if (string.IsNullOrEmpty(comment))
                return PlasticLocalization.Name.NoCommentSet.GetString();

            return CommentFormatter.GetFormattedComment(comment);
        }

        static string HighlightMatch(string text, string filterText)
        {
            int index = string.IsNullOrEmpty(filterText) ?
                -1 :
                text.IndexOf(filterText, StringComparison.OrdinalIgnoreCase);

            if (index < 0)
                return NoParse(text);

            return string.Concat(
                NoParse(text.Substring(0, index)),
                string.Format(
                    MARK_TAG_FORMAT,
                    ColorUtility.ToHtmlStringRGBA(
                        UnityStyles.Colors.SearchMatchTextBackground),
                    NoParse(text.Substring(index, filterText.Length))),
                NoParse(text.Substring(index + filterText.Length)));
        }

        static string NoParse(string text)
        {
            return string.Format(
                NOPARSE_TAG_FORMAT,
                text.Replace(TAG_START, ESCAPED_TAG_START));
        }

        BranchInfo mBranchInfo;
        string mComment;

        readonly Image mIcon;
        readonly Label mNameLabel;
        readonly Label mCommentLabel;
        readonly Label mTimeAgoLabel;

        readonly Func<string> mFetchFilterText;
        readonly Func<BranchInfo> mFetchWorkingBranch;
        readonly BranchesListPanel.IClickListener mClickListener;

        const int ROW_HEIGHT = 38;
        const int ICON_SIZE = 16;
        const int MINI_LABEL_FONT_SIZE = 9;
        const int PADDING = 8;
        const int NAME_LEFT_PADDING = 4;
        const int COMMENT_LEFT_PADDING = 12;
        const string MARK_TAG_FORMAT = "<mark=#{0}>{1}</mark>";
        const string NOPARSE_TAG_FORMAT = "<noparse>{0}</noparse>";
        const string TAG_START = "<";
        const string ESCAPED_TAG_START = "<</noparse><noparse>";
    }
}
