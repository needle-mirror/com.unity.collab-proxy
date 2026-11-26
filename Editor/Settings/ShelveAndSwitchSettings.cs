using Codice.Client.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.PendingChanges;

namespace Unity.PlasticSCM.Editor.Settings
{
    internal static class ShelveAndSwitchSettings
    {
        internal static ShelveAndSwitchSettingsData Load()
        {
            return new ShelveAndSwitchSettingsData(
                GetUndoBehavior(PlasticGuiConfig.Get().Configuration.ShelvingUndoBehavior),
                GetSwitchAction(ClientConfig.Get().GetPendingChangesOnSwitchAction()));
        }

        internal static void Save(ShelveAndSwitchSettingsData settings)
        {
            PlasticGuiConfig plasticGuiConfig = PlasticGuiConfig.Get();
            plasticGuiConfig.Configuration.ShelvingUndoBehavior = settings.UndoBehavior;
            plasticGuiConfig.Save();

            ClientConfigData configData = ClientConfig.Get().GetClientConfigData();
            configData.SetPendingChangesOnSwitchAction(settings.SwitchAction);
            ClientConfig.Get().Save(configData);
        }

        static UndoShelveBehavior GetUndoBehavior(UndoShelveBehavior undoBehavior)
        {
            if (undoBehavior == UndoShelveBehavior.UndoChanges ||
                undoBehavior == UndoShelveBehavior.KeepChanges)
                return undoBehavior;

            return UndoShelveBehavior.Ask;
        }

        static UserAction GetSwitchAction(UserAction switchAction)
        {
            if (switchAction == UserAction.NotDefined)
                return UserAction.Fail;

            if (switchAction == UserAction.None ||
                switchAction == UserAction.Warn ||
                switchAction == UserAction.Fail)
                return switchAction;

            return UserAction.Shelve;
        }
    }
}
