using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.WebApi;

namespace Unity.PlasticSCM.Editor.Topbar
{
    internal interface ICloudOrganizationOperations
    {
        bool IsUnityOrganization(string server);
        SubscriptionDetailsResponse GetSubscriptionDetails(string server, string organizationName);
    }

    internal class CloudOrganizationOperations : ICloudOrganizationOperations
    {
        bool ICloudOrganizationOperations.IsUnityOrganization(string server)
        {
            return OrganizationsInformation.IsUnityOrganization(server);
        }

        SubscriptionDetailsResponse ICloudOrganizationOperations.GetSubscriptionDetails(
            string server, string organizationName)
        {
            string authToken = AuthToken.GetForServer(server);

            if (string.IsNullOrEmpty(authToken))
                return null;

            return WebRestApiClient.PlasticScm.GetSubscriptionDetails(
                organizationName, authToken);
        }
    }
}
