using System;
using System.Net.Http;
using System.Net.Http.Headers;

using Unity.Plastic.Newtonsoft.Json;

using Codice.Client.Common.WebApi;
using Codice.Client.Common.WebApi.Responses;
using Codice.LogWrapper;
using ErrorResponse = PlasticGui.WebApi.Responses.ErrorResponse;

namespace Unity.PlasticSCM.Editor.WebApi
{
    internal static class WebRestApiClient
    {
        internal static class PlasticScm
        {
            internal static TokenExchangeResponse TokenExchange(string unityAccessToken)
            {
                Uri endpoint = mWebApiUris.GetFullUri(string.Format(TokenExchangeEndpoint, unityAccessToken));

                try
                {
                    return GetResponse<TokenExchangeResponse>(endpoint, authHeaderValue: null);
                }
                catch (Exception ex)
                {
                    mLog.ErrorFormat(
                        "Unable to exchange tokens '{0}': {1}",
                        endpoint.ToString(), ex.Message);

                    mLog.DebugFormat(
                        "StackTrace:{0}{1}",
                        Environment.NewLine, ex.StackTrace);

                    return null;
                }
            }

            internal static CurrentUserAdminCheckResponse IsUserAdmin(
                string organizationName,
                string authToken)
            {
                Uri endpoint = mWebApiUris.GetFullUri(IsUserAdminEndpoint, organizationName);

                try
                {
                    return GetResponse<CurrentUserAdminCheckResponse>(
                        endpoint, new AuthenticationHeaderValue("Basic", authToken));
                }
                catch (Exception ex)
                {
                    mLog.ErrorFormat(
                       "Unable to retrieve is user admin '{0}': {1}",
                       endpoint.ToString(), ex.Message);

                    mLog.DebugFormat(
                        "StackTrace:{0}{1}",
                        Environment.NewLine, ex.StackTrace);

                    return new CurrentUserAdminCheckResponse
                    {
                        Error = BuildLoggedErrorFields(ex, endpoint)
                    };
                }
            }

            internal static SubscriptionDetailsResponse GetSubscriptionDetails(
                string organizationName,
                string authToken)
            {
                Uri endpoint = mWebApiUris.GetFullUri(SubscriptionDetailsEndpoint, organizationName);

                try
                {
                    return GetResponse<SubscriptionDetailsResponse>(
                        endpoint, new AuthenticationHeaderValue("Basic", authToken));
                }
                catch (Exception ex)
                {
                    mLog.ErrorFormat(
                       "Unable to retrieve subscription details '{0}': {1}",
                       endpoint.ToString(), ex.Message);

                    mLog.DebugFormat(
                        "StackTrace:{0}{1}",
                        Environment.NewLine, ex.StackTrace);

                    return null;
                }
            }

            const string TokenExchangeEndpoint = "api/oauth/unityid/exchange/{0}";
            const string IsUserAdminEndpoint = "api/cloud/organizations/{0}/is-user-admin";
            const string SubscriptionDetailsEndpoint = "api/cloud/organizations/{0}/subscription-details";

            static readonly PlasticWebApiUris mWebApiUris = PlasticWebApiUris.BuildDefault();
        }

        internal static TRes GetResponse<TRes>(Uri endpoint, AuthenticationHeaderValue authHeaderValue)
        {
            using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, endpoint))
            {
                request.Headers.Authorization = authHeaderValue;

                using (HttpResponseMessage response = mHttpClient.SendAsync(request).GetAwaiter().GetResult())
                {
                    response.EnsureSuccessStatusCode();

                    string json = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

                    if (string.IsNullOrEmpty(json))
                        return default(TRes);

                    return JsonConvert.DeserializeObject<TRes>(json);
                }
            }
        }

        static ErrorResponse.ErrorFields BuildLoggedErrorFields(
            Exception ex, Uri endpoint)
        {
            LogException(ex, endpoint);

            return new ErrorResponse.ErrorFields
            {
                ErrorCode = ErrorCodes.ClientError,
                Message = ex.Message
            };
        }

        static void LogException(Exception ex, Uri endpoint)
        {
            mLog.ErrorFormat(
                "There was an error while calling '{0}': {1}",
                endpoint.ToString(), ex.Message);

            mLog.DebugFormat(
                "StackTrace:{0}{1}",
                Environment.NewLine, ex.StackTrace);
        }

        static readonly HttpClient mHttpClient = new HttpClient();

        static readonly ILog mLog = PlasticApp.GetLogger("WebRestApiClient");
    }
}
