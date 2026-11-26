using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using PlasticGui;
using PlasticGui.WorkspaceWindow.Merge;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Views.Merge.Developer.DirectoryConflicts
{
    internal class DivergentMoveMenu : MergeViewDirectoryConflictMenu.IDirectoryConflictMenu
    {
        internal DivergentMoveMenu(
            IMergeViewMenuOperations mergeViewMenuOperations)
        {
            mMergeViewMenuOperations = mergeViewMenuOperations;

            BuildComponents();
        }

        GenericMenu MergeViewDirectoryConflictMenu.IDirectoryConflictMenu.Menu
        {
            get { return mMenu; }
        }

        void MergeViewDirectoryConflictMenu.IDirectoryConflictMenu.Populate(DropdownMenu menu)
        {
            mMenu = new GenericMenu();

            UpdateMenuItems(mMenu);

            GenericMenuToDropdownMenuBridge.Append(mMenu, menu);
        }

        void ViewSource_Click()
        {
            mMergeViewMenuOperations.OpenSrcRevision();
        }

        void UpdateMenuItems(GenericMenu menu)
        {
            menu.AddItem(mViewSourceMenuItemContent, false, ViewSource_Click);
        }

        void BuildComponents()
        {
            mViewSourceMenuItemContent = new GUIContent(
                PlasticLocalization.Name.DivergentMoveViewSource.GetString());
        }

        GenericMenu mMenu;

        GUIContent mViewSourceMenuItemContent;

        readonly IMergeViewMenuOperations mMergeViewMenuOperations;
    }
}
