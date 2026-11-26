using System.Collections.Generic;

using Codice.CM.Common;
using PlasticGui.WorkspaceWindow.QueryViews;
using Unity.PlasticSCM.Editor.UI.UIElements.Table;

namespace Unity.PlasticSCM.Editor.Views.QueryViews
{
    internal static class QueryViewTableSelection
    {
        internal static T GetSelectedInfo<T>(PlasticTable<object> plasticTable)
            where T : RepObjectInfo
        {
            if (plasticTable.GetSelectedRowsCount() == 0)
                return default(T);

            return GetSelectedInfos<T>(plasticTable)[0];
        }

        internal static RepositorySpec GetSelectedRepository(
            PlasticTable<object> plasticTable,
            IGetRepositorySpec getRepositorySpec)
        {
            if (plasticTable.GetSelectedRowsCount() == 0)
                return null;

            return GetSelectedRepositories(plasticTable, getRepositorySpec)[0];
        }

        internal static List<T> GetSelectedInfos<T>(PlasticTable<object> plasticTable)
            where T : RepObjectInfo
        {
            List<T> result = new List<T>();

            foreach (object row in plasticTable.GetSelectedRows())
                result.Add((T)RepObjectInfoView.GetRepObjectInfo(row));

            return result;
        }

        internal static List<RepositorySpec> GetSelectedRepositories(
            PlasticTable<object> plasticTable,
            IGetRepositorySpec getRepositorySpec)
        {
            List<RepositorySpec> result = new List<RepositorySpec>();

            foreach (object row in plasticTable.GetSelectedRows())
                result.Add(QueryViewTableDefinition.GetRepositorySpec(row, getRepositorySpec));

            return result;
        }
    }
}
