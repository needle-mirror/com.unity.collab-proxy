using System;

using UnityEngine.UIElements;

using Codice.Client.Commands;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.BrowseRepository;
using PlasticGui.WorkspaceWindow.QueryViews;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Progress;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.UI.UIElements.Tree;

namespace Unity.PlasticSCM.Editor.Views.BrowseRepository
{
    internal class BrowseRepositoryPanel : VisualElement, FillBrowseRepositoryView.IUpdateView
    {
        internal PlasticTree Tree { get { return mTree; } }
        internal EmptyStateMessagePanel EmptyStatePanel { get { return mEmptyStatePanel; } }
        internal IProgressControls ProgressControls { get { return mProgressControls; } }

        internal BrowseRepositoryPanel(
            WorkspaceInfo wkInfo,
            IGetRepositorySpec getRepositorySpec,
            Action repaint)
        {
            mWkInfo = wkInfo;
            mGetRepositorySpec = getRepositorySpec;
            mRepaint = repaint;

            mProgressControls = new ProgressControlsForViews();

            BuildComponents();

            ShowEmptyState();
        }

        internal void ClearInfo()
        {
            mSelectedLabelInfo = null;

            ShowEmptyState();
        }

        internal void UpdateInfo(MarkerExtendedInfo selectedLabelInfo)
        {
            mSelectedLabelInfo = selectedLabelInfo;

            mFillBrowseRepositoryView.FillView(
                mWkInfo,
                mGetRepositorySpec.Get(),
                selectedLabelInfo.Changeset,
                this,
                mProgressControls);
        }

        internal void OnEnable()
        {
            mTree.OnEnable();
        }

        internal void OnDisable()
        {
            mTree.OnDisable();
        }

        internal void Update()
        {
            mProgressControls.UpdateProgress(mRepaint);

            UpdateProgressOverlay();
        }

        void FillBrowseRepositoryView.IUpdateView.UpdateTree(
            TreeContent treeContent, BrowseRepositoryTree browseRepositoryTree)
        {
            if (mSelectedLabelInfo == null ||
                mSelectedLabelInfo.Changeset != treeContent.ChangesetId)
                return;

            mTree.FillItemsAndSelectRows(browseRepositoryTree, null, null);

            ShowTree();

            mFillBrowseRepositoryView.LoadQueuedBranches(this);
        }

        void FillBrowseRepositoryView.IUpdateView.UpdateBranches()
        {
            mTree.TreeView.RefreshItems();
        }

        void ShowEmptyState()
        {
            mEmptyStatePanel.UpdateContent(
                PlasticLocalization.Name.NoContentToBrowseExplanation.GetString());
            mEmptyStatePanel.SetVisible(true);
            mTree.SetVisible(false);
        }

        void ShowTree()
        {
            mEmptyStatePanel.UpdateContent(string.Empty);
            mEmptyStatePanel.SetVisible(false);
            mTree.SetVisible(true);
        }

        void UpdateProgressOverlay()
        {
            bool bIsOperationRunning = mProgressControls.IsOperationRunning();

            mTree.SetEnabled(!bIsOperationRunning);

            mProgressOverlay.Update(bIsOperationRunning, mProgressControls.ProgressData);
        }

        void OnExpandedChanged(IPlasticTreeNode node, bool bIsExpanded)
        {
            string relativePath = ((BrowseRepositoryTreeNode)node).RelativePath;

            if (bIsExpanded)
            {
                mExpandedPathsCache.AddExpandedPath(relativePath);
                return;
            }

            mExpandedPathsCache.RemoveExpandedPath(relativePath);
        }

        void BuildComponents()
        {
            mTree = new PlasticTree(
                BrowseRepositoryTreeDefinition.BuildColumns(),
                BrowseRepositoryTreeDefinition.BuildCellRenderFunction(
                    () => mTree.TreeView.RefreshItems()),
                BrowseRepositoryTreeDefinition.BuildExpandRootFunction(mExpandedPathsCache),
                SelectionType.Multiple,
                UnityConstants.BROWSE_REPOSITORY_TREE_NAME,
                legacySettingsName: UnityConstants.BROWSE_REPOSITORY_LEGACY_TABLE_SETTINGS_NAME,
                legacySettingsColumnNamesByIndex:
                    BrowseRepositoryTreeDefinition.LEGACY_COLUMN_NAMES_BY_INDEX,
                defaultSortColumnName: BrowseRepositoryTreeDefinition.ITEM_COLUMN_NAME,
                afterExpandChangedAction: OnExpandedChanged);

            mEmptyStatePanel = new EmptyStateMessagePanel();

            mProgressOverlay = new ViewProgressOverlay();

            VisualElement treeArea = new VisualElement();
            treeArea.style.flexGrow = 1;
            treeArea.Add(mTree);
            treeArea.Add(mEmptyStatePanel);

            VisualElement content = EntriesPacker.CreateVPanel(
                treeArea,
                mProgressOverlay.Element);
            content.style.flexGrow = 1;

            style.flexGrow = 1;
            style.flexBasis = 0;
            Add(content);
        }

        MarkerExtendedInfo mSelectedLabelInfo;
        PlasticTree mTree;
        EmptyStateMessagePanel mEmptyStatePanel;
        ViewProgressOverlay mProgressOverlay;

        readonly FillBrowseRepositoryView mFillBrowseRepositoryView =
            new FillBrowseRepositoryView();
        readonly ExpandedPathsCache mExpandedPathsCache = new ExpandedPathsCache();
        readonly ProgressControlsForViews mProgressControls;
        readonly WorkspaceInfo mWkInfo;
        readonly IGetRepositorySpec mGetRepositorySpec;
        readonly Action mRepaint;
    }
}
