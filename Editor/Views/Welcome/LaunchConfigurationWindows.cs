using Codice.Client.Common.WebApi;
using Unity.PlasticSCM.Editor.Configuration.CloudEdition.Welcome;
using Unity.PlasticSCM.Editor.Configuration.TeamEdition;

namespace Unity.PlasticSCM.Editor.Views.Welcome
{
    internal class LaunchConfigurationWindows : WelcomeView.IConfigurationWindows
    {
        bool WelcomeView.IConfigurationWindows.RunAutoLogin(AutoLogin.IWelcomeView welcomeView)
        {
            return new AutoLogin().Run(welcomeView);
        }

        void WelcomeView.IConfigurationWindows.ShowCloudEditionWelcomeWindow(
            IPlasticWebRestApi restApi,
            AutoLogin.IWelcomeView welcomeView)
        {
            CloudEditionWelcomeWindow.ShowWindow(restApi, welcomeView);
        }

        void WelcomeView.IConfigurationWindows.ShowTeamEditionConfigurationWindow(
            IPlasticWebRestApi restApi,
            AutoLogin.IWelcomeView welcomeView)
        {
            TeamEditionConfigurationWindow.ShowWindow(restApi, welcomeView);
        }
    }
}
