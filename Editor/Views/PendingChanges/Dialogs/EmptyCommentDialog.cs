using Codice.Client.Common;

using Codice.Client.Common.EventTracking;
using Codice.CM.Common;
using PlasticGui;

namespace Unity.PlasticSCM.Editor.Views.PendingChanges.Dialogs
{
    internal class EmptyCommentDialog
    {
        internal static bool ShouldContinueWithCheckin(WorkspaceInfo wkInfo)
        {
            return CanProceedWithEmptyComment(false, wkInfo);
        }

        internal static bool ShouldContinueWithShelve(WorkspaceInfo wkInfo)
        {
            return CanProceedWithEmptyComment(true, wkInfo);
        }

        static bool CanProceedWithEmptyComment(
            bool bShelve,
            WorkspaceInfo wkInfo)
        {
            bool checkBoxValue;
            GuiMessage.GuiMessageResponseButton result = GuiMessage.Get().ShowQuestionWithCheckBox(
                bShelve ?
                    PlasticLocalization.Name.NoShelveCommentTitle.GetString() :
                    PlasticLocalization.Name.NoCheckinCommentTitle.GetString(),
                bShelve ?
                    PlasticLocalization.Name.NoShelveCommentMessage.GetString() :
                    PlasticLocalization.Name.NoCheckinCommentMessage.GetString(),
                bShelve ?
                    PlasticLocalization.Name.SkipAndShelve.GetString() :
                    PlasticLocalization.Name.SkipAndCheckin.GetString(),
                string.Empty,
                PlasticLocalization.Name.AddComment.GetString(),
                GuiMessage.GuiMessageType.Informational,
                new MultiLinkLabelData(PlasticLocalization.Name.DoNotShowMessageAgain.GetString()),
                out checkBoxValue);

            if (result == GuiMessage.GuiMessageResponseButton.Neutral ||
                result == GuiMessage.GuiMessageResponseButton.None)
                return false;

            if (checkBoxValue)
            {
                TrackFeatureUseEvent.For(
                    PlasticGui.Plastic.API.GetRepositorySpec(wkInfo),
                    TrackFeatureUseEvent.Features.UnityPackage.EmptyComment.PendingChangesCheckinDialogDoNotShowMessageAgain);

                if (bShelve)
                    PlasticGuiConfig.Get().Configuration.ShowEmptyShelveCommentWarning = false;
                else
                    PlasticGuiConfig.Get().Configuration.ShowEmptyCommentWarning = false;
                PlasticGuiConfig.Get().Save();
            }

            if (result == GuiMessage.GuiMessageResponseButton.Positive)
            {
                TrackFeatureUseEvent.For(
                    PlasticGui.Plastic.API.GetRepositorySpec(wkInfo),
                    TrackFeatureUseEvent.Features.UnityPackage.EmptyComment.PendingChangesCheckinDialogCheckinAnyway);
                return true;
            }

            TrackFeatureUseEvent.For(
                PlasticGui.Plastic.API.GetRepositorySpec(wkInfo),
                TrackFeatureUseEvent.Features.UnityPackage.EmptyComment.PendingChangesCheckinDialogCancel);
            return false;
        }
    }
}
