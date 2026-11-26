using System;

using UnityEngine;
using UnityEngine.UIElements;

using PlasticGui;
using PlasticGui.WorkspaceWindow.QueryViews.MergeRequests;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements.DataGrid;

namespace Unity.PlasticSCM.Editor.Views.MergeRequests
{
    internal class MergeRequestsViewMenu : ProcessDataGridEvent.IPlasticContextMenu
    {
        internal MergeRequestsViewMenu(ICodeReviewMenuOperations codeReviewMenuOperations)
        {
            mCodeReviewMenuOperations = codeReviewMenuOperations;

            BuildComponents();
        }

        void ProcessDataGridEvent.IPlasticContextMenu.Populate(DropdownMenu menu)
        {
            CodeReviewMenuOperations operations = GetAvailableMenuOperations(
                mCodeReviewMenuOperations);

            AddCodeReviewMenuItem(
                mOpenMenuItemText,
                menu,
                operations,
                CodeReviewMenuOperations.Open,
                OpenMenuItem_Click);

            AddCodeReviewMenuItem(
                mSwitchToBranchMenuItemText,
                menu,
                operations,
                CodeReviewMenuOperations.SwitchToBranch,
                SwitchToBranchMenuItem_Click);

            menu.AppendSeparator();

            AddCodeReviewMenuItem(
                mDeleteMenuItemText,
                menu,
                operations,
                CodeReviewMenuOperations.Delete,
                DeleteMenuItem_Click);
        }

        internal bool ProcessKeyActionIfNeeded(Event e)
        {
            CodeReviewMenuOperations operationToExecute = GetMenuOperations(e);

            if (operationToExecute == CodeReviewMenuOperations.None)
                return false;

            CodeReviewMenuOperations operations = GetAvailableMenuOperations(
                mCodeReviewMenuOperations);

            if (!operations.HasFlag(operationToExecute))
                return false;

            ProcessMenuOperation(operationToExecute, mCodeReviewMenuOperations);
            return true;
        }

        void OpenMenuItem_Click()
        {
            mCodeReviewMenuOperations.Open();
        }

        void SwitchToBranchMenuItem_Click()
        {
            mCodeReviewMenuOperations.SwitchToBranch();
        }

        void DeleteMenuItem_Click()
        {
            mCodeReviewMenuOperations.Delete();
        }

        static CodeReviewMenuOperations GetAvailableMenuOperations(
            ICodeReviewMenuOperations codeReviewMenuOperations)
        {
            return CodeReviewMenuUpdater.GetAvailableMenuOperations(
                codeReviewMenuOperations.GetSelectedCount(),
                codeReviewMenuOperations.GetSelectedReview()?.TargetType);
        }

        static void AddCodeReviewMenuItem(
            string menuItemText,
            DropdownMenu menu,
            CodeReviewMenuOperations operations,
            CodeReviewMenuOperations operationsToCheck,
            Action menuFunction)
        {
            menu.AppendAction(
                menuItemText,
                action => menuFunction(),
                operations.HasFlag(operationsToCheck) ?
                    DropdownMenuAction.AlwaysEnabled :
                    DropdownMenuAction.AlwaysDisabled);
        }

        static void ProcessMenuOperation(
            CodeReviewMenuOperations operationToExecute,
            ICodeReviewMenuOperations codeReviewMenuOperations)
        {
            if (operationToExecute == CodeReviewMenuOperations.Open)
            {
                codeReviewMenuOperations.Open();
                return;
            }

            if (operationToExecute == CodeReviewMenuOperations.SwitchToBranch)
            {
                codeReviewMenuOperations.SwitchToBranch();
                return;
            }

            if (operationToExecute == CodeReviewMenuOperations.Delete)
            {
                codeReviewMenuOperations.Delete();
                return;
            }
        }

        static CodeReviewMenuOperations GetMenuOperations(Event e)
        {
            if (Keyboard.IsShiftPressed(e) &&
                Keyboard.IsKeyPressed(e, KeyCode.O))
                return CodeReviewMenuOperations.Open;

            if (Keyboard.IsControlOrCommandAndShiftKeyPressed(e) &&
                Keyboard.IsKeyPressed(e, KeyCode.W))
                return CodeReviewMenuOperations.SwitchToBranch;

            if (Keyboard.IsKeyPressed(e, KeyCode.Delete))
                return CodeReviewMenuOperations.Delete;

            return CodeReviewMenuOperations.None;
        }

        void BuildComponents()
        {
            mOpenMenuItemText = string.Format("{0} {1}",
                PlasticLocalization.Name.CodeReviewMenuItemOpen.GetString(),
                GetPlasticShortcut.ForOpen());

            mSwitchToBranchMenuItemText = string.Format("{0} {1}",
                PlasticLocalization.Name.BranchMenuItemSwitchToBranch.GetString(),
                GetPlasticShortcut.ForSwitch());

            mDeleteMenuItemText = string.Format("{0} {1}",
                PlasticLocalization.Name.CodeReviewMenuItemDelete.GetString(),
                GetPlasticShortcut.ForDelete());
        }

        string mOpenMenuItemText;
        string mSwitchToBranchMenuItemText;
        string mDeleteMenuItemText;

        readonly ICodeReviewMenuOperations mCodeReviewMenuOperations;
    }
}
