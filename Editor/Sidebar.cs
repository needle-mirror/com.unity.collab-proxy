using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using PlasticGui;
using PlasticGui.WorkspaceWindow.QueryViews.MergeRequests;
using Unity.PlasticSCM.Editor.UI;

namespace Unity.PlasticSCM.Editor
{
    internal class Sidebar :
        VisualElement,
        MergeRequestsSidebarPresetOperations.IUpdatePresetCounts
    {
        internal ListView ListView { get { return mListView; } }

        internal Sidebar(
            bool isGluonMode,
            Action<ViewSwitcher.TabType> showViewAction,
            Action<MergeRequestsSidebarPreset> showMergeRequestsPresetAction)
        {
            mIsGluonMode = isGluonMode;
            mShowViewAction = showViewAction;
            mShowMergeRequestsPresetAction = showMergeRequestsPresetAction;

            BuildComponents();
        }

        internal void OnEnable()
        {
            RegisterEvents();
        }

        internal void OnDisable()
        {
            UnRegisterEvents();
        }

        internal float GetTotalWidth()
        {
            return mTotalWidth;
        }

        internal int GetPresetCount(MergeRequestsSidebarPreset preset)
        {
            switch (preset)
            {
                case MergeRequestsSidebarPreset.NeedsMyReview:
                    return mNeedsMyReviewCount;
                case MergeRequestsSidebarPreset.OpenedByMe:
                    return mOpenedByMeCount;
            }

            return 0;
        }

        internal void SetHistoryVisible(bool isVisible)
        {
            if (mIsHistoryItemVisible == isVisible)
                return;

            mIsHistoryItemVisible = isVisible;
            RebuildItems();
        }

        internal void SetMergeVisible(bool isVisible)
        {
            if (mIsMergeItemVisible == isVisible)
                return;

            mIsMergeItemVisible = isVisible;
            RebuildItems();
        }

        internal void SetSelectedItemWithoutNotify(
            ViewSwitcher.TabType tabType,
            MergeRequestsSidebarPreset mergeRequestsPreset)
        {
            mSelectedTabType = tabType;
            mSelectedMergeRequestsPreset = mergeRequestsPreset;

            SelectItemWithoutNotify();
        }

        void MergeRequestsSidebarPresetOperations.IUpdatePresetCounts.UpdateNeedsMyReviewCount(
            int count)
        {
            mNeedsMyReviewCount = count;
            mListView.RefreshItems();
        }

        void MergeRequestsSidebarPresetOperations.IUpdatePresetCounts.UpdateOpenedByMeCount(
            int count)
        {
            mOpenedByMeCount = count;
            mListView.RefreshItems();
        }

        void OnSelectionChanged(IEnumerable<object> selectedItems)
        {
            int selectedIndex = mListView.selectedIndex;

            if (selectedIndex < 0)
                return;

            SidebarEntry entry = mItems[selectedIndex];

            mSelectedTabType = entry.TabType;
            mSelectedMergeRequestsPreset = entry.MergeRequestsPreset;

            if (entry.TabType == ViewSwitcher.TabType.MergeRequests)
            {
                mShowMergeRequestsPresetAction(entry.MergeRequestsPreset);
                return;
            }

            mShowViewAction(entry.TabType);
        }

        void BindItem(VisualElement element, int index)
        {
            SidebarItem item = (SidebarItem)element;
            SidebarEntry entry = mItems[index];

            bool bIsPresetEntry = entry.MergeRequestsPreset != MergeRequestsSidebarPreset.None;

            item.Update(bIsPresetEntry ? null : GetItemIcon(entry.TabType), entry.Text);
            item.UpdateCountBadge(GetPresetCount(entry.MergeRequestsPreset));
        }

        void RebuildItems()
        {
            mItems.Clear();
            mItems.AddRange(BuildItems(
                mIsGluonMode, mIsHistoryItemVisible, mIsMergeItemVisible));

            mListView.SetSelectionWithoutNotify(new int[0]);
            mListView.Rebuild();

            SelectItemWithoutNotify();
        }

        void SelectItemWithoutNotify()
        {
            int index = IndexOf(mItems, mSelectedTabType, mSelectedMergeRequestsPreset);

            if (index == -1)
            {
                mListView.SetSelectionWithoutNotify(new int[0]);
                return;
            }

            mListView.SetSelectionWithoutNotify(new int[] { index });
            mListView.ScrollToItem(index);
        }

        void RegisterEvents()
        {
            mListView.selectionChanged += OnSelectionChanged;
        }

        void UnRegisterEvents()
        {
            mListView.selectionChanged -= OnSelectionChanged;
        }

        void BuildComponents()
        {
            mTotalWidth = CalculateTotalWidth();

            style.flexShrink = 0;
            style.flexGrow = 1;
            style.width = mTotalWidth;
            style.borderRightWidth = BORDER_WIDTH;
            style.borderRightColor = UnityStyles.Colors.BarBorder;

            mItems.AddRange(BuildItems(
                mIsGluonMode, mIsHistoryItemVisible, mIsMergeItemVisible));

            mListView = new ListView(
                mItems,
                EditorGUIUtility.singleLineHeight,
                () => new SidebarItem(),
                BindItem);
            mListView.selectionType = SelectionType.Single;
            mListView.style.flexGrow = 1;

            Add(mListView);

            RegisterEvents();
        }

        static List<SidebarEntry> BuildItems(
            bool isGluonMode,
            bool isHistoryItemVisible,
            bool isMergeItemVisible)
        {
            List<SidebarEntry> result = new List<SidebarEntry>();

            result.Add(new SidebarEntry(
                ViewSwitcher.TabType.PendingChanges,
                PlasticLocalization.Name.PendingChangesViewTitle.GetString()));
            result.Add(new SidebarEntry(
                ViewSwitcher.TabType.IncomingChanges,
                PlasticLocalization.Name.IncomingChangesViewTitle.GetString()));
            result.Add(new SidebarEntry(
                ViewSwitcher.TabType.Changesets,
                PlasticLocalization.Name.ChangesetsViewTitle.GetString()));
            result.Add(new SidebarEntry(
                ViewSwitcher.TabType.Shelves,
                PlasticLocalization.Name.ShelvesViewTitle.GetString()));
            result.Add(new SidebarEntry(
                ViewSwitcher.TabType.Branches,
                PlasticLocalization.Name.BranchesViewTitle.GetString()));

            if (!isGluonMode)
            {
                result.Add(new SidebarEntry(
                    ViewSwitcher.TabType.Labels,
                    PlasticLocalization.Name.Labels.GetString()));
            }

            if (UVCSPlugin.IsMergeRequestsViewAvailable(isGluonMode))
            {
                result.Add(new SidebarEntry(
                    ViewSwitcher.TabType.MergeRequests,
                    PlasticLocalization.Name.MainSidebarMergeRequestsItem.GetString()));
                result.Add(new SidebarEntry(
                    ViewSwitcher.TabType.MergeRequests,
                    PlasticLocalization.Name.MainSidebarMergeRequestsNeedsMyReviewItem.GetString(),
                    MergeRequestsSidebarPreset.NeedsMyReview));
                result.Add(new SidebarEntry(
                    ViewSwitcher.TabType.MergeRequests,
                    PlasticLocalization.Name.MainSidebarMergeRequestsOpenedByMeItem.GetString(),
                    MergeRequestsSidebarPreset.OpenedByMe));
            }

            result.Add(new SidebarEntry(
                ViewSwitcher.TabType.Locks,
                PlasticLocalization.Name.LocksViewTitle.GetString()));

            if (isHistoryItemVisible)
            {
                result.Add(new SidebarEntry(
                    ViewSwitcher.TabType.History,
                    PlasticLocalization.Name.History.GetString()));
            }

            if (isMergeItemVisible)
            {
                result.Add(new SidebarEntry(
                    ViewSwitcher.TabType.Merge,
                    PlasticLocalization.Name.Merge.GetString()));
            }

            return result;
        }

        static int IndexOf(
            List<SidebarEntry> items,
            ViewSwitcher.TabType tabType,
            MergeRequestsSidebarPreset mergeRequestsPreset)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].TabType != tabType)
                    continue;

                if (items[i].MergeRequestsPreset != mergeRequestsPreset)
                    continue;

                return i;
            }

            return -1;
        }

        static float CalculateTotalWidth()
        {
            float result = MeasureMaxWidth.ForTexts(
                UnityStyles.ControlLabel,
                PlasticLocalization.Name.PendingChangesViewTitle.GetString(),
                PlasticLocalization.Name.IncomingChangesViewTitle.GetString(),
                PlasticLocalization.Name.ChangesetsViewTitle.GetString(),
                PlasticLocalization.Name.ShelvesViewTitle.GetString(),
                PlasticLocalization.Name.BranchesViewTitle.GetString(),
                PlasticLocalization.Name.Labels.GetString(),
                PlasticLocalization.Name.MainSidebarMergeRequestsItem.GetString(),
                PlasticLocalization.Name.LocksViewTitle.GetString(),
                PlasticLocalization.Name.History.GetString(),
                PlasticLocalization.Name.Merge.GetString());

            float presetItemsWidth = MeasureMaxWidth.ForTexts(
                UnityStyles.ControlLabel,
                PlasticLocalization.Name.MainSidebarMergeRequestsNeedsMyReviewItem.GetString(),
                PlasticLocalization.Name.MainSidebarMergeRequestsOpenedByMeItem.GetString());

            presetItemsWidth += SidebarItem.COUNT_BADGE_MARGIN + MeasureMaxWidth.ForTexts(
                UnityStyles.CountBadge, MAX_EXPECTED_COUNT_TEXT);

            result = Mathf.Max(result, presetItemsWidth);

            return result +
                SidebarItem.LEFT_MARGIN +
                SidebarItem.ICON_SIZE +
                SidebarItem.ICON_MARGIN +
                SidebarItem.RIGHT_MARGIN +
                BORDER_WIDTH;
        }

        static Texture GetItemIcon(ViewSwitcher.TabType tabType)
        {
            switch (tabType)
            {
                case ViewSwitcher.TabType.PendingChanges:
                    return Images.GetPendingChangesViewIcon();
                case ViewSwitcher.TabType.IncomingChanges:
                    return Images.GetIncomingChangesViewIcon();
                case ViewSwitcher.TabType.Changesets:
                    return Images.GetChangesetsIcon();
                case ViewSwitcher.TabType.Shelves:
                    return Images.GetShelveIcon();
                case ViewSwitcher.TabType.Branches:
                    return Images.GetBranchesIcon();
                case ViewSwitcher.TabType.Labels:
                    return Images.GetLabelIcon();
                case ViewSwitcher.TabType.Locks:
                    return Images.GetLockIcon();
                case ViewSwitcher.TabType.MergeRequests:
                    return Images.GetMergeRequestIcon();
                case ViewSwitcher.TabType.History:
                    return Images.GetHistoryIcon();
                case ViewSwitcher.TabType.Merge:
                    return Images.GetMergeViewIcon();
            }

            return null;
        }

        internal class SidebarEntry
        {
            internal ViewSwitcher.TabType TabType { get { return mTabType; } }
            internal MergeRequestsSidebarPreset MergeRequestsPreset
            {
                get { return mMergeRequestsPreset; }
            }
            internal string Text { get { return mText; } }

            internal SidebarEntry(
                ViewSwitcher.TabType tabType,
                string text,
                MergeRequestsSidebarPreset mergeRequestsPreset =
                    MergeRequestsSidebarPreset.None)
            {
                mTabType = tabType;
                mText = text;
                mMergeRequestsPreset = mergeRequestsPreset;
            }

            readonly ViewSwitcher.TabType mTabType;
            readonly MergeRequestsSidebarPreset mMergeRequestsPreset;
            readonly string mText;
        }

        ListView mListView;
        float mTotalWidth;
        int mNeedsMyReviewCount;
        int mOpenedByMeCount;
        bool mIsHistoryItemVisible;
        bool mIsMergeItemVisible;
        ViewSwitcher.TabType mSelectedTabType;
        MergeRequestsSidebarPreset mSelectedMergeRequestsPreset;

        readonly List<SidebarEntry> mItems = new List<SidebarEntry>();
        readonly Action<ViewSwitcher.TabType> mShowViewAction;
        readonly Action<MergeRequestsSidebarPreset> mShowMergeRequestsPresetAction;
        readonly bool mIsGluonMode;

        const float BORDER_WIDTH = 1;
        const string MAX_EXPECTED_COUNT_TEXT = "999";
    }
}
