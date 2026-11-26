using System;

using UnityEngine;
using UnityEngine.UIElements;

using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.UI.Progress
{
    internal class OperationProgressPanel : VisualElement
    {
        internal Label HeaderLabel { get { return mHeaderLabel; } }
        internal ProgressBar TotalProgressBar { get { return mTotalProgressBar; } }
        internal ProgressBar CurrentBlockProgressBar { get { return mCurrentBlockProgressBar; } }
        internal Button CancelButton { get { return mCancelButton; } }

        internal OperationProgressPanel(Action cancelOperationAction)
        {
            mCancelOperationAction = cancelOperationAction;

            BuildComponents();

            RegisterEvents();
        }

        internal void OnEnable()
        {
            RegisterEvents();
        }

        internal void OnDisable()
        {
            UnRegisterEvents();
        }

        internal void Update(bool bIsOperationRunning, OperationProgressData progressData)
        {
            this.SetVisible(bIsOperationRunning);

            if (!bIsOperationRunning)
                return;

            bool bCanCancel = progressData.CanCancelProgress;

            mHeaderLabel.text = progressData.ProgressHeader ?? string.Empty;

            UpdateProgressBar(
                mTotalProgressBar,
                progressData.TotalProgressMessage,
                progressData.TotalProgressPercent);

            mCancelButton.SetVisible(bCanCancel);

            mCurrentBlockProgressBar.SetVisible(progressData.ShowCurrentBlock);
            mCurrentBlockProgressBar.style.marginRight = bCanCancel ?
                CANCEL_BUTTON_AREA_WIDTH : 0;

            UpdateProgressBar(
                mCurrentBlockProgressBar,
                progressData.CurrentBlockProgressMessage,
                progressData.CurrentBlockProgressPercent);
        }

        void RegisterEvents()
        {
            mCancelButton.RegisterCallback<PointerCaptureEvent>(
                CancelButton_PointerCaptured);
            mCancelButton.RegisterCallback<PointerCaptureOutEvent>(
                CancelButton_PointerCaptureOut);
        }

        void UnRegisterEvents()
        {
            mCancelButton.UnregisterCallback<PointerCaptureEvent>(
                CancelButton_PointerCaptured);
            mCancelButton.UnregisterCallback<PointerCaptureOutEvent>(
                CancelButton_PointerCaptureOut);
        }

        void CancelButton_Clicked()
        {
            mCancelOperationAction();
        }

        void CancelButton_PointerCaptured(PointerCaptureEvent evt)
        {
            mCancelButton.style.backgroundImage = Images.GetImage(
                Images.Name.IconPressedCloseButton);
        }

        void CancelButton_PointerCaptureOut(PointerCaptureOutEvent evt)
        {
            mCancelButton.style.backgroundImage = Images.GetImage(
                Images.Name.IconCloseButton);
        }

        void BuildComponents()
        {
            AddToClassList(HelpBox.ussClassName);
            style.flexShrink = 0;
            style.flexDirection = FlexDirection.Column;
            style.alignItems = Align.Stretch;
            style.height = HELP_BOX_HEIGHT;
            style.marginLeft = 0;
            style.marginRight = 0;
            style.marginTop = 0;
            style.marginBottom = 0;
            style.paddingLeft = HELP_BOX_HORIZONTAL_PADDING;
            style.paddingRight = HELP_BOX_HORIZONTAL_PADDING;
            style.paddingTop = HELP_BOX_VERTICAL_PADDING;
            style.paddingBottom = HELP_BOX_VERTICAL_PADDING;

            mHeaderLabel = new Label();
            mHeaderLabel.style.marginBottom = HEADER_BOTTOM_MARGIN;
            mHeaderLabel.style.fontSize = MINI_LABEL_FONT_SIZE;
            mHeaderLabel.style.whiteSpace = WhiteSpace.NoWrap;
            mHeaderLabel.style.overflow = Overflow.Hidden;

            mTotalProgressBar = CreateProgressBar();
            mTotalProgressBar.style.flexGrow = 1;

            mCancelButton = CreateCancelButton(CancelButton_Clicked);

            VisualElement totalProgressRow = EntriesPacker.CreateHPanel(
                mTotalProgressBar, mCancelButton);
            totalProgressRow.style.alignItems = Align.Center;

            mCurrentBlockProgressBar = CreateProgressBar();
            mCurrentBlockProgressBar.style.marginTop = CURRENT_BLOCK_TOP_MARGIN;

            Add(mHeaderLabel);
            Add(totalProgressRow);
            Add(mCurrentBlockProgressBar);
        }

        static void UpdateProgressBar(
            ProgressBar progressBar,
            string message,
            double progressPercent)
        {
            progressBar.title = message;
            progressBar.value = (float)progressPercent * 100f;
        }

        static ProgressBar CreateProgressBar()
        {
            ProgressBar result = new ProgressBar();
            result.style.height = UnityConstants.CANCEL_BUTTON_SIZE;
            result.style.marginLeft = 0;
            result.style.marginRight = 0;
            result.style.marginTop = 0;
            result.style.marginBottom = 0;
            result.style.paddingBottom = 0;

            VisualElement titleContainer = result.Q(
                className: AbstractProgressBar.titleContainerUssClassName);
            titleContainer.style.alignItems = Align.Stretch;

            Label title = result.Q<Label>(className: AbstractProgressBar.titleUssClassName);
            title.style.flexGrow = 1;
            title.style.unityTextAlign = TextAnchor.MiddleLeft;
            title.style.paddingLeft = PROGRESS_BAR_TITLE_LEFT_PADDING;
            title.style.fontSize = MINI_LABEL_FONT_SIZE;
            title.style.whiteSpace = WhiteSpace.NoWrap;
            title.style.overflow = Overflow.Hidden;

            return result;
        }

        static Button CreateCancelButton(Action clickAction)
        {
            Button result = new Button(clickAction);
            result.focusable = false;
            result.style.width = UnityConstants.CANCEL_BUTTON_SIZE;
            result.style.height = UnityConstants.CANCEL_BUTTON_SIZE;
            result.style.marginLeft = CANCEL_BUTTON_LEFT_MARGIN;
            result.style.marginRight = CANCEL_BUTTON_RIGHT_MARGIN;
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
            result.style.backgroundImage = Images.GetImage(Images.Name.IconCloseButton);

            return result;
        }

        Label mHeaderLabel;
        ProgressBar mTotalProgressBar;
        ProgressBar mCurrentBlockProgressBar;
        Button mCancelButton;

        readonly Action mCancelOperationAction;

        const float HELP_BOX_HEIGHT = 60;
        const float HELP_BOX_HORIZONTAL_PADDING = 3;
        const float HELP_BOX_VERTICAL_PADDING = 2;
        const float HEADER_BOTTOM_MARGIN = 2;
        const float CURRENT_BLOCK_TOP_MARGIN = 6;
        const float CANCEL_BUTTON_LEFT_MARGIN = 3;
        const float CANCEL_BUTTON_RIGHT_MARGIN = -1;
        const float CANCEL_BUTTON_AREA_WIDTH =
            CANCEL_BUTTON_LEFT_MARGIN +
            UnityConstants.CANCEL_BUTTON_SIZE +
            CANCEL_BUTTON_RIGHT_MARGIN;
        const float PROGRESS_BAR_TITLE_LEFT_PADDING = 5;
        const int MINI_LABEL_FONT_SIZE = 10;
    }
}
