using System;
using System.Collections.Generic;

using Codice.Client.Commands.CheckIn;
using Codice.Client.Common;
using Codice.Client.Common.Threading;
using Codice.CM.Common;
using Codice.CM.Common.Checkin.Partial;
using GluonGui;
using PlasticGui;
using PlasticGui.Gluon;
using PlasticGui.WorkspaceWindow;
using PlasticGui.WorkspaceWindow.PendingChanges;
using Unity.PlasticSCM.Editor.UI;

namespace Unity.PlasticSCM.Editor.AssetMenu.Dialogs
{
    internal static class CheckinDialogOperations
    {
        internal static void CheckinPaths(
            WorkspaceInfo wkInfo,
            List<string> paths,
            string comment,
            IWorkspaceWindow workspaceWindow,
            IPlasticDialogCloser dialog,
            GuiMessage.IGuiMessage guiMessage,
            IProgressControls progressControls,
            IMergeViewLauncher mergeViewLauncher,
            IPendingChangesUpdater pendingChangesUpdater)
        {
            progressControls.ShowProgress(
                PlasticLocalization.Name.CheckinInFilesProgress.GetString());

            IThreadWaiter waiter = ThreadWaiter.GetWaiter(50);
            waiter.Execute(
                /*threadOperationDelegate*/ delegate
                {
                    PlasticGui.Plastic.API.ApplyLocalChangesForCheckin(wkInfo, paths);

                    CheckinParams ciParams = new CheckinParams();
                    ciParams.paths = paths.ToArray();
                    ciParams.comment = comment;
                    ciParams.time = DateTime.MinValue;
                    ciParams.flags = CheckinFlags.Recurse | CheckinFlags.ProcessSymlinks;

                    PlasticGui.Plastic.API.CreateCheckInOperation().Run(wkInfo, ciParams);
                },
                /*afterOperationDelegate*/ delegate
                {
                    progressControls.HideProgress();
                    dialog.CloseDialog();

                    if (waiter.Exception is CmClientMergeNeededException ||
                        waiter.Exception is CmMergeNeededException)
                    {
                        if (!UserWantsToShowIncomingView(guiMessage))
                            return;

                        ShowWindow.UVCS();

                        ShowIncomingChanges.FromCheckin(
                            wkInfo,
                            mergeViewLauncher,
                            progressControls);

                        return;
                    }

                    if (waiter.Exception != null)
                    {
                        ExceptionsHandler.DisplayException(waiter.Exception);
                        return;
                    }

                    if (pendingChangesUpdater != null)
                        pendingChangesUpdater.Update(DateTime.Now);

                    workspaceWindow.RefreshView(ViewType.HistoryView);
                    workspaceWindow.RefreshView(ViewType.BranchesView);
                    workspaceWindow.RefreshView(ViewType.ChangesetsView);
                    workspaceWindow.RefreshView(ViewType.LocksView);
                    workspaceWindow.RefreshView(ViewType.BranchExplorerView);
                });
        }

        internal static void CheckinPathsPartial(
            WorkspaceInfo wkInfo,
            List<string> paths,
            string comment,
            ViewHost viewHost,
            IPlasticDialogCloser dialog,
            GuiMessage.IGuiMessage guiMessage,
            IProgressControls progressControls,
            IGluonViewSwitcher gluonViewSwitcher,
            IPendingChangesUpdater pendingChangesUpdater)
        {
            progressControls.ShowProgress(
                PlasticLocalization.Name.CheckinInFilesProgress.GetString());

            IThreadWaiter waiter = ThreadWaiter.GetWaiter(50);
            waiter.Execute(
                /*threadOperationDelegate*/ delegate
                {
                    PlasticGui.Plastic.API.ApplyLocalChangesForCheckin(wkInfo, paths);

                    PlasticGui.Plastic.API.PartialCheckin(wkInfo, paths, comment);
                },
                /*afterOperationDelegate*/ delegate
                {
                    progressControls.HideProgress();

                    dialog.CloseDialog();

                    if (waiter.Exception is CheckinConflictsException)
                    {
                        if (!UserWantsToShowIncomingView(guiMessage))
                            return;

                        ShowWindow.UVCS();

                        gluonViewSwitcher.ShowIncomingChangesView();
                        return;
                    }

                    if (waiter.Exception != null)
                    {
                        ExceptionsHandler.DisplayException(waiter.Exception);
                        return;
                    }

                    if (pendingChangesUpdater != null)
                        pendingChangesUpdater.Update(DateTime.Now);

                    viewHost.RefreshView(ViewType.HistoryView);
                    viewHost.RefreshView(ViewType.LocksView);
                });
        }

        static bool UserWantsToShowIncomingView(GuiMessage.IGuiMessage guiMessage)
        {
            GuiMessage.GuiMessageResponseButton result = guiMessage.ShowQuestion(
                PlasticLocalization.GetString(PlasticLocalization.Name.CheckinConflictsTitle),
                PlasticLocalization.GetString(PlasticLocalization.Name.UnityCheckinConflictsExplanation),
                PlasticLocalization.GetString(PlasticLocalization.Name.CheckinShowIncomingChangesView),
                PlasticLocalization.GetString(PlasticLocalization.Name.CancelButton),
                null);

            return result == GuiMessage.GuiMessageResponseButton.Positive;
        }
    }
}
