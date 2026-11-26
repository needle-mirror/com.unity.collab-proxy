using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.QueryViews;
using PlasticGui.WorkspaceWindow.QueryViews.Branches;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.UI.UIElements.DataGrid;

namespace Unity.PlasticSCM.Editor.Views.Branches
{
    internal class BranchesViewMenu : ProcessDataGridEvent.IPlasticContextMenu
    {
        internal GenericMenu Menu { get { return mMenu; } }

        internal BranchesViewMenu(
            IBranchMenuOperations branchMenuOperations,
            IShowInBranchExplorerMenuOperations showInBranchExplorerMenuOperations,
            bool isGluonMode)
        {
            mBranchMenuOperations = branchMenuOperations;
            mShowInBranchExplorerMenuOperations = showInBranchExplorerMenuOperations;
            mIsGluonMode = isGluonMode;

            BuildComponents();
        }

        void ProcessDataGridEvent.IPlasticContextMenu.Populate(DropdownMenu menu)
        {
            mMenu = BuildMenu();

            GenericMenuToDropdownMenuBridge.Append(mMenu, menu);
        }

        internal GenericMenu BuildMenu()
        {
            GenericMenu menu = new GenericMenu();

            UpdateMenuItems(menu);

            return menu;
        }

        internal bool ProcessKeyActionIfNeeded(Event e)
        {
            BranchMenuOperations operationToExecute = GetMenuOperations(e);

            if (operationToExecute == BranchMenuOperations.None)
                return false;

            BranchMenuOperations operations =
                BranchMenuUpdater.GetAvailableMenuOperations(
                    mBranchMenuOperations.GetSelectedBranchesCount(),
                    mIsGluonMode,
                    false,
                    false,
                    mBranchMenuOperations.GetSelectedBranchesHiddenState());

            if (!operations.HasFlag(operationToExecute))
                return false;

            ProcessMenuOperation(operationToExecute, mBranchMenuOperations);
            return true;
        }

        void CreateBranchMenuItem_Click()
        {
            mBranchMenuOperations.CreateBranch();
        }

        void SwitchToBranchMenuItem_Click()
        {
            mBranchMenuOperations.SwitchToBranch();
        }

        void RenameBranchMenuItem_Click()
        {
            mBranchMenuOperations.RenameBranch();
        }

        void HideUnhideBranchMenuItem_Click()
        {
            mBranchMenuOperations.HideUnhideBranch();
        }

        void DeleteBranchMenuItem_Click()
        {
            mBranchMenuOperations.DeleteBranch();
        }

        void MergeBranchMenuItem_Click()
        {
            mBranchMenuOperations.MergeBranch();
        }

        void DiffBranchMenuItem_Click()
        {
            mBranchMenuOperations.DiffBranch();
        }

        void CreateMergeRequestMenuItem_Click()
        {
            mBranchMenuOperations.CreateMergeRequest();
        }

        void CreateCodeReviewMenuItem_Click()
        {
            mBranchMenuOperations.CreateCodeReview();
        }

        void ShowInBranchExplorerMenuItem_Click()
        {
            mShowInBranchExplorerMenuOperations.ShowInBranchExplorer();
        }

        void UpdateMenuItems(GenericMenu menu)
        {
            BranchSelectionHiddenState hiddenState =
                mBranchMenuOperations.GetSelectedBranchesHiddenState();

            bool bIsMergeRequestEnabled =
                PlasticGuiConfig.Get().Configuration.MergeRequestEnabled;
            int selectedBranchesCount = mBranchMenuOperations.GetSelectedBranchesCount();

            BranchMenuOperations operations = BranchMenuUpdater.GetAvailableMenuOperations(
                selectedBranchesCount,
                mIsGluonMode,
                false,
                bIsMergeRequestEnabled &&
                    IsSelectedBranchTopLevel(mBranchMenuOperations, selectedBranchesCount),
                hiddenState);

            AddBranchMenuItem(
                mCreateBranchMenuItemContent,
                menu,
                operations,
                BranchMenuOperations.CreateBranch,
                CreateBranchMenuItem_Click);

            AddBranchMenuItem(
                mSwitchToBranchMenuItemContent,
                menu,
                operations,
                BranchMenuOperations.SwitchToBranch,
                SwitchToBranchMenuItem_Click);

            if (!mIsGluonMode)
            {
                menu.AddSeparator(string.Empty);

                AddBranchMenuItem(
                    mMergeBranchMenuItemContent,
                    menu,
                    operations,
                    BranchMenuOperations.MergeBranch,
                    MergeBranchMenuItem_Click);
            }

            menu.AddSeparator(string.Empty);

            mDiffBranchMenuItemContent.text = string.Format("{0} {1}",
                PlasticLocalization.Name.DiffBranchMenuItem.GetString(GetSelectedBranchName()),
                GetPlasticShortcut.ForDiff());

            AddBranchMenuItem(
                mDiffBranchMenuItemContent,
                menu,
                operations,
                BranchMenuOperations.DiffBranch,
                DiffBranchMenuItem_Click);

            menu.AddSeparator(string.Empty);

            AddBranchMenuItem(
                mRenameBranchMenuItemContent,
                menu,
                operations,
                BranchMenuOperations.Rename,
                RenameBranchMenuItem_Click);

            mHideUnhideBranchMenuItemContent.text = string.Format("{0} {1}",
                hiddenState == BranchSelectionHiddenState.AllHidden ?
                    PlasticLocalization.Name.BranchMenuItemUnhideBranch.GetString() :
                    PlasticLocalization.Name.BranchMenuItemHideBranch.GetString(),
                GetPlasticShortcut.ForHideUnhide());

            AddBranchMenuItem(
                mHideUnhideBranchMenuItemContent,
                menu,
                operations,
                BranchMenuOperations.HideUnhide,
                HideUnhideBranchMenuItem_Click);

            AddBranchMenuItem(
                mDeleteBranchMenuItemContent,
                menu,
                operations,
                BranchMenuOperations.Delete,
                DeleteBranchMenuItem_Click);

            menu.AddSeparator(string.Empty);

            if (bIsMergeRequestEnabled)
            {
                AddBranchMenuItem(
                    mCreateMergeRequestMenuItemContent,
                    menu,
                    operations,
                    BranchMenuOperations.CreateMergeRequest,
                    CreateMergeRequestMenuItem_Click);
            }

            AddBranchMenuItem(
                mCreateCodeReviewMenuItemContent,
                menu,
                operations,
                BranchMenuOperations.CreateCodeReview,
                CreateCodeReviewMenuItem_Click);

            if (mShowInBranchExplorerMenuOperations != null)
            {
                menu.AddSeparator(string.Empty);

                AddShowInBranchExplorerMenuItem(
                    mShowInBranchExplorerMenuItemContent,
                    menu,
                    mShowInBranchExplorerMenuOperations.CanShowInBranchExplorer(),
                    ShowInBranchExplorerMenuItem_Click);
            }
        }

        static void AddShowInBranchExplorerMenuItem(
            GUIContent menuItemContent,
            GenericMenu menu,
            bool isEnabled,
            GenericMenu.MenuFunction menuFunction)
        {
            if (isEnabled)
            {
                menu.AddItem(
                    menuItemContent,
                    false,
                    menuFunction);
                return;
            }

            menu.AddDisabledItem(menuItemContent);
        }

        string GetSelectedBranchName()
        {
            if (mBranchMenuOperations.GetSelectedBranchesCount() == 0)
                return string.Empty;

            BranchInfo branchInfo = mBranchMenuOperations.GetSelectedBranch();

            return GetShorten.BranchNameFromBranch(branchInfo);
        }

        static bool IsSelectedBranchTopLevel(
            IBranchMenuOperations branchMenuOperations,
            int selectedBranchesCount)
        {
            if (selectedBranchesCount != 1)
                return false;

            return BranchOperations.IsTopLevelBranch(
                branchMenuOperations.GetSelectedBranch());
        }

        static void AddBranchMenuItem(
            GUIContent menuItemContent,
            GenericMenu menu,
            BranchMenuOperations operations,
            BranchMenuOperations operationsToCheck,
            GenericMenu.MenuFunction menuFunction)
        {
            if (operations.HasFlag(operationsToCheck))
            {
                menu.AddItem(
                    menuItemContent,
                    false,
                    menuFunction);
                return;
            }

            menu.AddDisabledItem(menuItemContent);
        }

        static void ProcessMenuOperation(
            BranchMenuOperations operationToExecute,
            IBranchMenuOperations branchMenuOperations)
        {
            if (operationToExecute == BranchMenuOperations.Rename)
            {
                branchMenuOperations.RenameBranch();
                return;
            }

            if (operationToExecute == BranchMenuOperations.Delete)
            {
                branchMenuOperations.DeleteBranch();
                return;
            }

            if (operationToExecute == BranchMenuOperations.MergeBranch)
            {
                branchMenuOperations.MergeBranch();
                return;
            }

            if (operationToExecute == BranchMenuOperations.DiffBranch)
            {
                branchMenuOperations.DiffBranch();
                return;
            }

            if (operationToExecute == BranchMenuOperations.HideUnhide)
            {
                branchMenuOperations.HideUnhideBranch();
                return;
            }
        }

        static BranchMenuOperations GetMenuOperations(Event e)
        {
            if (Keyboard.IsKeyPressed(e, KeyCode.F2))
                return BranchMenuOperations.Rename;

            if (Keyboard.IsKeyPressed(e, KeyCode.Delete))
                return BranchMenuOperations.Delete;

            if (Keyboard.IsControlOrCommandKeyPressed(e) &&
                Keyboard.IsKeyPressed(e, KeyCode.M))
                return BranchMenuOperations.MergeBranch;

            if (Keyboard.IsControlOrCommandKeyPressed(e) &&
                Keyboard.IsKeyPressed(e, KeyCode.D))
                return BranchMenuOperations.DiffBranch;

            if (Keyboard.IsControlOrCommandKeyPressed(e) &&
                Keyboard.IsKeyPressed(e, KeyCode.H))
                return BranchMenuOperations.HideUnhide;

            return BranchMenuOperations.None;
        }

        void BuildComponents()
        {
            mCreateBranchMenuItemContent = new GUIContent(
                PlasticLocalization.GetString(PlasticLocalization.Name.BranchMenuItemCreateBranch));
            mSwitchToBranchMenuItemContent = new GUIContent(
                PlasticLocalization.GetString(PlasticLocalization.Name.BranchMenuItemSwitchToBranch));
            mMergeBranchMenuItemContent = new GUIContent(string.Format("{0} {1}",
                PlasticLocalization.GetString(PlasticLocalization.Name.BranchMenuItemMergeFromBranch),
                GetPlasticShortcut.ForMerge()));
            mDiffBranchMenuItemContent = new GUIContent();
            mRenameBranchMenuItemContent = new GUIContent(string.Format("{0} {1}",
                PlasticLocalization.GetString(PlasticLocalization.Name.BranchMenuItemRenameBranch),
                GetPlasticShortcut.ForRename()));
            mHideUnhideBranchMenuItemContent = new GUIContent();
            mDeleteBranchMenuItemContent = new GUIContent(string.Format("{0} {1}",
                PlasticLocalization.GetString(PlasticLocalization.Name.BranchMenuItemDeleteBranch),
                GetPlasticShortcut.ForDelete()));
            mCreateMergeRequestMenuItemContent = new GUIContent(
                PlasticLocalization.Name.BranchMenuCreateANewMergeRequest.GetString());
            mCreateCodeReviewMenuItemContent = new GUIContent(
                PlasticLocalization.Name.BranchMenuCreateANewCodeReview.GetString());
            mShowInBranchExplorerMenuItemContent = new GUIContent(
                PlasticLocalization.Name.ShowInBranchExplorerMenuItem.GetString());
        }

        GenericMenu mMenu;

        GUIContent mCreateBranchMenuItemContent;
        GUIContent mSwitchToBranchMenuItemContent;
        GUIContent mMergeBranchMenuItemContent;
        GUIContent mDiffBranchMenuItemContent;
        GUIContent mRenameBranchMenuItemContent;
        GUIContent mHideUnhideBranchMenuItemContent;
        GUIContent mDeleteBranchMenuItemContent;
        GUIContent mCreateMergeRequestMenuItemContent;
        GUIContent mCreateCodeReviewMenuItemContent;
        GUIContent mShowInBranchExplorerMenuItemContent;

        readonly IBranchMenuOperations mBranchMenuOperations;
        readonly IShowInBranchExplorerMenuOperations mShowInBranchExplorerMenuOperations;
        readonly bool mIsGluonMode;
    }
}
