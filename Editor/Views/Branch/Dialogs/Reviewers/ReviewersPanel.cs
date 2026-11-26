using System.Collections.Generic;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Views.Branches.Dialogs.Reviewers
{
    internal class ReviewersPanel : VisualElement, SelectUserGroupPopup.IListener
    {
        internal List<SEID> Reviewers { get { return new List<SEID>(mReviewers); } }
        internal Button ReviewersButton { get { return mReviewersButton; } }
        internal Button RemoveAllButton { get { return mRemoveAllButton; } }
        internal VisualElement ReviewersArea { get { return mReviewersArea; } }
        internal VisualElement BadgesPanel { get { return mBadgesPanel; } }
        internal Label EmptyStateLabel { get { return mEmptyStateLabel; } }
        internal SelectUserGroupPopup Popup { get { return mPopup; } }

        internal ReviewersPanel(string server)
        {
            BuildComponents(
                server,
                out mReviewersButton,
                out mRemoveAllButton,
                out mReviewersArea,
                out mBadgesPanel,
                out mEmptyStateLabel,
                out mPopup);

            RegisterEvents();

            RefreshBadges();
        }

        internal void AddReviewer(SEID user)
        {
            mReviewers.Add(user);
            RefreshBadges();
        }

        internal void OnDisable()
        {
            UnRegisterEvents();
            mPopup.OnDisable();
        }

        void SelectUserGroupPopup.IListener.OnUserToggled(SEID user, bool isSelected)
        {
            if (isSelected)
            {
                AddReviewer(user);
                return;
            }

            RemoveReviewer(user);
        }

        void RegisterEvents()
        {
            mReviewersButton.clicked += ShowPopup;
            mRemoveAllButton.clicked += RemoveAllButton_Clicked;
            mReviewersArea.RegisterCallback<ClickEvent>(ReviewersArea_Clicked);
        }

        void UnRegisterEvents()
        {
            mReviewersButton.clicked -= ShowPopup;
            mRemoveAllButton.clicked -= RemoveAllButton_Clicked;
            mReviewersArea.UnregisterCallback<ClickEvent>(ReviewersArea_Clicked);
        }

        void RemoveAllButton_Clicked()
        {
            mReviewers.Clear();
            mPopup.SetSelectedReviewers(mReviewers);
            RefreshBadges();
        }

        void ReviewersArea_Clicked(ClickEvent e)
        {
            VisualElement target = e.target as VisualElement;

            if (target != null && target.GetFirstOfType<Button>() != null)
                return;

            ShowPopup();
        }

        void ShowPopup()
        {
            mPopupWindowContent = new VisualElementPopupWindowContent(
                mPopup,
                mPopup.GetPreferredSize,
                () => mPopup.OnPopupOpened(mReviewers));

            UnityEditor.PopupWindow.Show(mReviewersButton.worldBound, mPopupWindowContent);
        }

        void Popup_SizeChanged()
        {
            if (mPopupWindowContent == null)
                return;

            mPopupWindowContent.Repaint();
        }

        void RemoveReviewer(SEID user)
        {
            if (!mReviewers.Remove(user))
                return;

            RefreshBadges();
        }

        void BadgeDeleteButton_Clicked(SEID reviewer)
        {
            RemoveReviewer(reviewer);
            mPopup.SetSelectedReviewers(mReviewers);
        }

        void RefreshBadges()
        {
            mBadgesPanel.Clear();

            mRemoveAllButton.style.display = mReviewers.Count > 0 ?
                DisplayStyle.Flex : DisplayStyle.None;
            mEmptyStateLabel.style.display = mReviewers.Count > 0 ?
                DisplayStyle.None : DisplayStyle.Flex;

            foreach (SEID reviewer in mReviewers)
            {
                SEID captured = reviewer;
                mBadgesPanel.Add(new ReviewerBadge(
                    captured, () => BadgeDeleteButton_Clicked(captured)));
            }
        }

        void BuildComponents(
            string server,
            out Button reviewersButton,
            out Button removeAllButton,
            out VisualElement reviewersArea,
            out VisualElement badgesPanel,
            out Label emptyStateLabel,
            out SelectUserGroupPopup popup)
        {
            reviewersButton = ControlBuilder.Button.CreateDropDownButton(
                PlasticLocalization.Name.ReviewersLabel.GetString(), null);
            reviewersButton.style.alignSelf = Align.FlexStart;
            reviewersButton.style.marginLeft = 0;
            ApplyFlatStyle(reviewersButton);

            removeAllButton = new Button();
            removeAllButton.text = PlasticLocalization.Name.RemoveAllReviewersLink.GetString();
            removeAllButton.style.color = UnityStyles.Colors.Link;
            removeAllButton.SetMouseCursor(MouseCursor.Link);
            ApplyFlatStyle(removeAllButton);

            VisualElement fill = new VisualElement();
            fill.style.flexGrow = 1;

            VisualElement headerArea = EntriesPacker.CreateHPanel(
                reviewersButton, fill, removeAllButton);
            headerArea.style.alignItems = Align.Center;

            badgesPanel = new VisualElement();
            badgesPanel.style.flexDirection = FlexDirection.Row;
            badgesPanel.style.flexWrap = Wrap.Wrap;

            ScrollView badgesScrollView = new ScrollView(ScrollViewMode.Vertical);
            badgesScrollView.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            badgesScrollView.Add(badgesPanel);

            emptyStateLabel = new Label(
                PlasticLocalization.Name.NoReviewersAddedYet.GetString());
            emptyStateLabel.style.color = UnityStyles.Colors.SecondaryLabel;
            emptyStateLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
            emptyStateLabel.style.flexGrow = 1;

            reviewersArea = EntriesPacker.CreateVPanel(emptyStateLabel, badgesScrollView);
            reviewersArea.style.justifyContent = Justify.Center;
            reviewersArea.style.minHeight = REVIEWERS_AREA_MIN_HEIGHT;
            reviewersArea.style.maxHeight = REVIEWERS_AREA_MAX_HEIGHT;
            reviewersArea.style.marginTop = 2;
            reviewersArea.style.paddingLeft = ControlBuilder.Margin.DEFAULT;
            reviewersArea.style.paddingRight = ControlBuilder.Margin.DEFAULT;
            reviewersArea.style.paddingTop = 2;
            reviewersArea.style.paddingBottom = 2;
            reviewersArea.style.borderTopWidth = 1;
            reviewersArea.style.borderBottomWidth = 1;
            reviewersArea.style.borderLeftWidth = 1;
            reviewersArea.style.borderRightWidth = 1;
            reviewersArea.style.borderTopColor = UnityStyles.Colors.BarBorder;
            reviewersArea.style.borderBottomColor = UnityStyles.Colors.BarBorder;
            reviewersArea.style.borderLeftColor = UnityStyles.Colors.BarBorder;
            reviewersArea.style.borderRightColor = UnityStyles.Colors.BarBorder;
            reviewersArea.style.borderTopLeftRadius = 3;
            reviewersArea.style.borderTopRightRadius = 3;
            reviewersArea.style.borderBottomLeftRadius = 3;
            reviewersArea.style.borderBottomRightRadius = 3;

            popup = new SelectUserGroupPopup(server, this, Popup_SizeChanged);

            Add(headerArea);
            Add(reviewersArea);
        }

        static void ApplyFlatStyle(Button button)
        {
            button.style.backgroundColor = Color.clear;
            button.style.borderTopWidth = 0;
            button.style.borderBottomWidth = 0;
            button.style.borderLeftWidth = 0;
            button.style.borderRightWidth = 0;
            button.style.paddingLeft = 0;
            button.style.paddingRight = 0;
        }

        readonly Button mReviewersButton;
        readonly Button mRemoveAllButton;
        readonly VisualElement mReviewersArea;
        readonly VisualElement mBadgesPanel;
        readonly Label mEmptyStateLabel;
        readonly SelectUserGroupPopup mPopup;

        VisualElementPopupWindowContent mPopupWindowContent;

        readonly HashSet<SEID> mReviewers = new HashSet<SEID>();

        const float REVIEWERS_AREA_MIN_HEIGHT = 32;
        const float REVIEWERS_AREA_MAX_HEIGHT = 120;
    }
}
