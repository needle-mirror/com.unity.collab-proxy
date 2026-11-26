using Codice.CM.Common;

namespace Unity.PlasticSCM.Editor.Views.PendingChanges.Dialogs
{
    internal class LaunchEmptyCommentDialog : PendingChangesTab.IEmptyCommentDialog
    {
        internal LaunchEmptyCommentDialog(WorkspaceInfo wkInfo)
        {
            mWkInfo = wkInfo;
        }

        bool PendingChangesTab.IEmptyCommentDialog.ShouldContinueWithCheckin()
        {
            return EmptyCommentDialog.ShouldContinueWithCheckin(mWkInfo);
        }

        bool PendingChangesTab.IEmptyCommentDialog.ShouldContinueWithShelve()
        {
            return EmptyCommentDialog.ShouldContinueWithShelve(mWkInfo);
        }

        readonly WorkspaceInfo mWkInfo;
    }
}
