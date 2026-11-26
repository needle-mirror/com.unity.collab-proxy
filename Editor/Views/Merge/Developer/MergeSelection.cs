using System;
using System.Collections.Generic;

using PlasticGui;
using PlasticGui.WorkspaceWindow.Merge;
using Unity.PlasticSCM.Editor.UI.UIElements.Tree;

namespace Unity.PlasticSCM.Editor.Views.Merge.Developer
{
    internal static class MergeSelection
    {
        internal static List<IPlasticTreeNode> GetFirstNodeToSelect(
            UnityMergeTree mergeTree,
            Func<IPlasticTreeNode, bool> selectionFunc)
        {
            foreach (MergeChangesCategory category in mergeTree.GetNodes())
            {
                foreach (MergeChangeInfo changeInfo in category.GetChanges())
                {
                    if (selectionFunc(changeInfo))
                        return new List<IPlasticTreeNode>() { changeInfo };
                }
            }

            return null;
        }

        internal static List<string> GetPathsFromSelectedFileConflictsIncludingMeta(
            PlasticTree treeControl,
            UnityMergeTree mergeTree)
        {
            List<string> result = new List<string>();

            List<MergeChangeInfo> selection = new List<MergeChangeInfo>();

            foreach (MergeChangeInfo mergeChange in GetSelectedMergeChanges(treeControl))
            {
                if (mergeChange.CategoryType != MergeChangesCategory.Type.FileConflicts)
                    continue;

                selection.Add(mergeChange);
            }

            mergeTree.FillWithMeta(selection);

            foreach (MergeChangeInfo mergeChange in selection)
            {
                result.Add(mergeChange.GetPath());
            }

            return result;
        }

        internal static SelectedMergeChangesGroupInfo GetSelectedGroupInfo(
            PlasticTree treeControl, bool isIncomingMerge)
        {
            return GetSelectedMergeChangesGroupInfo.For(
                GetSelectedMergeChanges(treeControl), isIncomingMerge);
        }

        internal static List<MergeChangeInfo> GetSelectedMergeChanges(
            PlasticTree treeControl)
        {
            return treeControl.GetSelectedNodes<MergeChangeInfo>();
        }

        internal static MergeChangeInfo GetSingleSelectedMergeChange(
            PlasticTree treeControl)
        {
            if (treeControl.GetSelectedRowsCount() != 1)
                return null;

            return treeControl.GetSelectedNode<MergeChangeInfo>();
        }

        internal static bool SelectionHasMeta(
            PlasticTree treeControl,
            UnityMergeTree mergeTree)
        {
            MergeChangeInfo selectedChangeInfo = GetSingleSelectedMergeChange(treeControl);

            if (selectedChangeInfo == null)
                return false;

            return mergeTree.HasMeta(selectedChangeInfo);
        }
    }
}
