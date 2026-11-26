using System;

using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow;
using PlasticGui.WorkspaceWindow.Merge;
using PlasticGui.WorkspaceWindow.Topbar;
using Unity.PlasticSCM.Editor.Topbar;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Developer
{
    internal class ShelvedChangesNotification :
        NotificationsArea.IShelvedChangesNotification,
        CheckShelvedChanges.IUpdateShelvedChangesNotification
    {
        internal Image Icon { get { return mIcon; } }
        internal Label Label { get { return mLabel; } }
        internal Button ViewButton { get { return mViewButton; } }
        internal Button DropDownButton { get { return mDropDownButton; } }

        internal ShelvedChangesNotification(
            WorkspaceInfo wkInfo,
            RepositorySpec repSpec,
            IViewSwitcher viewSwitcher,
            IMergeViewLauncher mergeViewLauncher,
            Action notificationChanged)
        {
            mWkInfo = wkInfo;
            mRepSpec = repSpec;
            mViewSwitcher = viewSwitcher;
            mMergeViewLauncher = mergeViewLauncher;
            mNotificationChanged = notificationChanged;

            BuildComponents();
        }

        VisualElement NotificationsArea.IShelvedChangesNotification.Root
        {
            get { return mRoot; }
        }

        bool NotificationsArea.IShelvedChangesNotification.HasNotification
        {
            get { return mbHasNotification; }
        }

        void NotificationsArea.IShelvedChangesNotification.SetWorkspaceWindow(
            WorkspaceWindow workspaceWindow)
        {
            mWorkspaceWindow = workspaceWindow;
        }

        void NotificationsArea.IShelvedChangesNotification.SetShelvedChangesUpdater(
            IShelvedChangesUpdater shelvedChangesUpdater)
        {
            mShelvedChangesUpdater = shelvedChangesUpdater;
        }

        void CheckShelvedChanges.IUpdateShelvedChangesNotification.Hide(
            WorkspaceInfo wkInfo)
        {
            if (!wkInfo.Equals(mWkInfo))
                return;

            mShelveInfo = null;

            mbHasNotification = false;

            mRoot.SetVisible(false);

            mNotificationChanged();
        }

        void CheckShelvedChanges.IUpdateShelvedChangesNotification.Show(
            WorkspaceInfo wkInfo,
            RepositorySpec repSpec,
            ChangesetInfo shelveInfo)
        {
            if (!wkInfo.Equals(mWkInfo))
                return;

            mShelveInfo = shelveInfo;

            mbHasNotification = true;

            mRoot.SetVisible(true);

            mNotificationChanged();
        }

        void BuildComponents()
        {
            mRoot = NotificationsArea.CreateShelvedPanel(
                ViewButton_OnClick,
                PopulateMenu,
                out mIcon,
                out mLabel,
                out mViewButton,
                out mDropDownButton);
        }

        void ViewButton_OnClick()
        {
            if (mShelveInfo == null || mMergeViewLauncher == null)
                return;

            mMergeViewLauncher.MergeFrom(
                mRepSpec,
                mShelveInfo,
                EnumMergeType.ChangesetCherryPick,
                showDiscardChangesButton: true);
        }

        void PopulateMenu(DropdownMenu menu)
        {
            menu.AppendAction(
                PlasticLocalization.Name.DiscardShelvedChanges.GetString(),
                action => DiscardShelvedChanges());
        }

        void DiscardShelvedChanges()
        {
            ShelvedChangesNotificationPanelOperations.DiscardShelvedChanges(
                mWkInfo,
                mShelveInfo,
                this,
                mShelvedChangesUpdater,
                mViewSwitcher,
                mWorkspaceWindow);
        }

        bool mbHasNotification;
        ChangesetInfo mShelveInfo;
        VisualElement mRoot;
        Image mIcon;
        Label mLabel;
        Button mViewButton;
        Button mDropDownButton;

        WorkspaceWindow mWorkspaceWindow;
        IShelvedChangesUpdater mShelvedChangesUpdater;

        readonly WorkspaceInfo mWkInfo;
        readonly RepositorySpec mRepSpec;
        readonly IViewSwitcher mViewSwitcher;
        readonly IMergeViewLauncher mMergeViewLauncher;
        readonly Action mNotificationChanged;
    }
}
