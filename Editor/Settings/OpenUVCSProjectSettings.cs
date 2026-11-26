using UnityEditor;

using Unity.PlasticSCM.Editor.UI;

#if !UNITY_6000_3_OR_NEWER
using SettingsWindow = Unity.PlasticSCM.Editor.UnityInternals.UnityEditor.SettingsWindow;
#endif

namespace Unity.PlasticSCM.Editor.Settings
{
    internal static class OpenUVCSProjectSettings
    {
        internal static void ByDefault()
        {
            OpenVersionControlProjectSettings()?.ExpandAllFoldouts();
        }

        internal static void InDiffAndMergeFoldout()
        {
            OpenVersionControlProjectSettings()?.ExpandOnlyFoldout(
                ProjectSettingsFoldout.DiffAndMerge);
        }

        internal static void InShelveAndSwitchFoldout()
        {
            OpenVersionControlProjectSettings()?.ExpandOnlyFoldout(
                ProjectSettingsFoldout.ShelveAndSwitch);
        }

        internal static void InOtherFoldout()
        {
            OpenVersionControlProjectSettings()?.ExpandOnlyFoldout(
                ProjectSettingsFoldout.Other);
        }

        static UVCSProjectSettingsProvider OpenVersionControlProjectSettings()
        {
            SettingsWindow.Show(SettingsScope.Project, UnityConstants.PROJECT_SETTINGS_TAB_PATH);

            return UVCSProjectSettingsProvider.GetIfActive();
        }
    }
}
