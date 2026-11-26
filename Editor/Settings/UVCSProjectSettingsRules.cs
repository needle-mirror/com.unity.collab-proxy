using Codice.Client.Common.EventTracking;
using Codice.CM.Common;

namespace Unity.PlasticSCM.Editor.Settings
{
    internal static class UVCSProjectSettingsRules
    {
        internal static bool IsToolbarButtonSettingVisible(bool isPluginEnabled)
        {
#if UNITY_6000_3_OR_NEWER
            return false;
#else
            return isPluginEnabled;
#endif
        }

        internal static bool AreFoldoutsVisible(bool isPluginEnabled, WorkspaceInfo wkInfo)
        {
            return isPluginEnabled && wkInfo != null;
        }

        internal static bool SwitchesOnWhenActivated(bool isBatchMode)
        {
            return !isBatchMode;
        }

        internal static bool SwitchesOffWhenDeactivated(bool isBuiltInPluginEnabled)
        {
            return !isBuiltInPluginEnabled;
        }

        internal static bool TracksPauseOrResume(WorkspaceInfo wkInfo)
        {
            return wkInfo != null;
        }

        internal static string GetPauseOrResumeFeature(bool isPluginEnabled)
        {
            return isPluginEnabled ?
                TrackFeatureUseEvent.Features.UnityPackage.DisableManually :
                TrackFeatureUseEvent.Features.UnityPackage.EnableManually;
        }
    }
}
