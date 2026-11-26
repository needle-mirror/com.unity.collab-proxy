using System;
using System.Collections.Generic;

using UnityEditor.UIElements;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.BranchesList;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Views.BranchesList
{
    internal class BranchesListPanel : VisualElement
    {
        internal interface IClickListener
        {
            void OnBranchClicked(BranchInfo branchInfo);
        }

        internal ToolbarSearchField SearchField { get { return mSearchField; } }
        internal Button NewBranchButton { get { return mNewBranchButton; } }
        internal ListView List { get { return mList; } }
        internal EmptyStateMessagePanel EmptyStatePanel { get { return mEmptyStatePanel; } }
        internal ErrorPanel ErrorPanel { get { return mErrorPanel; } }

        internal BranchesListPanel(
            string secondarySectionName,
            Func<BranchInfo> fetchWorkingBranch,
            IClickListener clickListener,
            Action<string> createBranchAction,
            Action retryAction)
        {
            mSecondarySectionName = secondarySectionName;
            mFetchWorkingBranch = fetchWorkingBranch;
            mClickListener = clickListener;
            mCreateBranchAction = createBranchAction;

            BuildComponents(
                retryAction,
                out mSearchField,
                out mNewBranchButton,
                out mList,
                out mEmptyStatePanel,
                out mErrorPanel);

            SetModel(BranchesListModel.BuildEmpty());
        }

        internal void OnEnable()
        {
            mSearchField.RegisterValueChangedCallback(SearchField_ValueChanged);
            mSearchField.RegisterCallback<GeometryChangedEvent>(
                SearchField_FirstGeometryChanged);
            mSearchField.RegisterCallback<FocusOutEvent>(SearchField_FocusOut);
        }

        internal void OnDisable()
        {
            mSearchField.UnregisterValueChangedCallback(SearchField_ValueChanged);
            mSearchField.UnregisterCallback<GeometryChangedEvent>(
                SearchField_FirstGeometryChanged);
            mSearchField.UnregisterCallback<FocusOutEvent>(SearchField_FocusOut);
        }

        internal void SetModel(BranchesListModel model)
        {
            mModel = model;
            mModel.ApplyFilter(new Filter(mSearchField.value));

            UpdateContent();
        }

        void SearchField_FirstGeometryChanged(GeometryChangedEvent e)
        {
            mSearchField.UnregisterCallback<GeometryChangedEvent>(
                SearchField_FirstGeometryChanged);

            FocusSearchField();
        }

        void SearchField_FocusOut(FocusOutEvent e)
        {
            mSearchField.schedule.Execute(FocusSearchField);
        }

        void FocusSearchField()
        {
            mSearchField.Q<TextField>().Focus();
        }

        void SearchField_ValueChanged(ChangeEvent<string> e)
        {
            if (mDelayedFilterItem == null)
            {
                mDelayedFilterItem = schedule.Execute(ApplyFilter)
                    .StartingIn(SEARCH_DELAY_MS);
                return;
            }

            mDelayedFilterItem.ExecuteLater(SEARCH_DELAY_MS);
        }

        void ApplyFilter()
        {
            mModel.ApplyFilter(new Filter(mSearchField.value));

            UpdateContent();
        }

        void CreateBranch()
        {
            mCreateBranchAction(mSearchField.value);
        }

        void UpdateContent()
        {
            if (mModel.HasErrors)
            {
                mErrorPanel.SetError(mModel.Exception);
                ShowOnly(mErrorPanel);
                return;
            }

            if (mModel.IsLoading)
            {
                mEmptyStatePanel.UpdateContent(
                    PlasticLocalization.Name.LoadingBranches.GetString());
                SetCreateBranchActionVisible(false);
                ShowOnly(mEmptyStatePanel);
                return;
            }

            if (mModel.IsEmpty)
            {
                UpdateNoMatchContent();
                ShowOnly(mEmptyStatePanel);
                return;
            }

            mItems = BuildItems(mModel.Branches, mSecondarySectionName);
            mList.itemsSource = mItems;
            mList.Rebuild();

            ShowOnly(mList);
        }

        void UpdateNoMatchContent()
        {
            if (mCreateBranchAction == null)
            {
                mEmptyStatePanel.UpdateContent(
                    PlasticLocalization.Name.NoBranchesMatchingFilters.GetString());
                return;
            }

            mEmptyStatePanel.UpdateContentWithExplanation(
                PlasticLocalization.Name.NoBranchesMatchingFilters.GetString(),
                PlasticLocalization.Name.CreateANewBranchInstead.GetString());
            SetCreateBranchActionVisible(true);
        }

        void SetCreateBranchActionVisible(bool bIsVisible)
        {
            if (mEmptyStatePanel.PrimaryActionButton == null)
                return;

            mEmptyStatePanel.PrimaryActionButton.SetVisible(bIsVisible);
        }

        void ShowOnly(VisualElement visibleElement)
        {
            mList.SetVisible(visibleElement == mList);
            mEmptyStatePanel.SetVisible(visibleElement == mEmptyStatePanel);
            mErrorPanel.SetVisible(visibleElement == mErrorPanel);
        }

        VisualElement MakeRow()
        {
            SectionPanel sectionPanel = new SectionPanel();

            BranchPanel branchPanel = new BranchPanel(
                () => mSearchField.value,
                mFetchWorkingBranch,
                mClickListener);
            branchPanel.RegisterEvents();

            VisualElement result = new VisualElement();
            result.style.backgroundColor = UnityStyles.Colors.PopupListBackground;
            result.Add(sectionPanel);
            result.Add(branchPanel);
            return result;
        }

        void BindRow(VisualElement row, int index)
        {
            SectionPanel sectionPanel = row.Q<SectionPanel>();
            BranchPanel branchPanel = row.Q<BranchPanel>();

            SectionInfo sectionInfo = mItems[index] as SectionInfo;
            bool bIsSection = sectionInfo != null;

            sectionPanel.SetVisible(bIsSection);
            branchPanel.SetVisible(!bIsSection);

            if (bIsSection)
            {
                sectionPanel.UpdateSectionName(sectionInfo.SectionName);
                return;
            }

            branchPanel.UpdateBranchInfo((BranchInfo)mItems[index]);
        }

        void BuildComponents(
            Action retryAction,
            out ToolbarSearchField searchField,
            out Button newBranchButton,
            out ListView list,
            out EmptyStateMessagePanel emptyStatePanel,
            out ErrorPanel errorPanel)
        {
            searchField = new ToolbarSearchField();
            searchField.style.width = StyleKeyword.Auto;
            searchField.style.flexGrow = 1;
            searchField.style.flexShrink = 1;
            searchField.style.height = SEARCH_FIELD_HEIGHT;
            searchField.style.marginLeft = ControlBuilder.Margin.DEFAULT;
            searchField.style.marginRight = ControlBuilder.Margin.DEFAULT;
            searchField.style.marginTop = ControlBuilder.Margin.DEFAULT;
            searchField.style.marginBottom = ControlBuilder.Margin.DEFAULT;
            searchField.Q<TextField>().textEdition.placeholder =
                PlasticLocalization.Name.FilterWaterMark.GetString();

            newBranchButton = null;

            VisualElement searchRow = EntriesPacker.CreateHPanel(searchField);
            searchRow.style.alignItems = Align.Center;

            if (mCreateBranchAction != null)
            {
                newBranchButton = ControlBuilder.Button.CreateButton(
                    PlasticLocalization.Name.NewBranchButton.GetString(),
                    CreateBranch);
                newBranchButton.style.minWidth = NEW_BRANCH_BUTTON_MIN_WIDTH;
                newBranchButton.style.flexShrink = 0;
                newBranchButton.style.marginLeft = 0;
                newBranchButton.style.marginRight = ControlBuilder.Margin.DEFAULT;
                searchRow.Add(newBranchButton);
            }

            list = new ListView();
            list.virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;
            list.selectionType = SelectionType.None;
            list.makeItem = MakeRow;
            list.bindItem = BindRow;
            list.destroyItem = DestroyRow;
            list.style.flexGrow = 1;
            list.style.flexBasis = 0;
            list.style.backgroundColor = UnityStyles.Colors.PopupListBackground;
            list.style.marginLeft = POPUP_BORDER_WIDTH;
            list.style.marginRight = POPUP_BORDER_WIDTH;
            list.style.marginBottom = POPUP_BORDER_WIDTH;

            emptyStatePanel = new EmptyStateMessagePanel();

            if (mCreateBranchAction != null)
            {
                emptyStatePanel.SetPrimaryAction(
                    PlasticLocalization.Name.CreateNewBranchButton.GetString(),
                    CreateBranch);
            }

            errorPanel = new ErrorPanel(retryAction);

            VisualElement contentArea = new VisualElement();
            contentArea.style.flexGrow = 1;
            contentArea.style.flexBasis = 0;
            contentArea.Add(list);
            contentArea.Add(emptyStatePanel);
            contentArea.Add(errorPanel);

            style.flexGrow = 1;
            Add(searchRow);
            Add(contentArea);
        }

        static List<object> BuildItems(
            ClassifiedBranchesList branches,
            string secondarySectionName)
        {
            List<object> result = new List<object>();

            if (branches.IsMainBranchVisible)
            {
                result.Add(new SectionInfo(
                    PlasticLocalization.Name.MainBranchSection.GetString()));
                result.Add(branches.MainBranch);
            }

            if (branches.AreSecondaryBranchesVisible)
            {
                result.Add(new SectionInfo(secondarySectionName));
                result.AddRange(branches.SecondaryBranches);
            }

            if (branches.AreOtherBranchesVisible)
            {
                result.Add(new SectionInfo(
                    PlasticLocalization.Name.OtherBranchesSection.GetString()));
                result.AddRange(branches.OtherBranches);
            }

            return result;
        }

        static void DestroyRow(VisualElement row)
        {
            row.Q<BranchPanel>().UnRegisterEvents();
        }

        BranchesListModel mModel;
        List<object> mItems = new List<object>();
        IVisualElementScheduledItem mDelayedFilterItem;

        readonly ToolbarSearchField mSearchField;
        readonly Button mNewBranchButton;
        readonly ListView mList;
        readonly EmptyStateMessagePanel mEmptyStatePanel;
        readonly ErrorPanel mErrorPanel;

        readonly string mSecondarySectionName;
        readonly Func<BranchInfo> mFetchWorkingBranch;
        readonly IClickListener mClickListener;
        readonly Action<string> mCreateBranchAction;

        const int SEARCH_FIELD_HEIGHT = 19;
        const int NEW_BRANCH_BUTTON_MIN_WIDTH = 110;
        const int POPUP_BORDER_WIDTH = 1;
        internal const long SEARCH_DELAY_MS =
            (long)(UnityConstants.SEARCH_DELAYED_INPUT_ACTION_INTERVAL * 1000);
    }
}
