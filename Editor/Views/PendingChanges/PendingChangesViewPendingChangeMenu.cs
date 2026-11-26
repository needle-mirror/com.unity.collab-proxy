using System.Collections.Generic;
using System.Linq;
using Codice.Client.BaseCommands;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Commands;
using Codice.CM.Common;
using Codice.Utils;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Items;
using PlasticGui.WorkspaceWindow.Open;
using PlasticGui.WorkspaceWindow.PendingChanges;
using PlasticGui.WorkspaceWindow.PendingChanges.Changelists;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.Views.PendingChanges.Changelists;

namespace Unity.PlasticSCM.Editor.Views.PendingChanges
{
    internal class PendingChangesViewPendingChangeMenu
    {
        internal interface IMetaMenuOperations
        {
            void DiffMeta();
            void OpenMeta();
            void OpenMetaWith();
            void OpenMetaInExplorer();
            void HistoryMeta();
            void AnnotateMeta();
            bool SelectionHasMeta();
        }

        internal interface IAdvancedUndoMenuOperations
        {
            void UndoUnchanged();
            void UndoCheckoutsKeepingChanges();
        }

        internal PendingChangesViewPendingChangeMenu(
            WorkspaceInfo wkInfo,
            IPendingChangesMenuOperations pendingChangesMenuOperations,
            IChangelistMenuOperations changelistMenuOperations,
            IOpenMenuOperations openMenuOperations,
            IMetaMenuOperations metaMenuOperations,
            IAdvancedUndoMenuOperations advancedUndoMenuOperations,
            IFilesFilterPatternsMenuOperations filterMenuOperations,
            bool isGluonMode)
        {
            mPendingChangesMenuOperations = pendingChangesMenuOperations;
            mChangelistMenuOperations = changelistMenuOperations;
            mOpenMenuOperations = openMenuOperations;
            mMetaMenuOperations = metaMenuOperations;
            mAdvancedUndoMenuOperations = advancedUndoMenuOperations;
            mIsGluonMode = isGluonMode;

            mFilterMenuBuilder = new FilesFilterPatternsMenuBuilder(filterMenuOperations);
            mMoveToChangelistMenuBuilder = new MoveToChangelistMenuBuilder(
                wkInfo,
                changelistMenuOperations);

            BuildComponents();
        }

        internal void Populate(DropdownMenu menu)
        {
            GenericMenu genericMenu = new GenericMenu();

            UpdateMenuItems(genericMenu);

            GenericMenuToDropdownMenuBridge.Append(genericMenu, menu);
        }

        internal bool ProcessKeyActionIfNeeded(Event e)
        {
            PendingChangesMenuOperations operationToExecute =
                GetPendingChangesMenuOperation(e, mIsGluonMode);

            OpenMenuOperations openOperationToExecute =
                GetOpenMenuOperation(e);

            if (operationToExecute == PendingChangesMenuOperations.None &&
                openOperationToExecute == OpenMenuOperations.None)
                return false;

            SelectedChangesGroupInfo info =
                mPendingChangesMenuOperations.GetSelectedChangesGroupInfo();

            if (operationToExecute != PendingChangesMenuOperations.None)
                return ProcessKeyActionForPendingChangesMenu(
                    operationToExecute, mPendingChangesMenuOperations, info);

            return ProcessKeyActionForOpenMenu(
                openOperationToExecute, mOpenMenuOperations, info);
        }

        void OpenMenuItem_Click()
        {
            mOpenMenuOperations.Open();
        }

        void OpenWithMenuItem_Click()
        {
            mOpenMenuOperations.OpenWith();
        }

        void OpenInExplorerMenuItem_Click()
        {
            mOpenMenuOperations.OpenInExplorer();
        }

        void OpenMetaMenuItem_Click()
        {
            mMetaMenuOperations.OpenMeta();
        }

        void OpenMetaWithMenuItem_Click()
        {
            mMetaMenuOperations.OpenMetaWith();
        }

        void OpenMetaInExplorerMenuItem_Click()
        {
            mMetaMenuOperations.OpenMetaInExplorer();
        }

        void DiffMenuItem_Click()
        {
            mPendingChangesMenuOperations.Diff();
        }

        void DiffMetaMenuItem_Click()
        {
            mMetaMenuOperations.DiffMeta();
        }

        void UndoUnchangedMenuItem_Click()
        {
            mAdvancedUndoMenuOperations.UndoUnchanged();
        }

        void UndoCheckoutsKeepingChangesMenuItem_Click()
        {
            mAdvancedUndoMenuOperations.UndoCheckoutsKeepingChanges();
        }

        void UndoChangesMenuItem_Click()
        {
            mPendingChangesMenuOperations.UndoChanges();
        }

        void CheckoutMenuItem_Click()
        {
            mPendingChangesMenuOperations.ApplyLocalChanges();
        }

        void DeleteMenuItem_Click()
        {
            mPendingChangesMenuOperations.Delete();
        }

        void CopyFilePathMenuItem_Click()
        {
            mPendingChangesMenuOperations.CopyFilePath(relativePath: false);
        }

        void CopyRelativeFilePathMenuItem_Click()
        {
            mPendingChangesMenuOperations.CopyFilePath(relativePath: true);
        }

        void HistoryMenuItem_Click()
        {
            mPendingChangesMenuOperations.History();
        }

        void HistoryMetaMenuItem_Click()
        {
            mMetaMenuOperations.HistoryMeta();
        }

        void AnnotateMenuItem_Click()
        {
            mPendingChangesMenuOperations.Annotate();
        }

        void AnnotateMetaMenuItem_Click()
        {
            mMetaMenuOperations.AnnotateMeta();
        }

        void UpdateMenuItems(GenericMenu menu)
        {
            SelectedChangesGroupInfo info =
                mPendingChangesMenuOperations.GetSelectedChangesGroupInfo();

            PendingChangesMenuOperations operations =
                PendingChangesMenuUpdater.GetAvailableMenuOperations(info);

            ChangelistMenuOperations changelistOperations =
                ChangelistMenuOperations.None;

            OpenMenuOperations openOperations =
                GetOpenMenuOperations.ForPendingChangesView(info);

            bool useChangelists = PlasticGuiConfig.Get().
                Configuration.CommitUseChangeLists;

            if (useChangelists)
            {
                List<ChangeListInfo> selectedChangelists =
                    mChangelistMenuOperations.GetSelectedChangelistInfos();

                changelistOperations = ChangelistMenuUpdater.
                    GetAvailableMenuOperations(info, selectedChangelists);
            }

            if (operations == PendingChangesMenuOperations.None &&
                changelistOperations == ChangelistMenuOperations.None &&
                openOperations == OpenMenuOperations.None)
            {
                menu.AddDisabledItem(GetNoActionMenuItemContent());
                return;
            }

            UpdateOpenMenuItems(menu, openOperations);

            menu.AddSeparator(string.Empty);

            if (info.SelectedCount == 1)
                menu.AddItem(mDiffMenuItemContent, false, DiffMenuItem_Click);
            else
                menu.AddDisabledItem(mDiffMenuItemContent);

            if (mMetaMenuOperations.SelectionHasMeta())
            {
                if (info.SelectedCount == 1)
                    menu.AddItem(mDiffMetaMenuItemContent, false, DiffMetaMenuItem_Click);
                else
                    menu.AddDisabledItem(mDiffMetaMenuItemContent);
            }

            menu.AddSeparator(string.Empty);

            UpdateUndoMenuItems(operations, menu, info.SelectedChanges);

            menu.AddSeparator(string.Empty);

            if (operations.HasFlag(PendingChangesMenuOperations.ApplyLocalChanges))
                menu.AddItem(mCheckoutMenuItemContent, false, CheckoutMenuItem_Click);
            else
                menu.AddDisabledItem(mCheckoutMenuItemContent);

            if (operations.HasFlag(PendingChangesMenuOperations.Delete))
                menu.AddItem(mDeleteMenuItemContent, false, DeleteMenuItem_Click);
            else
                menu.AddDisabledItem(mDeleteMenuItemContent);

            menu.AddSeparator(string.Empty);

            if (operations.HasFlag(PendingChangesMenuOperations.CopyFilePath))
            {
                menu.AddItem(
                    mCopyFilePathMenuItemContent, false, CopyFilePathMenuItem_Click);
                menu.AddItem(
                    mCopyRelativeFilePathMenuItemContent, false, CopyRelativeFilePathMenuItem_Click);
            }
            else
            {
                menu.AddDisabledItem(mCopyFilePathMenuItemContent);
                menu.AddDisabledItem(mCopyRelativeFilePathMenuItemContent);
            }

            if (useChangelists)
            {
                menu.AddSeparator(string.Empty);

                mMoveToChangelistMenuBuilder.UpdateMenuItems(
                    menu,
                    changelistOperations,
                    info.SelectedChanges,
                    info.ChangelistsWithSelectedChanges);
            }

            menu.AddSeparator(string.Empty);

            mFilterMenuBuilder.UpdateMenuItems(
                menu, FilterMenuUpdater.GetMenuActions(info));

            menu.AddSeparator(string.Empty);

            if (operations.HasFlag(PendingChangesMenuOperations.History))
                menu.AddItem(mViewHistoryMenuItemContent, false, HistoryMenuItem_Click);
            else
                menu.AddDisabledItem(mViewHistoryMenuItemContent, false);

            if (!mIsGluonMode)
            {
                if (operations.HasFlag(PendingChangesMenuOperations.Annotate))
                    menu.AddItem(mViewAnnotateMenuItemContent, false, AnnotateMenuItem_Click);
                else
                    menu.AddDisabledItem(mViewAnnotateMenuItemContent, false);
            }

            if (mMetaMenuOperations.SelectionHasMeta())
            {
                if (operations.HasFlag(PendingChangesMenuOperations.History))
                    menu.AddItem(mViewHistoryMetaMenuItemContent, false, HistoryMetaMenuItem_Click);
                else
                    menu.AddDisabledItem(mViewHistoryMetaMenuItemContent);

                if (!mIsGluonMode)
                {
                    if (operations.HasFlag(PendingChangesMenuOperations.Annotate))
                        menu.AddItem(mViewAnnotateMetaMenuItemContent, false, AnnotateMetaMenuItem_Click);
                    else
                        menu.AddDisabledItem(mViewAnnotateMetaMenuItemContent);
                }
            }
        }

        void UpdateOpenMenuItems(GenericMenu menu, OpenMenuOperations operations)
        {
            if (!operations.HasFlag(OpenMenuOperations.Open) &&
                !operations.HasFlag(OpenMenuOperations.OpenWith) &&
                !operations.HasFlag(OpenMenuOperations.OpenInExplorer))
            {
                menu.AddDisabledItem(mOpenSubmenuItemContent);
                return;
            }

            if (operations.HasFlag(OpenMenuOperations.Open))
                menu.AddItem(mOpenMenuItemContent, false, OpenMenuItem_Click);
            else
                menu.AddDisabledItem(mOpenMenuItemContent);

            if (operations.HasFlag(OpenMenuOperations.OpenWith))
                menu.AddItem(mOpenWithMenuItemContent, false, OpenWithMenuItem_Click);
            else
                menu.AddDisabledItem(mOpenWithMenuItemContent);

            if (operations.HasFlag(OpenMenuOperations.OpenInExplorer))
                menu.AddItem(mOpenInExplorerMenuItemContent, false, OpenInExplorerMenuItem_Click);
            else
                menu.AddDisabledItem(mOpenInExplorerMenuItemContent);

            if (!mMetaMenuOperations.SelectionHasMeta())
                return;

            menu.AddSeparator(PlasticLocalization.GetString(PlasticLocalization.Name.ItemsMenuItemOpen) + "/");

            if (operations.HasFlag(OpenMenuOperations.Open))
                menu.AddItem(mOpenMetaMenuItemContent, false, OpenMetaMenuItem_Click);
            else
                menu.AddDisabledItem(mOpenMetaMenuItemContent);

            if (operations.HasFlag(OpenMenuOperations.OpenWith))
                menu.AddItem(mOpenMetaWithMenuItemContent, false, OpenMetaWithMenuItem_Click);
            else
                menu.AddDisabledItem(mOpenMetaWithMenuItemContent);

            if (operations.HasFlag(OpenMenuOperations.OpenInExplorer))
                menu.AddItem(mOpenMetaInExplorerMenuItemContent, false, OpenMetaInExplorerMenuItem_Click);
            else
                menu.AddDisabledItem(mOpenMetaInExplorerMenuItemContent);
        }

        void UpdateUndoMenuItems(PendingChangesMenuOperations operations, GenericMenu menu, List<ChangeInfo> changes)
        {
            if (!operations.HasFlag(PendingChangesMenuOperations.UndoChanges))
            {
                menu.AddDisabledItem(mUndoChangesMenuItemContent);
                return;
            }

            if (mIsGluonMode)
            {
                menu.AddItem(mUndoChangesMenuItemContent, false, UndoChangesMenuItem_Click);
                return;
            }

            if (changes.Any(change => !ChangeTypesOperator.AreEquals(change.ChangeTypes, ChangeTypes.CheckedOut)))
            {
                menu.AddItem(mUndoChangesMenuItemContent, false, UndoChangesMenuItem_Click);
            }

            if (changes.Any(change => ChangeTypesOperator.AreEquals(change.ChangeTypes, ChangeTypes.CheckedOut)))
            {
                menu.AddItem(mUndoUnchangedMenuItemContent, false, UndoUnchangedMenuItem_Click);
            }

            if (changes.Any(change =>
                    ChangeTypesOperator.ContainsAny(change.ChangeTypes, ChangeTypes.CheckedOut) &&
                    ChangeTypesOperator.ContainsOther(change.ChangeTypes, ChangeTypes.CheckedOut)))
            {
                menu.AddItem(mUndoCheckoutsKeepingChangesMenuItemContent, false, UndoCheckoutsKeepingChangesMenuItem_Click);
            }
        }

        GUIContent GetNoActionMenuItemContent()
        {
            if (mNoActionMenuItemContent == null)
            {
                mNoActionMenuItemContent = new GUIContent(PlasticLocalization.GetString(
                    PlasticLocalization.Name.NoActionMenuItem));
            }

            return mNoActionMenuItemContent;
        }

        void BuildComponents()
        {
            mOpenSubmenuItemContent = new GUIContent(
                PlasticLocalization.Name.ItemsMenuItemOpen.GetString());

            mOpenMenuItemContent = new GUIContent(
                UnityMenuItem.GetText(
                    PlasticLocalization.Name.ItemsMenuItemOpen.GetString(),
                    string.Format("{0} {1}",
                        PlasticLocalization.Name.ItemsMenuItemOpen.GetString(),
                        GetPlasticShortcut.ForOpen())));

            mOpenWithMenuItemContent = new GUIContent(
                UnityMenuItem.GetText(
                    PlasticLocalization.Name.ItemsMenuItemOpen.GetString(),
                    PlasticLocalization.Name.ItemsMenuItemOpenWith.GetString()));

            mOpenInExplorerMenuItemContent = new GUIContent(
                UnityMenuItem.GetText(
                    PlasticLocalization.Name.ItemsMenuItemOpen.GetString(),
                    PlatformIdentifier.IsMac() ?
                        PlasticLocalization.Name.ItemsMenuItemRevealInFinder.GetString() :
                        PlasticLocalization.Name.OpenInExplorerMenuItem.GetString()));

            mOpenMetaMenuItemContent = new GUIContent(
                UnityMenuItem.GetText(
                    PlasticLocalization.Name.ItemsMenuItemOpen.GetString(),
                    PlasticLocalization.Name.OpenMeta.GetString()));

            mOpenMetaWithMenuItemContent = new GUIContent(
                UnityMenuItem.GetText(
                    PlasticLocalization.Name.ItemsMenuItemOpen.GetString(),
                    PlasticLocalization.Name.OpenMetaWith.GetString()));

            mOpenMetaInExplorerMenuItemContent = new GUIContent(
                UnityMenuItem.GetText(
                    PlasticLocalization.Name.ItemsMenuItemOpen.GetString(),
                    PlatformIdentifier.IsMac() ?
                        PlasticLocalization.Name.RevealMetaInFinder.GetString() :
                        PlasticLocalization.Name.OpenMetaInExplorer.GetString()));

            mDiffMenuItemContent = new GUIContent(
                string.Format("{0} {1}",
                    PlasticLocalization.Name.DiffMenuItem.GetString(),
                    GetPlasticShortcut.ForDiff()));

            mDiffMetaMenuItemContent = new GUIContent(
                PlasticLocalization.Name.DiffMetaMenuItem.GetString());

            mUndoChangesMenuItemContent = new GUIContent(
                PlasticLocalization.Name.PendingChangesMenuItemUndoChanges.GetString());

            mUndoUnchangedMenuItemContent = new GUIContent(
                PlasticLocalization.Name.UndoUnchangedButton.GetString());

            mUndoCheckoutsKeepingChangesMenuItemContent = new GUIContent(
                PlasticLocalization.Name.UndoCheckoutsKeepingChanges.GetString());

            mCheckoutMenuItemContent = new GUIContent(
                PlasticLocalization.Name.PendingChangesMenuItemCheckout.GetString());

            mDeleteMenuItemContent = new GUIContent(
                string.Format("{0} {1}",
                    PlasticLocalization.Name.PendingChangesMenuItemDelete.GetString(),
                    GetPlasticShortcut.ForDelete()));

            mCopyFilePathMenuItemContent = new GUIContent(
                PlasticLocalization.Name.CopyFilePathMenuItem.GetString());

            mCopyRelativeFilePathMenuItemContent = new GUIContent(
                PlasticLocalization.Name.CopyRelativeFilePathMenuItem.GetString());

            mViewHistoryMenuItemContent = new GUIContent(
                string.Format("{0} {1}",
                    PlasticLocalization.Name.ViewHistoryMenuItem.GetString(),
                    GetPlasticShortcut.ForHistory()));

            mViewHistoryMetaMenuItemContent = new GUIContent(
                PlasticLocalization.Name.ViewHistoryMetaMenuItem.GetString());

            mViewAnnotateMenuItemContent = new GUIContent(
                string.Format("{0} {1}",
                    PlasticLocalization.Name.PendingChangesMenuItemAnnotate.GetString(),
                    GetPlasticShortcut.ForAnnotate()));

            mViewAnnotateMetaMenuItemContent = new GUIContent(
                PlasticLocalization.Name.AnnotateMetaPlasticMenu.GetString());

            mFilterMenuBuilder.BuildIgnoredSubmenuItem();
            mFilterMenuBuilder.BuildHiddenChangesSubmenuItem();

            mMoveToChangelistMenuBuilder.BuildComponents();
        }

        static bool ProcessKeyActionForPendingChangesMenu(
            PendingChangesMenuOperations operationToExecute,
            IPendingChangesMenuOperations pendingChangesMenuOperations,
            SelectedChangesGroupInfo info)
        {
            if (!IsApplicablePendingChangesMenuOperation(operationToExecute, info))
                return false;

            ProcessPendingChangesMenuOperation(
                operationToExecute, pendingChangesMenuOperations);

            return true;
        }

        static bool IsApplicablePendingChangesMenuOperation(
            PendingChangesMenuOperations operationToExecute,
            SelectedChangesGroupInfo info)
        {
            if (operationToExecute == PendingChangesMenuOperations.DiffWorkspaceContent)
                return info.SelectedCount == 1;

            return PendingChangesMenuUpdater
                .GetAvailableMenuOperations(info)
                .HasFlag(operationToExecute);
        }

        static bool ProcessKeyActionForOpenMenu(
            OpenMenuOperations openOperationToExecute,
            IOpenMenuOperations openMenuOperations,
            SelectedChangesGroupInfo info)
        {
            OpenMenuOperations openOperations =
                GetOpenMenuOperations.ForPendingChangesView(info);

            if (!openOperations.HasFlag(openOperationToExecute))
                return false;

            ProcessOpenMenuOperation(
                openOperationToExecute, openMenuOperations);

            return true;
        }

        static void ProcessPendingChangesMenuOperation(
            PendingChangesMenuOperations operationToExecute,
            IPendingChangesMenuOperations pendingChangesMenuOperations)
        {
            if (operationToExecute == PendingChangesMenuOperations.DiffWorkspaceContent)
            {
                pendingChangesMenuOperations.Diff();
                return;
            }

            if (operationToExecute == PendingChangesMenuOperations.Delete)
            {
                pendingChangesMenuOperations.Delete();
                return;
            }

            if (operationToExecute == PendingChangesMenuOperations.History)
            {
                pendingChangesMenuOperations.History();
                return;
            }

            if (operationToExecute == PendingChangesMenuOperations.Annotate)
            {
                pendingChangesMenuOperations.Annotate();
                return;
            }
        }

        static void ProcessOpenMenuOperation(
            OpenMenuOperations openOperationToExecute,
            IOpenMenuOperations openMenuOperations)
        {
            if (openOperationToExecute == OpenMenuOperations.Open)
            {
                openMenuOperations.Open();
                return;
            }
        }

        static PendingChangesMenuOperations GetPendingChangesMenuOperation(Event e, bool isGluonMode)
        {
            if (Keyboard.IsControlOrCommandKeyPressed(e) && Keyboard.IsKeyPressed(e, KeyCode.D))
                return PendingChangesMenuOperations.DiffWorkspaceContent;

            if (Keyboard.IsKeyPressed(e, KeyCode.Delete))
                return PendingChangesMenuOperations.Delete;

            if (Keyboard.IsControlOrCommandKeyPressed(e) && Keyboard.IsKeyPressed(e, KeyCode.H))
                return PendingChangesMenuOperations.History;

            if (Keyboard.IsControlOrCommandKeyPressed(e) && Keyboard.IsKeyPressed(e, KeyCode.T) &&
                !isGluonMode)
                return PendingChangesMenuOperations.Annotate;

            return PendingChangesMenuOperations.None;
        }

        static OpenMenuOperations GetOpenMenuOperation(Event e)
        {
            if (Keyboard.IsShiftPressed(e) && Keyboard.IsKeyPressed(e, KeyCode.O))
                return OpenMenuOperations.Open;

            return OpenMenuOperations.None;
        }

        GUIContent mNoActionMenuItemContent;

        GUIContent mOpenSubmenuItemContent;
        GUIContent mOpenMenuItemContent;
        GUIContent mOpenWithMenuItemContent;
        GUIContent mOpenInExplorerMenuItemContent;
        GUIContent mOpenMetaMenuItemContent;
        GUIContent mOpenMetaWithMenuItemContent;
        GUIContent mOpenMetaInExplorerMenuItemContent;
        GUIContent mDiffMenuItemContent;
        GUIContent mDiffMetaMenuItemContent;
        GUIContent mUndoChangesMenuItemContent;
        GUIContent mUndoUnchangedMenuItemContent;
        GUIContent mUndoCheckoutsKeepingChangesMenuItemContent;
        GUIContent mCheckoutMenuItemContent;
        GUIContent mDeleteMenuItemContent;
        GUIContent mCopyFilePathMenuItemContent;
        GUIContent mCopyRelativeFilePathMenuItemContent;
        GUIContent mViewHistoryMenuItemContent;
        GUIContent mViewHistoryMetaMenuItemContent;
        GUIContent mViewAnnotateMenuItemContent;
        GUIContent mViewAnnotateMetaMenuItemContent;

        readonly IMetaMenuOperations mMetaMenuOperations;
        readonly IOpenMenuOperations mOpenMenuOperations;
        readonly IChangelistMenuOperations mChangelistMenuOperations;
        readonly IPendingChangesMenuOperations mPendingChangesMenuOperations;
        readonly IAdvancedUndoMenuOperations mAdvancedUndoMenuOperations;
        readonly FilesFilterPatternsMenuBuilder mFilterMenuBuilder;
        readonly MoveToChangelistMenuBuilder mMoveToChangelistMenuBuilder;
        readonly bool mIsGluonMode;
    }
}
