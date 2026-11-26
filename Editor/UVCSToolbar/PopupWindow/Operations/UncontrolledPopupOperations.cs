using Codice.Utils;
using Unity.PlasticSCM.Editor.Settings;

namespace Unity.PlasticSCM.Editor.Toolbar.PopupWindow.Operations
{
    internal class UncontrolledPopupOperations : UncontrolledPopupWindow.IOperations
    {
        internal UncontrolledPopupOperations(
            UVCSPlugin uvcsPlugin,
            IUpdateToolbarButtonVisibility updateToolbarButtonVisibility)
        {
            mUVCSPlugin = uvcsPlugin;
            mUpdateToolbarButtonVisibility = updateToolbarButtonVisibility;
        }

        void UncontrolledPopupWindow.IOperations.ShowUVCSWindow()
        {
            SwitchUVCSPlugin.OnIfNeeded(mUVCSPlugin);
        }

        void UncontrolledPopupWindow.IOperations.ShowUVCSSettings()
        {
            VCSBuiltInPlugin.EnsureProviderAsync();
            OpenUVCSProjectSettings.ByDefault();
        }

        void UncontrolledPopupWindow.IOperations.HideUVCSToolbarButton()
        {
            mUpdateToolbarButtonVisibility.Hide();
        }

        void UncontrolledPopupWindow.IOperations.OpenUVCSLandingPageInBrowser()
        {
            OpenBrowser.TryOpen("https://unity.com/solutions/version-control");
        }

        readonly IUpdateToolbarButtonVisibility mUpdateToolbarButtonVisibility;
        readonly UVCSPlugin mUVCSPlugin;
    }
}
