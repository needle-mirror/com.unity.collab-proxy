using System.Collections.Generic;

using PlasticGui.WorkspaceWindow.Diff;
using Unity.PlasticSCM.Editor.UI.UIElements.Tree;

namespace Unity.PlasticSCM.Editor.Views.Diff
{
    internal static class DiffTreeSelection
    {
        internal static List<ClientDiffInfo> GetSelectedDiffs(
            PlasticTree treeControl,
            UnityDiffTree diffTree)
        {
            List<ClientDiffInfo> result = treeControl.GetSelectedNodes<ClientDiffInfo>();

            diffTree.FillWithMeta(result);

            return result;
        }

        internal static List<ClientDiffInfo> GetSelectedDiffsWithoutMeta(
            PlasticTree treeControl)
        {
            return treeControl.GetSelectedNodes<ClientDiffInfo>();
        }

        internal static ClientDiffInfo GetSelectedDiff(
            PlasticTree treeControl)
        {
            return treeControl.GetSelectedNode<ClientDiffInfo>();
        }

        internal static void SelectFirstDiff(PlasticTree treeControl)
        {
            treeControl.SelectFirstRowThatMatches(node => node is ClientDiffInfo);
        }
    }
}
