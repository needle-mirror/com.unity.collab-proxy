using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.Views.MergeRequests.BranchPopup;

namespace Unity.PlasticSCM.Editor.Views.MergeRequests
{
    internal class BranchDropDown : VisualElement, BranchesListPopupWindow.IOperations
    {
        internal BranchInfo SelectedBranch { get { return mSelectedBranch; } }
        internal Button DropDownButton { get { return mDropDownButton; } }
        internal Label BranchNameLabel { get { return mBranchNameLabel; } }

        internal BranchDropDown(
            RepositorySpec repSpec,
            Action<BranchInfo> onSelectionChanged)
        {
            mRepSpec = repSpec;
            mOnSelectionChanged = onSelectionChanged;

            BuildComponents(out mDropDownButton, out mBranchNameLabel);

            RegisterEvents();
        }

        internal void SetForSource(WorkspaceInfo wkInfo, BranchInfo initialBranch)
        {
            mWkInfo = wkInfo;
            mSourceBranchId = NO_SOURCE_BRANCH;
            mAncestorBranchGuids.Clear();
            mSecondarySectionName = PlasticLocalization.Name.RecentBranchesSection.GetString();

            mSelectedBranch = initialBranch;
            SetBranchName(initialBranch.Name);
        }

        internal void SetForDestination(
            long sourceBranchId,
            List<BranchInfo> ancestors,
            long initialSelectedBranchId)
        {
            mWkInfo = null;
            mSourceBranchId = sourceBranchId;
            mAncestorBranchGuids.Clear();
            foreach (BranchInfo ancestor in ancestors)
                mAncestorBranchGuids.Add(ancestor.GUID);
            mSecondarySectionName = PlasticLocalization.Name.AncestorBranchesSection.GetString();

            if (ancestors.Count == 0)
            {
                mSelectedBranch = null;
                SetBranchName(string.Empty);
                return;
            }

            BranchInfo initial =
                FindBranchById(ancestors, initialSelectedBranchId) ?? ancestors[0];
            mSelectedBranch = initial;
            SetBranchName(initial.Name);
        }

        internal void OnDisable()
        {
            UnRegisterEvents();
        }

        void BranchesListPopupWindow.IOperations.SelectBranch(BranchInfo branchInfo)
        {
            mSelectedBranch = branchInfo;
            SetBranchName(branchInfo.Name);
            mOnSelectionChanged(branchInfo);
        }

        void RegisterEvents()
        {
            mDropDownButton.clicked += DropDownButton_Clicked;
            mBranchNameLabel.RegisterCallback<GeometryChangedEvent>(
                BranchNameLabel_GeometryChanged);
        }

        void UnRegisterEvents()
        {
            mDropDownButton.clicked -= DropDownButton_Clicked;
            mBranchNameLabel.UnregisterCallback<GeometryChangedEvent>(
                BranchNameLabel_GeometryChanged);
        }

        void DropDownButton_Clicked()
        {
            if (mSecondarySectionName == null)
                return;

            UnityEditor.PopupWindow.Show(
                mDropDownButton.worldBound,
                new BranchesListPopupWindow(
                    this,
                    mRepSpec,
                    ResolveSecondaryBranchGuids(),
                    mSecondarySectionName,
                    mSourceBranchId));
        }

        void BranchNameLabel_GeometryChanged(GeometryChangedEvent e)
        {
            if (e.oldRect.width == e.newRect.width)
                return;

            ApplyPathTrimming();
        }

        List<Guid> ResolveSecondaryBranchGuids()
        {
            if (mWkInfo != null)
                return RecentBranchesSettings.GetRecentBranches(
                    PlasticGuiConfig.GetConfigFile(), mWkInfo.Id);

            return new List<Guid>(mAncestorBranchGuids);
        }

        void SetBranchName(string branchName)
        {
            mFullBranchName = branchName;
            ApplyPathTrimming();
        }

        void ApplyPathTrimming()
        {
            float availableWidth = mBranchNameLabel.contentRect.width;

            if (string.IsNullOrEmpty(mFullBranchName) ||
                float.IsNaN(availableWidth) ||
                availableWidth <= 0)
            {
                mBranchNameLabel.text = mFullBranchName;
                mDropDownButton.tooltip = null;
                return;
            }

            bool bWasTrimmed;
            mBranchNameLabel.text = PathTrimming.TruncatePath(
                mFullBranchName,
                availableWidth,
                new LabelCalcTextSize(mBranchNameLabel),
                out bWasTrimmed);

            mDropDownButton.tooltip = bWasTrimmed ? mFullBranchName : null;
        }

        void BuildComponents(out Button dropDownButton, out Label branchNameLabel)
        {
            branchNameLabel = new Label();
            branchNameLabel.style.flexGrow = 1;
            branchNameLabel.style.flexShrink = 1;
            branchNameLabel.style.flexBasis = 0;
            branchNameLabel.style.minWidth = 0;
            branchNameLabel.style.whiteSpace = WhiteSpace.NoWrap;
            branchNameLabel.style.overflow = Overflow.Hidden;
            branchNameLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
            branchNameLabel.style.paddingLeft = 0;
            branchNameLabel.style.marginLeft = 0;

            VisualElement arrow = new VisualElement();
            arrow.AddToClassList(Styles.DROPDOWN_ARROW_CLASS_NAME);
            arrow.style.marginLeft = ControlBuilder.Margin.DEFAULT;

            dropDownButton = new Button();
            dropDownButton.style.flexDirection = FlexDirection.Row;
            dropDownButton.style.alignItems = Align.Center;
            dropDownButton.style.flexGrow = 1;
            dropDownButton.style.flexShrink = 1;
            dropDownButton.style.minWidth = 0;
            dropDownButton.Add(branchNameLabel);
            dropDownButton.Add(arrow);

            style.flexDirection = FlexDirection.Row;
            style.flexShrink = 1;
            style.minWidth = 0;
            Add(dropDownButton);
        }

        static BranchInfo FindBranchById(List<BranchInfo> branches, long id)
        {
            foreach (BranchInfo branch in branches)
            {
                if (branch.Id == id)
                    return branch;
            }

            return null;
        }

        WorkspaceInfo mWkInfo;
        BranchInfo mSelectedBranch;
        long mSourceBranchId = NO_SOURCE_BRANCH;
        string mSecondarySectionName;
        string mFullBranchName = string.Empty;

        readonly Button mDropDownButton;
        readonly Label mBranchNameLabel;
        readonly RepositorySpec mRepSpec;
        readonly Action<BranchInfo> mOnSelectionChanged;
        readonly List<Guid> mAncestorBranchGuids = new List<Guid>();

        const long NO_SOURCE_BRANCH = -1;
    }
}
