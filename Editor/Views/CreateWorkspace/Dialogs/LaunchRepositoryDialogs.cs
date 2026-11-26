using UnityEditor;

using Codice.Client.Common;
using Codice.Client.Common.WebApi;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Home.Repositories;

namespace Unity.PlasticSCM.Editor.Views.CreateWorkspace.Dialogs
{
    internal class LaunchRepositoryDialogs : CreateWorkspaceView.IRepositoryDialogs
    {
        internal LaunchRepositoryDialogs(
            EditorWindow parentWindow,
            IPlasticWebRestApi plasticWebRestApi,
            IPlasticAPI plasticApi)
        {
            mParentWindow = parentWindow;
            mPlasticWebRestApi = plasticWebRestApi;
            mPlasticApi = plasticApi;
        }

        string CreateWorkspaceView.IRepositoryDialogs.BrowseRepository(string defaultServer)
        {
            return RepositoryExplorerDialog.BrowseRepository(
                mParentWindow,
                mPlasticWebRestApi,
                defaultServer);
        }

        RepositoryCreationData CreateWorkspaceView.IRepositoryDialogs.CreateRepository(
            string proposedRepositoryName,
            string proposedServer,
            string defaultServer)
        {
            return CreateRepositoryDialog.CreateRepository(
                mParentWindow,
                mPlasticWebRestApi,
                mPlasticApi,
                proposedRepositoryName,
                proposedServer,
                defaultServer,
                ClientConfig.Get().GetWorkspaceServer());
        }

        readonly EditorWindow mParentWindow;
        readonly IPlasticWebRestApi mPlasticWebRestApi;
        readonly IPlasticAPI mPlasticApi;
    }
}
