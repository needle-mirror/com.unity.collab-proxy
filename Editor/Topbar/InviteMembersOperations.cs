using UnityEditor;

using Codice.Client.Common;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.UnityGateway;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.Views.InviteMembers;
using Unity.PlasticSCM.Editor.WebApi;

namespace Unity.PlasticSCM.Editor.Topbar
{
    internal interface IInviteMembersOperations
    {
        CurrentUserAdminCheckResponse IsUserAdmin(string server, string organizationName);
        bool TryShowInviteMembersDialog(RepositorySpec repSpec);
        void OpenUnityDashboardInviteUsersUrl(RepositorySpec repSpec);
    }

    internal class InviteMembersOperations : IInviteMembersOperations
    {
        CurrentUserAdminCheckResponse IInviteMembersOperations.IsUserAdmin(
            string server, string organizationName)
        {
            string authToken = AuthToken.GetForServer(server);

            if (string.IsNullOrEmpty(authToken))
                return null;

            return WebRestApiClient.PlasticScm.IsUserAdmin(organizationName, authToken);
        }

        bool IInviteMembersOperations.TryShowInviteMembersDialog(RepositorySpec repSpec)
        {
            if (!UnityGatewayServicesProvider.IsInitialized())
                return false;

            string projectId = CloudProjectSettings.projectId;
            string projectName = CloudProjectSettings.projectName;

            if (string.IsNullOrEmpty(projectId) || string.IsNullOrEmpty(projectName))
                return false;

            InviteMembersDialog.Show(projectId, projectName, repSpec);
            return true;
        }

        void IInviteMembersOperations.OpenUnityDashboardInviteUsersUrl(RepositorySpec repSpec)
        {
            OpenInviteUsersPage.Run(
                repSpec, UnityUrl.UnityDashboard.UnityCloudRequestSource.Editor);
        }
    }
}
