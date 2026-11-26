using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.MergeRequest;
using Unity.PlasticSCM.Editor.Inspector.Properties.MergeRequest;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Views.MergeRequests
{
    internal class MergeRequestInfoView : VisualElement
    {
        internal VisualElement SelectorSection { get { return mSelectorSection; } }
        internal Button LeftArrowButton { get { return mLeftArrowButton; } }
        internal Button RightArrowButton { get { return mRightArrowButton; } }
        internal Label SelectorLabel { get { return mSelectorLabel; } }
        internal IMGUIContainer HeaderContainer { get { return mHeaderContainer; } }
        internal MergeRequestHeaderPanel HeaderPanel { get { return mHeaderPanel; } }

        internal MergeRequestInfoView(
            Action<ReviewInfo> openMergeRequestAction,
            Action headerRepaintAction)
        {
            mOpenMergeRequestAction = openMergeRequestAction;
            mHeaderRepaintAction = headerRepaintAction;
            mHeaderPanel = new MergeRequestHeaderPanel(Repaint);

            BuildComponents(
                out mSelectorSection,
                out mLeftArrowButton,
                out mRightArrowButton,
                out mSelectorLabel,
                out mHeaderContainer);

            RegisterEvents();
        }

        internal void SetInfo(
            RepositorySpec repSpec,
            string sourceBranchName,
            List<MergeRequestData> mergeRequests)
        {
            mRepSpec = repSpec;
            mSourceBranchName = sourceBranchName;
            mMergeRequests = mergeRequests;

            mSelectorSection.style.display = mergeRequests.Count > 1 ?
                DisplayStyle.Flex : DisplayStyle.None;

            SetSelectedMergeRequest(0);
        }

        internal void Dispose()
        {
            UnRegisterEvents();
        }

        void RegisterEvents()
        {
            mLeftArrowButton.clicked += LeftArrowButton_Clicked;
            mRightArrowButton.clicked += RightArrowButton_Clicked;
            mHeaderContainer.RegisterCallback<PointerMoveEvent>(OnHeaderPointerMove);
            mHeaderContainer.RegisterCallback<PointerDownEvent>(OnHeaderPointerDown);
            mHeaderContainer.RegisterCallback<PointerUpEvent>(OnHeaderPointerUp);
        }

        void UnRegisterEvents()
        {
            mLeftArrowButton.clicked -= LeftArrowButton_Clicked;
            mRightArrowButton.clicked -= RightArrowButton_Clicked;
            mHeaderContainer.UnregisterCallback<PointerMoveEvent>(OnHeaderPointerMove);
            mHeaderContainer.UnregisterCallback<PointerDownEvent>(OnHeaderPointerDown);
            mHeaderContainer.UnregisterCallback<PointerUpEvent>(OnHeaderPointerUp);
        }

        void OnHeaderPointerMove(PointerMoveEvent e)
        {
            mHeaderContainer.SetMouseCursor(IsOverTitleLink(e.localPosition) ?
                MouseCursor.Link : MouseCursor.Arrow);
        }

        void OnHeaderPointerDown(PointerDownEvent e)
        {
            mbIsTitleLinkPressed =
                e.button == (int)MouseButton.LeftMouse && IsOverTitleLink(e.localPosition);

            if (mbIsTitleLinkPressed)
                e.StopPropagation();
        }

        void OnHeaderPointerUp(PointerUpEvent e)
        {
            bool bWasTitleLinkPressed = mbIsTitleLinkPressed;
            mbIsTitleLinkPressed = false;

            if (!bWasTitleLinkPressed ||
                e.button != (int)MouseButton.LeftMouse ||
                !IsOverTitleLink(e.localPosition))
                return;

            e.StopPropagation();
            mOpenMergeRequestAction(mMergeRequests[mCurrentIndex].Info);
        }

        bool IsOverTitleLink(Vector2 localPosition)
        {
            foreach (Rect linkRect in mHeaderPanel.TitleLinkRects)
            {
                if (linkRect.Contains(localPosition))
                    return true;
            }

            return false;
        }

        void LeftArrowButton_Clicked()
        {
            if (mCurrentIndex <= 0)
                return;

            SetSelectedMergeRequest(mCurrentIndex - 1);
        }

        void RightArrowButton_Clicked()
        {
            if (mCurrentIndex >= mMergeRequests.Count - 1)
                return;

            SetSelectedMergeRequest(mCurrentIndex + 1);
        }

        void SetSelectedMergeRequest(int index)
        {
            if (mMergeRequests.Count == 0)
                return;

            mCurrentIndex = index;

            mSelectorLabel.text = PlasticLocalization.Name.MergeRequestSelectorLabel.GetString(
                mCurrentIndex + 1, mMergeRequests.Count);

            mLeftArrowButton.SetEnabled(mCurrentIndex > 0);
            mRightArrowButton.SetEnabled(mCurrentIndex < mMergeRequests.Count - 1);

            MergeRequestData selectedMergeRequest = mMergeRequests[mCurrentIndex];

            mHeaderPanel.SetReviewInfo(mRepSpec, selectedMergeRequest.Info);
            mHeaderPanel.SetResolvedInfo(
                selectedMergeRequest.OwnerUserName,
                mSourceBranchName,
                selectedMergeRequest.DestinationBranchName);

            Repaint();
        }

        void HeaderContainer_OnGUI()
        {
            if (Event.current.type == EventType.Repaint)
                mHeaderRepaintAction();

            mHeaderPanel.OnGUIWithTitleLink();
        }

        void Repaint()
        {
            mHeaderContainer.MarkDirtyRepaint();
        }

        void BuildComponents(
            out VisualElement selectorSection,
            out Button leftArrowButton,
            out Button rightArrowButton,
            out Label selectorLabel,
            out IMGUIContainer headerContainer)
        {
            selectorSection = BuildSelectorSection(
                out leftArrowButton,
                out rightArrowButton,
                out selectorLabel);

            headerContainer = new IMGUIContainer(HeaderContainer_OnGUI);

            Add(selectorSection);
            Add(headerContainer);
        }

        static VisualElement BuildSelectorSection(
            out Button leftArrowButton,
            out Button rightArrowButton,
            out Label selectorLabel)
        {
            leftArrowButton = BuildArrowButton(Images.GetArrowCaretLeftIcon());

            selectorLabel = new Label();
            selectorLabel.style.color = UnityStyles.Colors.SecondaryLabel;
            selectorLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            selectorLabel.style.marginLeft = SELECTOR_LABEL_MARGIN;
            selectorLabel.style.marginRight = SELECTOR_LABEL_MARGIN;

            rightArrowButton = BuildArrowButton(Images.GetArrowCaretRightIcon());

            VisualElement result = new VisualElement();
            result.style.flexDirection = FlexDirection.Row;
            result.style.justifyContent = Justify.FlexEnd;
            result.style.alignItems = Align.Center;
            result.style.marginBottom = SELECTOR_MARGIN_BOTTOM;
            result.style.display = DisplayStyle.None;

            result.Add(leftArrowButton);
            result.Add(selectorLabel);
            result.Add(rightArrowButton);

            return result;
        }

        static Button BuildArrowButton(Texture2D image)
        {
            Button result = new Button();

            result.style.backgroundImage = image;
            result.style.backgroundColor = Color.clear;
            result.style.width = ARROW_BUTTON_SIZE;
            result.style.height = ARROW_BUTTON_SIZE;
            result.style.marginLeft = 0;
            result.style.marginRight = 0;
            result.style.paddingLeft = 0;
            result.style.paddingRight = 0;
            result.style.paddingTop = 0;
            result.style.paddingBottom = 0;
            result.SetBorder(Color.clear, 0, 0);

            return result;
        }

        int mCurrentIndex;
        bool mbIsTitleLinkPressed;
        RepositorySpec mRepSpec;
        string mSourceBranchName;
        List<MergeRequestData> mMergeRequests = new List<MergeRequestData>();

        readonly VisualElement mSelectorSection;
        readonly Button mLeftArrowButton;
        readonly Button mRightArrowButton;
        readonly Label mSelectorLabel;
        readonly IMGUIContainer mHeaderContainer;
        readonly MergeRequestHeaderPanel mHeaderPanel;
        readonly Action<ReviewInfo> mOpenMergeRequestAction;
        readonly Action mHeaderRepaintAction;

        const float ARROW_BUTTON_SIZE = 18;
        const float SELECTOR_LABEL_MARGIN = 4;
        const float SELECTOR_MARGIN_BOTTOM = 4;
    }
}
