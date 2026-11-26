using Codice.CM.Common;
using PlasticGui.WorkspaceWindow.QueryViews;
using Unity.PlasticSCM.Editor.UI.UIElements.Table;

namespace Unity.PlasticSCM.Editor.Views.MergeRequests
{
    internal static class MergeRequestsSelection
    {
        internal static int GetSelectedMergeRequestsCount(
            PlasticTable<object> mergeRequestsTable)
        {
            return mergeRequestsTable.GetSelectedRowsCount();
        }

        internal static ReviewInfo GetSelectedMergeRequest(
            PlasticTable<object> mergeRequestsTable)
        {
            object selectedRow = mergeRequestsTable.GetSelectedRow();

            if (selectedRow == null)
                return null;

            return MergeRequestsTableDefinition.GetReviewInfo(selectedRow);
        }

        internal static RepositorySpec GetSelectedRepository(
            PlasticTable<object> mergeRequestsTable,
            IGetRepositorySpec getRepositorySpec)
        {
            object selectedRow = mergeRequestsTable.GetSelectedRow();

            if (selectedRow == null)
                return null;

            return MergeRequestsTableDefinition.GetRepositorySpec(selectedRow, getRepositorySpec);
        }
    }
}
