using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.BaseCommands.BranchExplorer;
using Codice.Client.BaseCommands.BranchExplorer.Layout;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.BranchExplorer;
using PlasticGui.WorkspaceWindow.MergeRequest;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.Views.BranchExplorer.Drawing.Shapes.Colors;
using Unity.PlasticSCM.Editor.Views.BranchExplorer.Virtualization;
using Unity.PlasticSCM.Editor.Views.MergeRequests;

namespace Unity.PlasticSCM.Editor.Views.BranchExplorer.Drawing.Shapes
{
    internal class BranchCaptionShape : BrExShape
    {
        internal interface IMergeRequestTooltipHost
        {
            MergeRequestTooltipPopup CreateTooltipPopup();
        }

        internal BranchDrawInfo BranchDraw => VirtualShape.DrawInfo as BranchDrawInfo;
        internal VisualElement MergeRequestIcon => mMergeRequestIcon;
        internal string MergeRequestIconSvgForTesting => mMergeRequestIconSvg;
        internal MergeRequestTooltipPopup MergeRequestTooltipPopup => mMergeRequestTooltipPopup;
        internal Image HealthIcon => mHealthIcon;
        internal Label MoreMergeRequestsCountLabel => mMoreMergeRequestsCountLabel;
        internal Label TitleFirstLineLabel => mTitleFirstLineLabel;
        internal List<Label> TitleRestLineLabels => mTitleRestLineLabels;

        internal static string BuildName(string branchFullName)
        {
            return "branch-caption-" + branchFullName;
        }

        internal BranchCaptionShape(
            VirtualShape virtualShape,
            AsyncTaskLoader taskLoader,
            AsyncMergeRequestLoader mergeRequestLoader) : base(virtualShape)
        {
            mTaskLoader = taskLoader;
            mMergeRequestLoader = mergeRequestLoader;

            name = BuildName(BranchDraw.Caption);

            mMergeRequests = GetMergeRequests(mMergeRequestLoader, BranchDraw.Id);

            BuildComponents();

            RegisterCallback<AttachToPanelEvent>(OnAttachToPanel);
            RegisterCallback<PointerDownEvent>(OnCaptionPointerDown, TrickleDown.TrickleDown);
        }

        public override bool ContainsPoint(Vector2 localPoint)
        {
            return mCaptionContainer.localBound.Contains(localPoint);
        }

        internal override void Dispose()
        {
            base.Dispose();

            mMergeRequestTooltipPopup?.Dispose();
            mMergeRequestTooltipPopup = null;

            mCaptionLabel.UnregisterCallback<GeometryChangedEvent>(OnLabelGeometryChanged);
            mMergeRequestTitle.UnregisterCallback<GeometryChangedEvent>(OnLabelGeometryChanged);
            mMergeRequestTitle.UnregisterCallback<PointerEnterEvent>(
                OnMergeRequestTitlePointerEnter);
            mMergeRequestTitle.UnregisterCallback<PointerLeaveEvent>(
                OnMergeRequestTitlePointerLeave);
            mDescriptionLabel.UnregisterCallback<GeometryChangedEvent>(OnLabelGeometryChanged);
            mMergeRequestIcon.UnregisterCallback<PointerDownEvent>(OnMergeRequestIconPointerDown);
            mMergeRequestIcon.generateVisualContent -= OnGenerateMergeRequestIconContent;
            UnregisterCallback<AttachToPanelEvent>(OnAttachToPanel);
            UnregisterCallback<PointerDownEvent>(OnCaptionPointerDown, TrickleDown.TrickleDown);
        }

        internal override void Redraw()
        {
            mCaptionLabel.text = GetBranchName(BranchDraw , DisplayOptions);
            mDescriptionLabel.text = GetBranchDescription(BranchDraw, DisplayOptions, mTaskLoader);
            mMergeRequests = GetMergeRequests(mMergeRequestLoader, BranchDraw.Id);
            UpdateLayout(mMergeRequests);
            base.Redraw();
        }

        internal static BranchCaptionShape FindForBranch(
            VirtualCanvas canvas, BranchDrawInfo branchDraw)
        {
            if (canvas == null)
                return null;

            foreach (BrExShape shape in canvas.GetShapes())
            {
                if (shape is BranchCaptionShape captionShape &&
                    captionShape.BranchDraw == branchDraw)
                    return captionShape;
            }

            return null;
        }

        internal override bool HasContextMenu() => true;

        internal override void UpdateOpacity()
        {
            if (!BranchDraw.IsHidden)
                return;

            style.opacity = IsBranchSelected() ? 1 : HIDDEN_BRANCH_OPACITY;
        }

        internal override void OnScrollChanged()
        {
            UpdateVisibilityForZoom();
            UpdateContainerLayout();
        }

        protected override void GenerateVisualContent(Painter2D painter)
        {
            mMergeRequestLoader?.RequestMergeRequestsForBranch(BranchDraw.Id);

            if (!DisplayOptions.DisplayTaskInfoOnBranches)
                return;

            mTaskLoader.RequestTaskInfo(new List<BranchRequest>()
            {
                new BranchRequest(BranchDraw.Id, BranchDraw.Caption),
            });
        }

        bool IsBranchSelected()
        {
            VirtualShape branchVisual = BranchDraw.Visual as VirtualShape;
            return branchVisual != null && branchVisual.IsSelected;
            }

        void OnAttachToPanel(AttachToPanelEvent evt)
        {
            UpdateVisibilityForZoom();
        }

        void OnLabelGeometryChanged(GeometryChangedEvent evt)
        {
            UpdateLayout(mMergeRequests);
        }

        void UpdateVisibilityForZoom()
        {
            visible = IsVisibleForZoomLevel();
        }

        bool IsVisibleForZoomLevel()
        {
            VirtualCanvas canvas = GetFirstAncestorOfType<VirtualCanvas>();
            return canvas != null && canvas.ZoomLevel >= BrExShape.MinZoomToShowText;
        }

        void UpdateLayout(List<MergeRequestData> mergeRequests)
        {
            UpdateMergeRequestTitle(mergeRequests);

            if (HasDescription())
            {
                mCaptionLabel.style.maxHeight = MaxHeight * 0.7f;
                mDescriptionLabel.style.maxHeight =
                    MaxHeight - GetTitleHeight(mMergeRequestTitle, mCaptionLabel);
            }
            else
            {
                mCaptionLabel.style.maxHeight = MaxHeight;
                mDescriptionLabel.style.maxHeight = 0;
            }

            UpdateContainerLayout();
        }

        void UpdateContainerLayout()
        {
            VirtualCanvas canvas = this.GetFirstAncestorOfType<VirtualCanvas>();
            if (canvas == null)
                return;

            float translatedScrollX = (canvas.ScrollOffset.x / canvas.ZoomLevel) - BranchDraw.Bounds.X;

            float captionX = translatedScrollX > 0 ?
                translatedScrollX + BrExDrawProperties.BranchCaptionOffsetX :
                0;

            float containerHeight = mCaptionContainer.resolvedStyle.height;
            if (float.IsNaN(containerHeight) || containerHeight == 0)
            {
                // estimate height from labels
                containerHeight = GetTitleHeight(mMergeRequestTitle, mCaptionLabel) +
                                  (HasDescription() ? mDescriptionLabel.resolvedStyle.height : 0) +
                                  2 * TextPaddingY;
            }

            float captionY = -containerHeight - VerticalMargin;

            mCaptionContainer.style.translate = new Translate(
                captionX,
                captionY);

            mMergeRequestIcon.MarkDirtyRepaint();
        }

        bool HasDescription()
        {
            return !string.IsNullOrEmpty(mDescriptionLabel.text);
        }

        void UpdateMergeRequestTitle(List<MergeRequestData> mergeRequests)
        {
            if (!HasMergeRequestIcon(mergeRequests))
            {
                mMergeRequestIconSvg = null;
                mMergeRequestIconColor = default;
                mMergeRequestTitle.style.display = DisplayStyle.None;
                mHealthIcon.style.display = DisplayStyle.None;
                mMoreMergeRequestsCountLabel.style.display = DisplayStyle.None;
                mCaptionLabel.style.display = DisplayStyle.Flex;
                UpdateCaptionMaxWidth(
                    mCaptionContainer, mDescriptionLabel, mHealthIcon, BranchDraw.Bounds.Width);
                return;
            }

            MergeRequestStatus status = mergeRequests[0].Info.MergeRequestStatus;
            mMergeRequestIconSvg = MergeRequestStatusVisuals.GetStatusSvgIcon(status);
            mMergeRequestIconColor = MergeRequestStatusVisuals.GetColor(status);
            UpdateHealthIcon(mHealthIcon, mergeRequests);
            UpdateMoreMergeRequestsLabelText(
                mMoreMergeRequestsCountLabel, mergeRequests.Count - 1);
            UpdateCaptionMaxWidth(
                mCaptionContainer, mDescriptionLabel, mHealthIcon, BranchDraw.Bounds.Width);
            mMergeRequestTitle.style.display = DisplayStyle.Flex;
            mCaptionLabel.style.display = DisplayStyle.None;

            if (panel == null)
                return;

            float fullWidth = BranchDraw.Bounds.Width;

            List<string> lines = TitleLines.Split(
                mCaptionLabel.text,
                Math.Max(1, fullWidth - (MergeRequestIconSize + MergeRequestIconTitleGap)),
                fullWidth,
                GetTitleMaxLines(
                    mTitleFirstLineLabel,
                    mMoreMergeRequestsCountLabel,
                    mCaptionLabel.text,
                    HasDescription()),
                text => MeasureTitleWidth(mTitleFirstLineLabel, text));

            SetTitleLines(lines);
            PlaceMoreMergeRequestsLabel(lines);
        }

        void PlaceMoreMergeRequestsLabel(List<string> lines)
        {
            if (!IsMoreMergeRequestsLabelVisible(mMoreMergeRequestsCountLabel))
                return;

            if (FitsMoreMergeRequestsLabelInline(lines))
            {
                mMoreMergeRequestsCountLabel.style.whiteSpace = WhiteSpace.NoWrap;
                mMoreMergeRequestsCountLabel.style.marginLeft = MoreMergeRequestsLabelLeftMargin;
                mMoreMergeRequestsCountLabel.style.maxWidth = StyleKeyword.None;
                AddAsLastChild(
                    GetTitleLastRow(mTitleFirstRow, mTitleRestLineLabels),
                    mMoreMergeRequestsCountLabel);
                return;
            }

            mMoreMergeRequestsCountLabel.style.whiteSpace = WhiteSpace.Normal;
            mMoreMergeRequestsCountLabel.style.marginLeft = 0;
            mMoreMergeRequestsCountLabel.style.maxWidth = BranchDraw.Bounds.Width;
            AddAsLastChild(mMergeRequestTitle, mMoreMergeRequestsCountLabel);
        }

        bool FitsMoreMergeRequestsLabelInline(List<string> lines)
        {
            if (IsTitleTruncated(lines, mCaptionLabel.text))
                return false;

            float titleLastRowEndX = lines.Count == 1 ?
                MergeRequestIconSize + MergeRequestIconTitleGap +
                    MeasureTitleWidth(mTitleFirstLineLabel, lines[0]) :
                MeasureTitleWidth(mTitleFirstLineLabel, lines[lines.Count - 1]);

            float labelStartX = titleLastRowEndX + GetHealthIconSlotWidth(mHealthIcon) +
                MoreMergeRequestsLabelLeftMargin;

            return MeasureMoreMergeRequestsLabelWidth(mMoreMergeRequestsCountLabel) <=
                Math.Max(1, BranchDraw.Bounds.Width - labelStartX);
        }

        void OnMergeRequestIconPointerDown(PointerDownEvent e)
        {
            if (MouseEvents.IsRightButtonPressed(e))
                return;

            if (e.clickCount == 2 && TryLaunchFirstMergeRequest(mMergeRequests))
                e.StopPropagation();
        }

        void OnGenerateMergeRequestIconContent(MeshGenerationContext context)
        {
            if (mMergeRequestIconSvg == null)
                return;

            float pixelsPerPoint = EditorGUIUtility.pixelsPerPoint;
            RectInt pixelRect = DrawPixelAlignedTexture.GetPixelRect(
                mMergeRequestIcon.worldBound, pixelsPerPoint);

            Texture2D texture = RasterizeHintedSvg.ToTexture(
                mMergeRequestIconSvg, pixelRect.width, mMergeRequestIconColor);

            DrawPixelAlignedTexture.Draw(
                context, mMergeRequestIcon, texture, pixelRect, pixelsPerPoint);
        }

        void OnMergeRequestTitlePointerEnter(PointerEnterEvent e)
        {
            if (mMergeRequestTooltipPopup == null)
            {
                mMergeRequestTooltipPopup = GetFirstAncestorOfType<IMergeRequestTooltipHost>()?
                    .CreateTooltipPopup();
            }

            mMergeRequestTooltipPopup?.OnTargetPointerEntered(
                mMergeRequestLoader,
                BranchDraw.Id,
                BranchDraw.Caption,
                mMergeRequestTitle,
                e.position);
        }

        void OnMergeRequestTitlePointerLeave(PointerLeaveEvent e)
        {
            mMergeRequestTooltipPopup?.OnTargetPointerLeft();
        }

        void OnCaptionPointerDown(PointerDownEvent e)
        {
            mMergeRequestTooltipPopup?.Hide();
        }

        bool TryLaunchFirstMergeRequest(List<MergeRequestData> mergeRequests)
        {
            if (mergeRequests.Count == 0)
                return false;

            IBrExShapeClickListener clickListener =
                GetFirstAncestorOfType<IBrExShapeClickListener>();

            if (clickListener == null)
                return false;

            clickListener.OnMergeRequestDoubleClicked(mergeRequests[0].Info);
            return true;
        }

        void SetTitleLines(List<string> lines)
        {
            mTitleFirstLineLabel.text = lines[0];

            int restLineCount = lines.Count - 1;

            while (mTitleRestLineLabels.Count > restLineCount)
            {
                int lastIndex = mTitleRestLineLabels.Count - 1;
                mMergeRequestTitle.Remove(mTitleRestLineLabels[lastIndex].parent);
                mTitleRestLineLabels.RemoveAt(lastIndex);
            }

            while (mTitleRestLineLabels.Count < restLineCount)
            {
                Label restLineLabel = CreateTitleLineLabel();
                VisualElement restLineRow = CreateTitleRow();
                restLineRow.Add(restLineLabel);
                mMergeRequestTitle.Add(restLineRow);
                mTitleRestLineLabels.Add(restLineLabel);
            }

            for (int i = 0; i < restLineCount; i++)
                mTitleRestLineLabels[i].text = lines[i + 1];

            VisualElement lastRow = GetTitleLastRow(mTitleFirstRow, mTitleRestLineLabels);

            if (mHealthIcon.parent != lastRow)
                lastRow.Add(mHealthIcon);
        }

        void BuildComponents()
        {
            mCaptionContainer = new VisualElement();
            mCaptionContainer.style.position = Position.Absolute;
            mCaptionContainer.style.backgroundColor = BrExColors.Branch.GetCaptionBackgroundBrush();
            mCaptionContainer.style.borderTopLeftRadius = CornerRadius;
            mCaptionContainer.style.borderTopRightRadius = CornerRadius;
            mCaptionContainer.style.borderBottomLeftRadius = CornerRadius;
            mCaptionContainer.style.borderBottomRightRadius = CornerRadius;
            mCaptionContainer.style.paddingLeft = TextPaddingX;
            mCaptionContainer.style.paddingRight = TextPaddingX;
            mCaptionContainer.style.paddingTop = TextPaddingY;
            mCaptionContainer.style.paddingBottom = TextPaddingY;
            mCaptionContainer.style.maxWidth = BranchDraw.Bounds.Width + 2 * TextPaddingX;
            mCaptionContainer.style.maxHeight = MaxHeight;

            mCaptionLabel = new Label();
            mCaptionLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            mCaptionLabel.style.color = UnityStyles.Colors.Label;
            mCaptionLabel.style.marginBottom = 0;
            mCaptionLabel.style.marginTop = 0;
            mCaptionLabel.style.paddingBottom = 0;
            mCaptionLabel.style.paddingTop = 0;
            mCaptionLabel.style.whiteSpace = WhiteSpace.Normal;
            mCaptionLabel.style.textOverflow = TextOverflow.Ellipsis;
            mCaptionLabel.style.overflow = Overflow.Hidden;
            mCaptionLabel.RegisterCallback<GeometryChangedEvent>(OnLabelGeometryChanged);

            mMergeRequestIcon = new VisualElement();
            mMergeRequestIcon.style.width = MergeRequestIconSize;
            mMergeRequestIcon.style.height = MergeRequestIconSize;
            mMergeRequestIcon.style.marginRight = MergeRequestIconTitleGap;
            mMergeRequestIcon.style.flexShrink = 0;
            mMergeRequestIcon.RegisterCallback<PointerDownEvent>(OnMergeRequestIconPointerDown);
            mMergeRequestIcon.generateVisualContent += OnGenerateMergeRequestIconContent;

            mHealthIcon = new Image();
            mHealthIcon.style.width = HealthIconSize;
            mHealthIcon.style.height = HealthIconSize;
            mHealthIcon.style.marginLeft = HealthIconLeftMargin;
            mHealthIcon.style.top = -HealthIconRaise;
            mHealthIcon.style.flexShrink = 0;
            mHealthIcon.style.display = DisplayStyle.None;

            mMoreMergeRequestsCountLabel = new Label();
            mMoreMergeRequestsCountLabel.style.fontSize = MoreMergeRequestsFontSize;
            mMoreMergeRequestsCountLabel.style.color = UnityStyles.Colors.SecondaryLabel;
            mMoreMergeRequestsCountLabel.style.marginRight = 0;
            mMoreMergeRequestsCountLabel.style.marginBottom = 0;
            mMoreMergeRequestsCountLabel.style.marginTop = 0;
            mMoreMergeRequestsCountLabel.style.paddingLeft = 0;
            mMoreMergeRequestsCountLabel.style.paddingRight = 0;
            mMoreMergeRequestsCountLabel.style.paddingBottom = 0;
            mMoreMergeRequestsCountLabel.style.paddingTop = 0;
            mMoreMergeRequestsCountLabel.style.flexShrink = 0;
            mMoreMergeRequestsCountLabel.style.display = DisplayStyle.None;

            mTitleFirstLineLabel = CreateTitleLineLabel();

            mTitleFirstRow = CreateTitleRow();
            mTitleFirstRow.Add(mMergeRequestIcon);
            mTitleFirstRow.Add(mTitleFirstLineLabel);
            mTitleFirstRow.Add(mHealthIcon);
            mTitleFirstRow.Add(mMoreMergeRequestsCountLabel);

            mMergeRequestTitle = new VisualElement();
            mMergeRequestTitle.style.display = DisplayStyle.None;
            mMergeRequestTitle.Add(mTitleFirstRow);
            mMergeRequestTitle.RegisterCallback<GeometryChangedEvent>(OnLabelGeometryChanged);
            mMergeRequestTitle.RegisterCallback<PointerEnterEvent>(OnMergeRequestTitlePointerEnter);
            mMergeRequestTitle.RegisterCallback<PointerLeaveEvent>(OnMergeRequestTitlePointerLeave);

            mDescriptionLabel = new Label();
            mDescriptionLabel.style.fontSize = 10;
            mDescriptionLabel.style.color = UnityStyles.Colors.SecondaryLabel;
            mDescriptionLabel.style.marginBottom = 0;
            mDescriptionLabel.style.marginTop = 0;
            mDescriptionLabel.style.paddingBottom = 0;
            mDescriptionLabel.style.paddingTop = 0;
            mDescriptionLabel.style.whiteSpace = WhiteSpace.Normal;
            mDescriptionLabel.style.textOverflow = TextOverflow.Ellipsis;
            mDescriptionLabel.style.overflow = Overflow.Hidden;
            mDescriptionLabel.RegisterCallback<GeometryChangedEvent>(OnLabelGeometryChanged);

            mCaptionLabel.text = GetBranchName(BranchDraw, DisplayOptions);
            mDescriptionLabel.text = GetBranchDescription(BranchDraw, DisplayOptions, mTaskLoader);

            mCaptionContainer.Add(mCaptionLabel);
            mCaptionContainer.Add(mMergeRequestTitle);
            mCaptionContainer.Add(mDescriptionLabel);
            Add(mCaptionContainer);
        }

        static List<MergeRequestData> GetMergeRequests(
            AsyncMergeRequestLoader mergeRequestLoader, long branchId)
        {
            if (mergeRequestLoader == null)
                return new List<MergeRequestData>();

            return mergeRequestLoader.GetMergeRequests(branchId);
        }

        static bool HasMergeRequestIcon(List<MergeRequestData> mergeRequests)
        {
            return mergeRequests.Count > 0 &&
                mergeRequests[0].Info.MergeRequestStatus != MergeRequestStatus.None;
        }

        static void UpdateHealthIcon(
            Image healthIcon, List<MergeRequestData> mergeRequests)
        {
            MergeRequestHealth.Status health = MergeRequestHealth.Calculate(mergeRequests);

            if (health == MergeRequestHealth.Status.None)
            {
                healthIcon.style.display = DisplayStyle.None;
                return;
            }

            healthIcon.image = MergeRequestStatusVisuals.GetHealthIcon(health);
            healthIcon.style.display = DisplayStyle.Flex;
        }

        static void UpdateMoreMergeRequestsLabelText(
            Label moreMergeRequestsCountLabel, int additionalCount)
        {
            if (additionalCount <= 0)
            {
                moreMergeRequestsCountLabel.style.display = DisplayStyle.None;
                return;
            }

            moreMergeRequestsCountLabel.text =
                PlasticLocalization.Name.MoreMergeRequestsCount.GetString(additionalCount);
            moreMergeRequestsCountLabel.style.display = DisplayStyle.Flex;
        }

        static void UpdateCaptionMaxWidth(
            VisualElement captionContainer,
            Label descriptionLabel,
            Image healthIcon,
            float branchWidth)
        {
            captionContainer.style.maxWidth =
                branchWidth + 2 * TextPaddingX + GetHealthIconSlotWidth(healthIcon);
            descriptionLabel.style.maxWidth = branchWidth;
        }

        static float GetHealthIconSlotWidth(Image healthIcon)
        {
            return healthIcon.style.display.value == DisplayStyle.Flex ?
                HealthIconLeftMargin + HealthIconSize : 0;
        }

        static bool IsTitleTruncated(List<string> lines, string title)
        {
            return string.Concat(lines) != title;
        }

        static bool IsMoreMergeRequestsLabelVisible(Label moreMergeRequestsCountLabel)
        {
            return moreMergeRequestsCountLabel.style.display.value == DisplayStyle.Flex;
        }

        static float GetMoreMergeRequestsLabelRowHeight(Label moreMergeRequestsCountLabel)
        {
            if (!IsMoreMergeRequestsLabelVisible(moreMergeRequestsCountLabel))
                return 0;

            return moreMergeRequestsCountLabel.MeasureTextSize(
                moreMergeRequestsCountLabel.text,
                0, MeasureMode.Undefined, 0, MeasureMode.Undefined).y;
        }

        static float MeasureMoreMergeRequestsLabelWidth(Label moreMergeRequestsCountLabel)
        {
            return moreMergeRequestsCountLabel.MeasureTextSize(
                moreMergeRequestsCountLabel.text,
                0, MeasureMode.Undefined, 0, MeasureMode.Undefined).x;
        }

        static VisualElement GetTitleLastRow(
            VisualElement titleFirstRow, List<Label> titleRestLineLabels)
        {
            if (titleRestLineLabels.Count == 0)
                return titleFirstRow;

            return titleRestLineLabels[titleRestLineLabels.Count - 1].parent;
        }

        static int GetTitleMaxLines(
            Label titleLineLabel,
            Label moreMergeRequestsCountLabel,
            string title,
            bool hasDescription)
        {
            float titleMaxHeight = hasDescription ?
                MaxHeight * 0.7f :
                MaxHeight - GetMoreMergeRequestsLabelRowHeight(moreMergeRequestsCountLabel);
            float lineHeight = MeasureTitleHeight(titleLineLabel, title);

            if (lineHeight <= 0)
                return 1;

            return Math.Max(1, Mathf.FloorToInt(titleMaxHeight / lineHeight));
        }

        static float MeasureTitleWidth(Label titleLineLabel, string text)
        {
            return titleLineLabel.MeasureTextSize(
                text, 0, MeasureMode.Undefined, 0, MeasureMode.Undefined).x;
        }

        static float MeasureTitleHeight(Label titleLineLabel, string text)
        {
            return titleLineLabel.MeasureTextSize(
                text, 0, MeasureMode.Undefined, 0, MeasureMode.Undefined).y;
        }

        static float GetTitleHeight(VisualElement mergeRequestTitle, Label captionLabel)
        {
            if (mergeRequestTitle.style.display.value == DisplayStyle.Flex)
                return mergeRequestTitle.resolvedStyle.height;

            return captionLabel.resolvedStyle.height;
        }

        static void AddAsLastChild(VisualElement parent, VisualElement child)
        {
            if (child.parent == parent && parent.IndexOf(child) == parent.childCount - 1)
                return;

            parent.Add(child);
        }

        static VisualElement CreateTitleRow()
        {
            VisualElement result = new VisualElement();
            result.style.flexDirection = FlexDirection.Row;
            result.style.alignItems = Align.Center;
            return result;
        }

        static Label CreateTitleLineLabel()
        {
            Label result = new Label();
            result.style.unityFontStyleAndWeight = FontStyle.Bold;
            result.style.color = UnityStyles.Colors.Label;
            result.style.marginLeft = 0;
            result.style.marginRight = 0;
            result.style.marginBottom = 0;
            result.style.marginTop = 0;
            result.style.paddingLeft = 0;
            result.style.paddingRight = 0;
            result.style.paddingBottom = 0;
            result.style.paddingTop = 0;
            result.style.whiteSpace = WhiteSpace.NoWrap;
            result.style.textOverflow = TextOverflow.Ellipsis;
            result.style.overflow = Overflow.Hidden;
            return result;
        }

        static string GetBranchName(
            BranchDrawInfo branch,
            DisplayOptions displayOptions)
        {
            return displayOptions.DisplayFullBranchNames ?
                branch.Caption :
                ((BrExBranch)branch.Tag).Name;
        }

        static string GetBranchDescription(
            BranchDrawInfo branch,
            DisplayOptions displayOptions,
            AsyncTaskLoader taskLoader)
        {
            if (!displayOptions.DisplayTaskInfoOnBranches)
                return string.Empty;

            return CommentFormatter.GetFormattedComment(
                taskLoader.GetTaskInfoForBranch(branch.Caption));
        }

        MergeRequestTooltipPopup mMergeRequestTooltipPopup;

        VisualElement mCaptionContainer;
        VisualElement mMergeRequestTitle;
        VisualElement mTitleFirstRow;
        VisualElement mMergeRequestIcon;
        string mMergeRequestIconSvg;
        Color mMergeRequestIconColor;
        Image mHealthIcon;
        Label mMoreMergeRequestsCountLabel;
        Label mTitleFirstLineLabel;
        Label mCaptionLabel;
        Label mDescriptionLabel;
        List<MergeRequestData> mMergeRequests;
        readonly List<Label> mTitleRestLineLabels = new List<Label>();
        readonly AsyncTaskLoader mTaskLoader;
        readonly AsyncMergeRequestLoader mMergeRequestLoader;

        const float TextPaddingX = 12;
        const float TextPaddingY = 3;
        const float VerticalMargin = 5;
        const float CornerRadius = 6;
        const float MaxHeight = 80;
        const float MergeRequestIconSize = 12;
        const float MergeRequestIconTitleGap = 4;
        const float HealthIconSize = 10;
        const float HealthIconLeftMargin = 4;
        const float HealthIconRaise = 1;
        const float MoreMergeRequestsLabelLeftMargin = 4;
        const float MoreMergeRequestsFontSize = 9;
        const float HIDDEN_BRANCH_OPACITY = 0.4f;
    }
}
