using System;
using System.Collections.Generic;

using Codice.Client.Common;
using Codice.Client.Common.Threading;
using Codice.CM.Common;
using PlasticGui;
using Unity.PlasticSCM.Editor.StatusBar;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.WebApi;

namespace Unity.PlasticSCM.Editor.Views.PendingChanges
{
    internal interface IDrawOperationSuccess
    {
        void InStatusBar(WindowStatusBar windowStatusBar);
        void InEmptyState(EmptyStateMessagePanel emptyStatePanel);
    }

    internal class NotifySuccessForCreatedChangeset : IDrawOperationSuccess
    {
        internal NotifySuccessForCreatedChangeset(
            CreatedChangesetData createdChangesetData,
            Action openLink,
            Action copyLink,
            Action redrawInEmptyState)
        {
            mCreatedChangesetData = createdChangesetData;
            mOpenLink = openLink;
            mCopyLink = copyLink;
            mRedrawInEmptyState = redrawInEmptyState;
        }

        void IDrawOperationSuccess.InStatusBar(WindowStatusBar windowStatusBar)
        {
            windowStatusBar.NotifyContent(
                new PendingChangesStatusSuccessNotificationContent(
                    BuildSuccessMessage(mCreatedChangesetData, mOpenLink),
                    mCopyLink),
                Images.GetStatusBarSuccessIcon());
        }

        void IDrawOperationSuccess.InEmptyState(EmptyStateMessagePanel emptyStatePanel)
        {
            if (!mCanInviteMembersFromPendingChangesAlreadyCalculated &&
                mCreatedChangesetData.OperationType == CreatedChangesetData.Type.Checkin)
            {
                EnableInviteMembersIfFirstCheckinAndAdmin(mCreatedChangesetData.RepositorySpec.Server);
                mCanInviteMembersFromPendingChangesAlreadyCalculated = true;
            }

            emptyStatePanel.UpdateContentWithLinks(
                BuildSuccessMessage(mCreatedChangesetData, mOpenLink),
                bDrawOkIcon: true);

            emptyStatePanel.SetImageAction(
                Images.GetClipboardIcon(),
                PlasticLocalization.Name.DiffLinkButtonTooltip.GetString(),
                mCopyLink);

            if (!mCanInviteMembersFromPendingChanges)
                return;

            emptyStatePanel.SetExplanationLink(
                PlasticLocalization.Name.InviteOtherTeamMembers.GetString(),
                InviteOtherTeamMembers);
        }

        void InviteOtherTeamMembers()
        {
            OpenInviteUsersPage.Run(
                mCreatedChangesetData.RepositorySpec,
                UnityUrl.UnityDashboard.UnityCloudRequestSource.Editor);
        }

        void EnableInviteMembersIfFirstCheckinAndAdmin(string server)
        {
            if (!PlasticGui.Plastic.API.IsCloud(server))
                return;

            bool isFirstCheckin = !BoolSetting.Load(
                UnityConstants.FIRST_CHECKIN_SUBMITTED, false);

            if (!isFirstCheckin)
                return;

            BoolSetting.Save(true, UnityConstants.FIRST_CHECKIN_SUBMITTED);

            string organizationName = ServerOrganizationParser.GetOrganizationFromServer(server);

            CurrentUserAdminCheckResponse response = null;

            IThreadWaiter waiter = ThreadWaiter.GetWaiter(50);
            waiter.Execute(
                /*threadOperationDelegate*/
                delegate
                {
                    string authToken = AuthToken.GetForServer(server);

                    if (string.IsNullOrEmpty(authToken))
                        return;

                    response = WebRestApiClient.PlasticScm.IsUserAdmin(organizationName, authToken);
                },
                /*afterOperationDelegate*/
                delegate
                {
                    if (response == null || !response.IsCurrentUserAdmin)
                        return;

                    mCanInviteMembersFromPendingChanges = true;

                    mRedrawInEmptyState();
                });
        }

        static MultiLinkLabelData BuildSuccessMessage(
            CreatedChangesetData createdChangesetData,
            Action openLink)
        {
            return new MultiLinkLabelData(
                GetSuccessMessage(createdChangesetData.OperationType),
                new List<string> { GetLinkText(createdChangesetData) },
                new List<Action> { openLink });
        }

        static string GetSuccessMessage(CreatedChangesetData.Type operationType)
        {
            if (operationType == CreatedChangesetData.Type.Checkin)
            {
                return string.Concat(
                    PlasticLocalization.Name.CheckinCompleted.GetString(),
                    " ",
                    "{0} " + PlasticLocalization.Name.CheckinChangesetWasCreatedPart.GetString());
            }

            return PlasticLocalization.Name.ShelveCreatedMessage.GetString() + ".";
        }

        static string GetLinkText(CreatedChangesetData data)
        {
            if (data.OperationType == CreatedChangesetData.Type.Checkin)
            {
                return string.Format("{0} {1}",
                    PlasticLocalization.Name.Changeset.GetString(),
                    data.CreatedChangesetId.ToString());
            }

            return string.Format("{0} {1}",
                PlasticLocalization.Name.Shelve.GetString().ToLower(),
                Math.Abs(data.CreatedChangesetId).ToString());
        }

        bool mCanInviteMembersFromPendingChangesAlreadyCalculated;
        bool mCanInviteMembersFromPendingChanges;

        readonly Action mRedrawInEmptyState;
        readonly Action mCopyLink;
        readonly Action mOpenLink;
        readonly CreatedChangesetData mCreatedChangesetData;
    }

    internal class NotifySuccessForUndo : IDrawOperationSuccess
    {
        void IDrawOperationSuccess.InStatusBar(WindowStatusBar windowStatusBar)
        {
            windowStatusBar.NotifyMessage(
                PlasticLocalization.Name.UndoCompleted.GetString(),
                Images.GetStatusBarSuccessIcon());
        }

        void IDrawOperationSuccess.InEmptyState(EmptyStateMessagePanel emptyStatePanel)
        {
            emptyStatePanel.UpdateContent(
                PlasticLocalization.Name.UndoCompleted.GetString(),
                bDrawOkIcon: true);
        }
    }
}
