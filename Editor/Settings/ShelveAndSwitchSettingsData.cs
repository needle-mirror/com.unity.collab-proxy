using Codice.Client.Common;
using PlasticGui.WorkspaceWindow.PendingChanges;

namespace Unity.PlasticSCM.Editor.Settings
{
    internal class ShelveAndSwitchSettingsData
    {
        internal UndoShelveBehavior UndoBehavior { get { return mUndoBehavior; } }
        internal UserAction SwitchAction { get { return mSwitchAction; } }

        internal ShelveAndSwitchSettingsData(
            UndoShelveBehavior undoBehavior,
            UserAction switchAction)
        {
            mUndoBehavior = undoBehavior;
            mSwitchAction = switchAction;
        }

        readonly UndoShelveBehavior mUndoBehavior;
        readonly UserAction mSwitchAction;
    }
}
